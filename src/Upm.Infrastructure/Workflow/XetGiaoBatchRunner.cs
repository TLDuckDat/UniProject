using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Upm.Application.Abstractions;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Workflow;

/// <summary>
/// UC-1 "Xét điều kiện giao ĐATN" (đặc tả mục 6, A01–A21): nạp dữ liệu → <see cref="XetGiao.Xet"/> → snapshot
/// <c>XetDieuKien</c> + <c>XetDieuKienChiTiet</c> → chuyển trạng thái qua <see cref="IWorkflowService"/> (T01/T02, A19: T01R/T02R).
/// Mỗi hồ sơ một transaction + applock theo hồ sơ → chạy lại / chạy song song không nhân đôi snapshot.
/// </summary>
public sealed class XetGiaoBatchRunner(
    UpmDbContext db,
    IWorkflowService workflow,
    IClock clock,
    ILogger<XetGiaoBatchRunner> logger) : IXetGiaoBatchRunner
{
    /// <summary>Số hồ sơ mỗi lô: sau mỗi lô dọn ChangeTracker để job dài không phình bộ nhớ.</summary>
    internal const int KichThuocLo = 50;

    /// <summary>Mã bỏ qua: hồ sơ CHO_XET đã có kết quả xét giao (chờ đề tài + QĐ), lượt chạy không xét lại.</summary>
    internal const string MaDaCoKetQua = "UPM_XET_GIAO_DA_CO_KET_QUA";

    private const string LyDoDaCoKetQua =
        "Đã có kết quả xét giao (đủ điều kiện, chờ đề tài và quyết định giao); lượt chạy không xét lại. Dùng «Xét lại» (A19) nếu dữ liệu đã đổi.";

    private readonly Dictionary<long, IReadOnlyList<HocPhanCTDT>> _hocPhanTheoCTDT = [];
    private List<AnhXaRuleSetKhoa>? _anhXaRuleSet;
    private Dictionary<string, RuleSet>? _ruleSetTheoMa;

    public async Task<XetGiaoTienDo> ChayAsync(
        long dotId, long? nguoiChayId, IProgress<XetGiaoTienDo>? progress = null, CancellationToken ct = default)
    {
        var dot = await db.DotDATN.AsNoTracking().SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt để chạy xét.");
        if (dot.TrangThai == TrangThaiDot.Dong)
            throw new DomainException("UPM_DOT_DA_DONG", "Đợt đã đóng, không thể chạy xét.");

        // Idempotent: chỉ lấy hồ sơ CHO_XET CHƯA có snapshot xét giao. Hồ sơ đủ ĐK (vẫn CHO_XET chờ đề tài + QĐ) không bị xét lại.
        var ids = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.CHO_XET
                && !db.XetDieuKien.Any(k => k.SVTrongDotId == x.Id && (k.LoaiXet == LoaiXet.Giao || k.LoaiXet == LoaiXet.XetLai)))
            .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);

        // Không bỏ qua im lặng: hồ sơ CHO_XET đã có kết quả xét giao không được xét lại trong lượt này → báo trong BoQua.
        var boQua = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.CHO_XET
                && db.XetDieuKien.Any(k => k.SVTrongDotId == x.Id && (k.LoaiXet == LoaiXet.Giao || k.LoaiXet == LoaiXet.XetLai)))
            .OrderBy(x => x.Id).Select(x => new XetGiaoBoQuaItem(x.Id, x.SinhVien.MaSV, MaDaCoKetQua, LyDoDaCoKetQua))
            .ToListAsync(ct);

        // Danh sách lỗi và bỏ qua giữ ĐẦY ĐỦ (không cắt bớt): mỗi hồ sơ không được xét phải có lý do trong kết quả lô.
        var loi = new List<XetGiaoLoiItem>();
        var daXuLy = 0;
        progress?.Report(new XetGiaoTienDo(0, ids.Count, loi.ToArray(), boQua.ToArray()));
        foreach (var lo in ids.Chunk(KichThuocLo))
        {
            ct.ThrowIfCancellationRequested();
            // Một lô = một giao dịch (Phần 15.3): nạp dữ liệu theo lô, ghi snapshot một lần, chuyển trạng thái trong cùng lô.
            var (loLoi, loBoQua) = await XetLoAsync(dot, lo, nguoiChayId, ct)
                // Lô không xét trọn trong một giao dịch: xét lại từng hồ sơ như trước (ngữ nghĩa từng hồ sơ).
                ?? await XetTungHoSoAsync(lo, nguoiChayId, ct);
            loi.AddRange(loLoi);
            boQua.AddRange(loBoQua);
            daXuLy += lo.Length;
            db.ChangeTracker.Clear();
            progress?.Report(new XetGiaoTienDo(daXuLy, ids.Count, loi.ToArray(), boQua.ToArray()));
        }
        logger.LogInformation("Xét giao đợt {DotId}: {DaXuLy}/{Tong} hồ sơ, {SoLoi} lỗi, {SoBoQua} bỏ qua có lý do.",
            dotId, daXuLy, ids.Count, loi.Count, boQua.Count);
        return new XetGiaoTienDo(daXuLy, ids.Count, loi, boQua);
    }

    /// <summary>
    /// Xét một lô trong MỘT giao dịch: khóa cả lô, nạp dữ liệu theo lô (mỗi loại một truy vấn), tính trong bộ nhớ,
    /// ghi snapshot một lần cho cả lô, rồi chuyển trạng thái từng hồ sơ trong cùng giao dịch. Lỗi nghiệp vụ của MỘT
    /// hồ sơ (thiếu tiến độ, RuleSet…) chỉ bỏ qua hồ sơ đó. Trả null nếu một chuyển trạng thái ném lỗi nghiệp vụ
    /// (giao dịch đã hủy, dữ liệu không đổi): người gọi xét lại từng hồ sơ.
    /// </summary>
    private async Task<(List<XetGiaoLoiItem> Loi, List<XetGiaoBoQuaItem> BoQua)?> XetLoAsync(
        DotDATN dot, long[] lo, long? nguoiChayId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await KhoaNhieuHoSoAsync(lo, ct);
            // Đọc sau khi đã khóa: job khác có thể vừa xét xong hồ sơ nào đó trong lô.
            var hoSos = await db.SVTrongDot.Include(x => x.SinhVien).Include(x => x.CTDT)
                .Where(x => lo.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync(ct);
            var daCoSnapshot = (await db.XetDieuKien.AsNoTracking()
                    .Where(x => lo.Contains(x.SVTrongDotId) && (x.LoaiXet == LoaiXet.Giao || x.LoaiXet == LoaiXet.XetLai))
                    .Select(x => x.SVTrongDotId).Distinct().ToListAsync(ct))
                .ToHashSet();
            var nap = await NapDuLieuLoAsync(hoSos, ct);
            var kyXet = KyXetCuaDot(dot);
            var hoSoTheoId = hoSos.ToDictionary(x => x.Id);

            var loi = new List<XetGiaoLoiItem>();
            var boQua = new List<XetGiaoBoQuaItem>();
            var thanhCong = new List<(SVTrongDot HoSo, KetQuaXetGiao KetQua)>();
            var snapshots = new List<XetDieuKien>();
            foreach (var id in lo)
            {
                if (!hoSoTheoId.TryGetValue(id, out var hoSo))
                {
                    logger.LogWarning("Xét giao hồ sơ {SVTrongDotId} lỗi UPM_DOT_HO_SO_NOT_FOUND.", id);
                    loi.Add(new XetGiaoLoiItem(id, string.Empty, "UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ sinh viên trong đợt."));
                    continue;
                }
                // Lượt khác vừa xét xong hồ sơ này (sau khi chọn danh sách): không xét lại, báo trong BoQua.
                if (daCoSnapshot.Contains(id))
                {
                    boQua.Add(new XetGiaoBoQuaItem(hoSo.Id, hoSo.SinhVien.MaSV, MaDaCoKetQua, LyDoDaCoKetQua));
                    continue;
                }
                if (hoSo.TrangThai != TrangThaiSVTrongDot.CHO_XET)
                {
                    GhiLoi(loi, hoSo, "UPM_XET_GIAO_TRANG_THAI_KHONG_HOP_LE", "Chỉ hồ sơ CHO_XET được chạy xét giao.");
                    continue;
                }
                try
                {
                    var ruleSet = await ChonRuleSetAsync(hoSo.SinhVien.KhoaHoc, ct);
                    if (!nap.TienDo.TryGetValue(hoSo.SinhVienId, out var tienDo))
                        throw new DomainException("UPM_XET_GIAO_THIEU_TIEN_DO",
                            "Chưa đồng bộ thông tin tiến độ (kỳ cuối kế hoạch, hạn học tối đa) của sinh viên.");
                    var input = new HoSoXetGiao
                    {
                        TrangThaiHocTap = hoSo.SinhVien.TrangThaiHocTap,
                        KyLuat = nap.KyLuat.TryGetValue(hoSo.SinhVienId, out var kyLuat) ? kyLuat : [],
                        HanToiDa = tienDo.HanToiDa,
                        HocTap = new DuLieuHocTapSV
                        {
                            HocPhanCTDT = _hocPhanTheoCTDT[hoSo.CTDTId],
                            BangDiem = nap.BangDiem.TryGetValue(hoSo.SinhVienId, out var bangDiem) ? bangDiem : [],
                            KyCuoiKeHoach = HocKy.Parse(tienDo.KyCuoiKeHoach),
                        },
                        CTDTCoHocPhanThayThe = hoSo.CTDT.CoHocPhanThayThe,
                    };
                    var ketQua = XetGiao.Xet(input, ThamSoQuyChe.Tu(ruleSet), kyXet, clock.Today);
                    snapshots.Add(TaoSnapshot(hoSo.Id, LoaiXet.Giao, ruleSet, ketQua, nguoiChayId));
                    hoSo.CoNoTinChi = ketQua.Co.Contains(CoXetGiao.NO_TIN_CHI);
                    hoSo.ChuaQuaTTTN = !ketQua.TinChi.DaDatTTTN;
                    thanhCong.Add((hoSo, ketQua));
                }
                catch (DomainException ex)
                {
                    GhiLoi(loi, hoSo, ex.Code, ex.Message);
                }
            }

            if (snapshots.Count > 0)
            {
                // Snapshot của cả lô ghi MỘT lần; chuyển trạng thái (T01/T02) đọc snapshot này nên phải ghi trước.
                db.XetDieuKien.AddRange(snapshots);
                await db.SaveChangesAsync(ct);
            }
            try
            {
                foreach (var (hoSo, ketQua) in thanhCong)
                {
                    await DongBoTrangThaiAsync(hoSo, ketQua, laJob: true, ct);
                }
            }
            catch (DomainException)
            {
                throw new LoCanXetTungHoSoException();
            }
            await tx.CommitAsync(ct);
            return (loi, boQua);
        }
        catch (LoCanXetTungHoSoException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            return null;
        }
    }

    /// <summary>Đường dự phòng: xét từng hồ sơ trong lô, mỗi hồ sơ một giao dịch (như trước khi có xét theo lô).</summary>
    private async Task<(List<XetGiaoLoiItem> Loi, List<XetGiaoBoQuaItem> BoQua)> XetTungHoSoAsync(
        long[] lo, long? nguoiChayId, CancellationToken ct)
    {
        var loi = new List<XetGiaoLoiItem>();
        var boQua = new List<XetGiaoBoQuaItem>();
        foreach (var id in lo)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await XetMotHoSoAsync(id, LoaiXet.Giao, nguoiChayId, laJob: true, ct);
            }
            catch (DomainException ex)
            {
                var maSV = await db.SVTrongDot.Where(x => x.Id == id).Select(x => x.SinhVien.MaSV).SingleAsync(ct);
                if (ex.Code == MaDaCoKetQua)
                {
                    boQua.Add(new XetGiaoBoQuaItem(id, maSV, ex.Code, ex.Message));
                    continue;
                }
                // Lỗi dữ liệu của MỘT SV (thiếu tiến độ, RuleSet…) không dừng cả đợt; chạy lại sau khi bổ sung dữ liệu.
                logger.LogWarning("Xét giao hồ sơ {SVTrongDotId} ({MaSV}) lỗi {Code}: {Message}", id, maSV, ex.Code, ex.Message);
                loi.Add(new XetGiaoLoiItem(id, maSV, ex.Code, ex.Message));
            }
        }
        db.ChangeTracker.Clear();
        return (loi, boQua);
    }

    private void GhiLoi(List<XetGiaoLoiItem> loi, SVTrongDot hoSo, string code, string message)
    {
        logger.LogWarning("Xét giao hồ sơ {SVTrongDotId} ({MaSV}) lỗi {Code}: {Message}", hoSo.Id, hoSo.SinhVien.MaSV, code, message);
        loi.Add(new XetGiaoLoiItem(hoSo.Id, hoSo.SinhVien.MaSV, code, message));
    }

    /// <summary>Dữ liệu đọc một lần cho cả lô (chỉ đọc, không theo dõi thay đổi).</summary>
    private sealed record DuLieuNapLo(
        Dictionary<long, ThongTinTienDoSV> TienDo,
        Dictionary<long, List<DiemHocPhan>> BangDiem,
        Dictionary<long, KyLuat[]> KyLuat);

    /// <summary>
    /// Nạp cho cả lô: tiến độ, bảng điểm, kỷ luật (mỗi loại một truy vấn theo danh sách SV) và học phần CTĐT
    /// của các CTĐT còn thiếu trong bộ nhớ đệm của lượt chạy.
    /// </summary>
    private async Task<DuLieuNapLo> NapDuLieuLoAsync(List<SVTrongDot> hoSos, CancellationToken ct)
    {
        var svIds = hoSos.Select(x => x.SinhVienId).Distinct().ToArray();
        var ctdtThieu = hoSos.Select(x => x.CTDTId).Distinct().Where(id => !_hocPhanTheoCTDT.ContainsKey(id)).ToArray();
        if (ctdtThieu.Length > 0)
        {
            var hocPhan = await db.CTDTHocPhan.AsNoTracking().Where(x => ctdtThieu.Contains(x.CTDTId))
                .Select(x => new
                {
                    x.CTDTId,
                    HocPhan = new HocPhanCTDT(x.HocPhan.Id, x.HocPhan.MaHP, x.HocPhan.SoTC, x.HocPhan.LoaiHP, x.HocPhan.TinhDiem,
                        x.LaHPThayTheDATN),
                })
                .ToListAsync(ct);
            var theoCtdt = hocPhan.ToLookup(x => x.CTDTId);
            foreach (var id in ctdtThieu)
            {
                _hocPhanTheoCTDT[id] = theoCtdt[id].Select(x => x.HocPhan).ToList();
            }
        }

        var tienDo = await db.ThongTinTienDoSV.AsNoTracking().Where(x => svIds.Contains(x.SinhVienId)).ToListAsync(ct);
        var bangDiem = await db.BangDiem.AsNoTracking().Where(x => svIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVienId, x.HocPhanId, x.TrangThaiDiem, x.LanHoc }).ToListAsync(ct);
        var kyLuat = await db.KyLuatSV.AsNoTracking().Where(x => svIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVienId, x.MucKyLuat, x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu })
            .ToListAsync(ct);

        return new DuLieuNapLo(
            tienDo.ToDictionary(x => x.SinhVienId),
            bangDiem.GroupBy(x => x.SinhVienId).ToDictionary(g => g.Key,
                g => g.Select(x => new DiemHocPhan(x.HocPhanId, x.TrangThaiDiem, x.LanHoc)).ToList()),
            // Nợ kỹ thuật Phần 4: chuỗi mức kỷ luật từ CTSV chưa có bảng ánh xạ; G1 chỉ dựa vào cờ đình chỉ / hình sự.
            kyLuat.GroupBy(x => x.SinhVienId).ToDictionary(g => g.Key,
                g => g.Select(x => new KyLuat(
                    Enum.TryParse<MucKyLuat>(x.MucKyLuat, true, out var muc) ? muc : MucKyLuat.KhienTrach,
                    x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu)).ToArray()));
    }

    /// <summary>Khóa độc quyền cho cả lô trong giao dịch hiện tại, cùng tài nguyên với <see cref="KhoaHoSoAsync"/>.</summary>
    private async Task KhoaNhieuHoSoAsync(long[] ids, CancellationToken ct)
    {
        var sb = new System.Text.StringBuilder("DECLARE @r int;\n");
        var thamSo = new object[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            sb.Append($"EXEC @r = sp_getapplock @Resource = {{{i}}}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;\n");
            sb.Append("IF @r < 0 THROW 51001, N'Không giữ được khóa xét giao của hồ sơ.', 1;\n");
            thamSo[i] = $"upm:xet-giao:{ids[i].ToString(CultureInfo.InvariantCulture)}";
        }
        await db.Database.ExecuteSqlRawAsync(sb.ToString(), thamSo, ct);
    }

    /// <summary>Nội bộ: chuyển trạng thái của một hồ sơ trong lô bị từ chối → hủy giao dịch lô, xét lại từng hồ sơ.</summary>
    private sealed class LoCanXetTungHoSoException : Exception
    {
    }

    public Task<XetGiaoSnapshotItem> XetLaiAsync(long svTrongDotId, long? nguoiChayId, CancellationToken ct = default) =>
        XetMotHoSoAsync(svTrongDotId, LoaiXet.XetLai, nguoiChayId, laJob: false, ct);

    private async Task<XetGiaoSnapshotItem> XetMotHoSoAsync(
        long svTrongDotId, LoaiXet loaiXet, long? nguoiChayId, bool laJob, CancellationToken ct)
    {
        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            await KhoaHoSoAsync(svTrongDotId, ct);
            var hoSo = await db.SVTrongDot.Include(x => x.SinhVien).Include(x => x.CTDT)
                .SingleOrDefaultAsync(x => x.Id == svTrongDotId, ct)
                ?? throw new DomainException("UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ sinh viên trong đợt.");

            if (laJob)
            {
                // Kiểm tra lại SAU khi giữ khóa: job khác có thể vừa xét xong hồ sơ này.
                var daCo = await db.XetDieuKien.Where(x => x.SVTrongDotId == svTrongDotId
                        && (x.LoaiXet == LoaiXet.Giao || x.LoaiXet == LoaiXet.XetLai))
                    .OrderByDescending(x => x.ThoiDiemXet).ThenByDescending(x => x.Id)
                    .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
                if (daCo is not null || hoSo.TrangThai != TrangThaiSVTrongDot.CHO_XET)
                {
                    // Không trả snapshot cũ im lặng: người gọi (lô) ghi hồ sơ vào BoQua kèm lý do.
                    // Chưa ghi gì: khối catch hủy giao dịch (chỉ giải phóng applock).
                    throw daCo is null
                        ? new DomainException("UPM_XET_GIAO_TRANG_THAI_KHONG_HOP_LE", "Chỉ hồ sơ CHO_XET được chạy xét giao.")
                        : new DomainException(MaDaCoKetQua, LyDoDaCoKetQua);
                }
            }
            else if (hoSo.TrangThai is not (TrangThaiSVTrongDot.CHO_XET or TrangThaiSVTrongDot.KHONG_DU_DK
                     or TrangThaiSVTrongDot.KHONG_DU_DK_CHUYEN_THAY_THE))
            {
                throw new DomainException("UPM_A19_TRANG_THAI_KHONG_XET_LAI",
                    $"Hồ sơ đang ở trạng thái {hoSo.TrangThai}; chỉ xét lại hồ sơ chờ xét hoặc không đủ điều kiện, chưa có quyết định giao.");
            }

            var dot = await db.DotDATN.AsNoTracking().SingleAsync(x => x.Id == hoSo.DotId, ct);
            var ruleSet = await ChonRuleSetAsync(hoSo.SinhVien.KhoaHoc, ct);
            var tienDo = await db.ThongTinTienDoSV.AsNoTracking().SingleOrDefaultAsync(x => x.SinhVienId == hoSo.SinhVienId, ct)
                ?? throw new DomainException("UPM_XET_GIAO_THIEU_TIEN_DO",
                    "Chưa đồng bộ thông tin tiến độ (kỳ cuối kế hoạch, hạn học tối đa) của sinh viên.");
            var kyXet = KyXetCuaDot(dot);

            var bangDiem = await db.BangDiem.AsNoTracking().Where(x => x.SinhVienId == hoSo.SinhVienId)
                .Select(x => new DiemHocPhan(x.HocPhanId, x.TrangThaiDiem, x.LanHoc)).ToListAsync(ct);
            var kyLuat = (await db.KyLuatSV.AsNoTracking().Where(x => x.SinhVienId == hoSo.SinhVienId)
                    .Select(x => new { x.MucKyLuat, x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu }).ToListAsync(ct))
                .Select(x => new KyLuat(
                    // Nợ kỹ thuật Phần 4: chuỗi mức kỷ luật từ CTSV chưa có bảng ánh xạ; G1 chỉ dựa vào cờ đình chỉ / hình sự.
                    Enum.TryParse<MucKyLuat>(x.MucKyLuat, true, out var muc) ? muc : MucKyLuat.KhienTrach,
                    x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu))
                .ToArray();

            var input = new HoSoXetGiao
            {
                TrangThaiHocTap = hoSo.SinhVien.TrangThaiHocTap,
                KyLuat = kyLuat,
                HanToiDa = tienDo.HanToiDa,
                HocTap = new DuLieuHocTapSV
                {
                    HocPhanCTDT = await HocPhanCTDTAsync(hoSo.CTDTId, ct),
                    BangDiem = bangDiem,
                    KyCuoiKeHoach = HocKy.Parse(tienDo.KyCuoiKeHoach),
                },
                CTDTCoHocPhanThayThe = hoSo.CTDT.CoHocPhanThayThe,
            };
            var ketQua = XetGiao.Xet(input, ThamSoQuyChe.Tu(ruleSet), kyXet, clock.Today);

            hoSo.CoNoTinChi = ketQua.Co.Contains(CoXetGiao.NO_TIN_CHI);
            hoSo.ChuaQuaTTTN = !ketQua.TinChi.DaDatTTTN;

            var snapshot = TaoSnapshot(hoSo.Id, loaiXet, ruleSet, ketQua, nguoiChayId);
            db.XetDieuKien.Add(snapshot);
            await db.SaveChangesAsync(ct);

            await DongBoTrangThaiAsync(hoSo, ketQua, laJob, ct);
            if (ownsTransaction) await transaction!.CommitAsync(ct);
            return await DocSnapshotAsync(db, snapshot.Id, ct);
        }
        catch
        {
            if (ownsTransaction && transaction is not null) await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// Trạng thái đích theo kết luận: DU_DK → CHO_XET (chờ đề tài + QĐ để T03), KHONG_DU_DK → T01, chuyển thay thế → T02.
    /// A19: hồ sơ đang KHONG_DU_DK* mà xét lại đủ điều kiện → T01R/T02R về CHO_XET.
    /// </summary>
    private async Task DongBoTrangThaiAsync(SVTrongDot hoSo, KetQuaXetGiao ketQua, bool laJob, CancellationToken ct)
    {
        var maChuyen = (hoSo.TrangThai, ketQua.KetLuan) switch
        {
            (TrangThaiSVTrongDot.CHO_XET, KetLuanXetGiao.KHONG_DU_DK) => "T01",
            (TrangThaiSVTrongDot.CHO_XET, KetLuanXetGiao.KHONG_DU_DK_CHUYEN_THAY_THE) => "T02",
            (TrangThaiSVTrongDot.KHONG_DU_DK, KetLuanXetGiao.DU_DK) => "T01R",
            (TrangThaiSVTrongDot.KHONG_DU_DK_CHUYEN_THAY_THE, KetLuanXetGiao.DU_DK) => "T02R",
            // Cùng trạng thái, hoặc đổi giữa hai loại "không đủ" (chỉ khi CTĐT đổi cờ HP thay thế) → giữ nguyên, snapshot đã ghi kết quả mới.
            _ => null,
        };
        if (maChuyen is null) return;

        var request = new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion), MaChuyen: maChuyen,
            LyDo: Cat(laJob ? ketQua.LyDo : $"Xét lại (A19): {ketQua.LyDo}", 500));
        _ = laJob
            ? await workflow.TransitionHeThongAsync(hoSo.Id, request, ct)
            : await workflow.TransitionAsync(hoSo.Id, request, ct);
    }

    private XetDieuKien TaoSnapshot(long svTrongDotId, LoaiXet loaiXet, RuleSet ruleSet, KetQuaXetGiao ketQua, long? nguoiChayId)
    {
        var luat = ketQua.CacLuat.ToDictionary(x => x.MaLuat);
        var snapshot = new XetDieuKien
        {
            SVTrongDotId = svTrongDotId,
            LoaiXet = loaiXet,
            RuleSetId = ruleSet.Id,
            RuleVersion = ketQua.RuleVersion,
            ThoiDiemXet = clock.Now.UtcDateTime,
            NguoiChayId = nguoiChayId,
            KetQua = ketQua.KetLuan.ToString(),
            MaNgoaiLe = ketQua.MaNgoaiLe,
            TCChuaTichLuy = ketQua.TinChi.TongTC,
            // Xét giao không dùng GPA (mục 6); cột NOT NULL theo thiết kế → 0. GPA thật lưu ở snapshot xét bảo vệ.
            GpaTichLuy = 0m,
            // Với LoaiXet Giao/XetLai: K1 = G1 (kỷ luật/hình sự), K2 = G2 (trạng thái học tập, thời gian tối đa),
            // K4 = G3 (TC chưa tích lũy ≤ ngưỡng), K6 = đã đạt TTTN. K3, K5 không áp dụng.
            K1_KyLuat = luat[MaLuat.G1].Dat,
            K2_GVHD = luat[MaLuat.G2].Dat,
            K3_GVDD = null,
            K4_DuTC = ketQua.TinChi.Dat,
            K5_Gpa = null,
            K6_TTTN = ketQua.TinChi.DaDatTTTN,
            LyDo = Cat(ketQua.LyDo, 500),
        };
        foreach (var chiTiet in ketQua.TinChi.ChiTiet)
        {
            snapshot.ChiTiets.Add(new XetDieuKienChiTiet
            {
                HocPhanId = chiTiet.HocPhanId,
                SoTC = chiTiet.SoTC,
                LoaiNo = chiTiet.LoaiNo,
                BiLoaiTru = chiTiet.BiLoaiTru,
                MaNgoaiLe = chiTiet.MaNgoaiLe,
                LyDo = Cat(chiTiet.LyDo, 300),
            });
        }
        return snapshot;
    }

    /// <summary>Kỳ xét = năm học bắt đầu của đợt + học kỳ của đợt ("2026-2027", HK1 → 2026.1).</summary>
    internal static HocKy KyXetCuaDot(DotDATN dot) =>
        new(int.Parse(dot.NamHoc.AsSpan(0, 4), CultureInfo.InvariantCulture), dot.HocKy);

    /// <summary>A15/A16: RuleSet theo KHÓA sinh viên (không theo đợt) – dùng ChonRuleSet của rule engine.</summary>
    private async Task<RuleSet> ChonRuleSetAsync(int khoaHoc, CancellationToken ct)
    {
        if (_anhXaRuleSet is null || _ruleSetTheoMa is null)
        {
            var rows = await db.RuleSetKhoaHoc.AsNoTracking()
                .Select(x => new { x.RuleSet.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan }).ToListAsync(ct);
            _anhXaRuleSet = rows.Select(x => new AnhXaRuleSetKhoa(x.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan)).ToList();
            _ruleSetTheoMa = await db.RuleSet.AsNoTracking().ToDictionaryAsync(x => x.MaRuleSet, StringComparer.Ordinal, ct);
        }
        var chon = ChonRuleSet.TheoKhoa(khoaHoc, _anhXaRuleSet);
        return _ruleSetTheoMa[chon.MaRuleSet];
    }

    private async Task<IReadOnlyList<HocPhanCTDT>> HocPhanCTDTAsync(long ctdtId, CancellationToken ct)
    {
        if (_hocPhanTheoCTDT.TryGetValue(ctdtId, out var cached)) return cached;
        var rows = await db.CTDTHocPhan.AsNoTracking().Where(x => x.CTDTId == ctdtId)
            .Select(x => new HocPhanCTDT(x.HocPhan.Id, x.HocPhan.MaHP, x.HocPhan.SoTC, x.HocPhan.LoaiHP, x.HocPhan.TinhDiem,
                x.LaHPThayTheDATN))
            .ToListAsync(ct);
        _hocPhanTheoCTDT[ctdtId] = rows;
        return rows;
    }

    /// <summary>Khóa độc quyền theo hồ sơ trong transaction hiện tại (giải phóng khi commit/rollback).</summary>
    private async Task KhoaHoSoAsync(long svTrongDotId, CancellationToken ct)
    {
        var resource = $"upm:xet-giao:{svTrongDotId.ToString(CultureInfo.InvariantCulture)}";
        _ = await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @r int;
            EXEC @r = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @r < 0 THROW 51001, N'Không giữ được khóa xét giao của hồ sơ.', 1;
            """, ct);
    }

    internal static async Task<XetGiaoSnapshotItem> DocSnapshotAsync(UpmDbContext db, long id, CancellationToken ct) =>
        (await DocSnapshotsAsync(db, db.XetDieuKien.Where(x => x.Id == id), ct)).Single();

    /// <summary>Đọc snapshot (kèm chi tiết học phần, RuleSet, người chạy) theo thứ tự thời gian xét.</summary>
    internal static async Task<IReadOnlyList<XetGiaoSnapshotItem>> DocSnapshotsAsync(
        UpmDbContext db, IQueryable<XetDieuKien> query, CancellationToken ct)
    {
        var rows = await query.AsNoTracking()
            .OrderBy(x => x.ThoiDiemXet).ThenBy(x => x.Id)
            .Select(x => new
            {
                Snapshot = x,
                x.RuleSet.MaRuleSet,
                x.RuleSet.MaxTCChuaTichLuy,
                NguoiChay = x.NguoiChay == null ? null : x.NguoiChay.TenDangNhap,
                ChiTiets = x.ChiTiets.OrderBy(c => c.BiLoaiTru).ThenBy(c => c.HocPhan.MaHP).Select(c => new ChiTietXetGiaoItem(
                    c.HocPhan.MaHP, c.HocPhan.TenHP, c.HocPhan.LoaiHP, c.SoTC, c.LoaiNo, c.BiLoaiTru, c.MaNgoaiLe, c.LyDo)).ToList(),
            })
            .AsSplitQuery()
            .ToListAsync(ct);
        return rows.Select(r =>
        {
            var x = r.Snapshot;
            var co = new List<string>();
            if (x.KetQua == nameof(KetLuanXetGiao.DU_DK))
            {
                if (x.TCChuaTichLuy > 0) co.Add(nameof(CoXetGiao.NO_TIN_CHI));
                if (x.K6_TTTN == false) co.Add(nameof(CoXetGiao.CHUA_QUA_TTTN));
            }
            return new XetGiaoSnapshotItem(x.Id, x.LoaiXet, r.MaRuleSet, x.RuleVersion, x.ThoiDiemXet, r.NguoiChay, x.KetQua,
                x.MaNgoaiLe, x.TCChuaTichLuy, r.MaxTCChuaTichLuy, x.K1_KyLuat, x.K2_GVHD, x.K4_DuTC, x.K6_TTTN, co, x.LyDo, r.ChiTiets);
        }).ToArray();
    }

    private static string Cat(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
