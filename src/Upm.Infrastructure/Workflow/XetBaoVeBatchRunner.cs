using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Domain.Workflow;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.TienDo;

namespace Upm.Infrastructure.Workflow;

/// <summary>
/// UC-4 · Xét điều kiện bảo vệ K1–K6. Mỗi hồ sơ một transaction + applock. Lỗi dữ liệu của MỘT SV ghi vào danh sách lỗi.
/// Mỗi lần xét ghi snapshot LoaiXet.BaoVe mới (lịch sử xét, không sửa snapshot cũ).
/// </summary>
public sealed class XetBaoVeBatchRunner(
    UpmDbContext db,
    IWorkflowService workflow,
    IClock clock,
    Upm.Application.LichHocKyDaoTao.ILichHocKyNguon lichNguon,
    ThongBaoHoSoService thongBao,
    EmailChoService emailChos) : IXetBaoVeBatchRunner
{
    /// <summary>Số hồ sơ mỗi lô: sau mỗi lô dọn ChangeTracker để job dài không phình bộ nhớ.</summary>
    internal const int KichThuocLo = 50;

    private readonly Dictionary<long, IReadOnlyList<HocPhanCTDT>> _hocPhanTheoCTDT = [];
    private List<AnhXaRuleSetKhoa>? _anhXaRuleSet;
    private Dictionary<string, RuleSet>? _ruleSetTheoMa;

    /// <summary>Lịch học kỳ của cơ sở của đợt đang xét (nạp một lần mỗi lượt chạy).</summary>
    private ILichHocKy? _lich;

    public async Task<XetBaoVeTongKet> ChayAsync(long dotId, long? nguoiChayId, IProgress<XetBaoVeTienDo>? progress = null, CancellationToken ct = default,
        bool boQuaNeuDauVaoKhongDoi = false)
    {
        var dot = await db.DotDATN.AsNoTracking().SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt để xét bảo vệ.");
        if (dot.TrangThai == TrangThaiDot.Dong)
            throw new DomainException("UPM_DOT_DA_DONG", "Đợt đã đóng, không thể chạy xét bảo vệ.");
        _lich = await lichNguon.ChoCoSoAsync(dot.CoSoId, ct);

        var ids = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && (x.TrangThai == TrangThaiSVTrongDot.DA_NOP_QUYEN || x.TrangThai == TrangThaiSVTrongDot.HOAN_BAO_VE))
            .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);

        var ketQua = new List<XetBaoVeKetQuaItem>();
        var loi = new List<XetBaoVeLoiItem>();
        progress?.Report(new XetBaoVeTienDo(0, ids.Count, []));
        foreach (var lo in ids.Chunk(KichThuocLo))
        {
            ct.ThrowIfCancellationRequested();
            // Một lô = một giao dịch (Phần 15.3): nạp dữ liệu theo lô, ghi snapshot một lần, chuyển trạng thái trong cùng lô.
            var ketQuaLo = await XetLoAsync(dot, lo, nguoiChayId, boQuaNeuDauVaoKhongDoi, ct)
                // Lô không xét trọn trong một giao dịch: xét lại từng hồ sơ như trước (ngữ nghĩa từng hồ sơ).
                ?? await XetTungHoSoAsync(dot, lo, nguoiChayId, boQuaNeuDauVaoKhongDoi, ct);
            ketQua.AddRange(ketQuaLo.KetQua);
            // Giữ ĐẦY ĐỦ (không cắt bớt): mỗi hồ sơ không được xét phải có lý do trong kết quả lô.
            loi.AddRange(ketQuaLo.Loi);
            db.ChangeTracker.Clear();
            progress?.Report(new XetBaoVeTienDo(ketQua.Count + loi.Count, ids.Count, loi.ToArray()));
        }
        return new XetBaoVeTongKet(ids.Count, ketQua, loi);
    }

    /// <summary>Dữ liệu đọc một lần cho cả lô (chỉ đọc, không theo dõi thay đổi).</summary>
    private sealed record DuLieuBaoVeLo(
        Dictionary<long, YKienGVHDDong> YKien,
        Dictionary<long, DocDuyetDong> DocDuyet,
        Dictionary<long, ThongTinTienDoSV> TienDo,
        Dictionary<long, List<BangDiemDong>> BangDiem,
        Dictionary<long, KyLuat[]> KyLuat,
        Dictionary<long, string?> HashLanTruoc);

    private sealed record YKienGVHDDong(bool DongY, string? LyDoKhongDongY);

    private sealed record DocDuyetDong(byte VongDoc, KetQuaDocDuyetLoai KetQua);

    private sealed record BangDiemDong(long HocPhanId, int LanHoc, TrangThaiDiem TrangThaiDiem, decimal? Diem4, int SoTC, bool TinhDiem);

    /// <summary>
    /// Xét một lô trong MỘT giao dịch: khóa cả lô, nạp dữ liệu theo lô, tính trong bộ nhớ, ghi snapshot một lần cho
    /// cả lô, chuyển trạng thái từng hồ sơ trong cùng giao dịch, rồi gửi thông báo sau khi commit. Lỗi nghiệp vụ của
    /// một hồ sơ chỉ bỏ qua hồ sơ đó. Trả null nếu một chuyển trạng thái ném lỗi nghiệp vụ (giao dịch đã hủy):
    /// người gọi xét lại từng hồ sơ.
    /// </summary>
    private async Task<(List<XetBaoVeKetQuaItem> KetQua, List<XetBaoVeLoiItem> Loi)?> XetLoAsync(
        DotDATN dot, long[] lo, long? nguoiChayId, bool boQuaNeuDauVaoKhongDoi, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await KhoaNhieuHoSoAsync(lo, ct);
            // Đọc sau khi đã khóa: job khác có thể vừa xét xong hồ sơ nào đó trong lô.
            var hoSos = await db.SVTrongDot.Include(x => x.SinhVien).Include(x => x.CTDT)
                .Where(x => lo.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync(ct);
            var hoSoTheoId = hoSos.ToDictionary(x => x.Id);
            var nap = await NapDuLieuBaoVeLoAsync(hoSos, lo, boQuaNeuDauVaoKhongDoi, ct);
            var kyXet = KyXetCuaDot(dot);

            var loi = new List<XetBaoVeLoiItem>();
            var thanhCong = new List<(SVTrongDot HoSo, KetQuaXetBaoVe KetLuan, string? CanhBaoGpa)>();
            var snapshots = new List<XetDieuKien>();
            foreach (var id in lo)
            {
                if (!hoSoTheoId.TryGetValue(id, out var hoSo))
                {
                    loi.Add(new XetBaoVeLoiItem(id, string.Empty, "UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ sinh viên trong đợt."));
                    continue;
                }
                try
                {
                    if (hoSo.TrangThai is not (TrangThaiSVTrongDot.DA_NOP_QUYEN or TrangThaiSVTrongDot.HOAN_BAO_VE))
                        throw new DomainException("UPM_BAO_VE_TRANG_THAI_KHONG_HOP_LE", "Chỉ hồ sơ đã nộp quyển hoặc đang hoãn bảo vệ mới được xét.");

                    var ruleSet = await ChonRuleSetAsync(hoSo.SinhVien.KhoaHoc, ct);
                    if (!nap.YKien.TryGetValue(id, out var ykien))
                        throw new DomainException("UPM_BAO_VE_THIEU_Y_KIEN_GVHD", "Chưa có ý kiến của GVHD (K2).");
                    if (!nap.DocDuyet.TryGetValue(id, out var docDuyet))
                        throw new DomainException("UPM_BAO_VE_THIEU_DOC_DUYET", "Chưa có kết quả đọc duyệt của GVĐD (K3).");
                    if (!nap.TienDo.TryGetValue(hoSo.SinhVienId, out var tienDo))
                        throw new DomainException("UPM_XET_GIAO_THIEU_TIEN_DO", "Chưa đồng bộ thông tin tiến độ (kỳ cuối kế hoạch) của sinh viên.");

                    var bangDiem = nap.BangDiem.TryGetValue(hoSo.SinhVienId, out var bd) ? bd : [];
                    var kyLuat = nap.KyLuat.TryGetValue(hoSo.SinhVienId, out var kl) ? kl : [];
                    var hocPhan = HocPhanCTDTDaNap(hoSo.CTDTId);

                    // GPA: ưu tiên GPA chính thức của QLĐT; nếu chưa có thì tự tính theo CachLayDiemHocLai (BA xác nhận).
                    var lanHocDiem = bangDiem.Select(x => new LanHocDiem(x.HocPhanId, x.LanHoc, x.Diem4 ?? 0m, x.SoTC, x.TrangThaiDiem, x.TinhDiem)).ToList();
                    var gpaTinhLai = GpaRules.GpaTinhLai(lanHocDiem, ruleSet.CachLayDiemHocLai);
                    var gpaChinhThuc = tienDo.GpaChinhThuc;
                    var canhBaoGpa = CanhBaoLechGpa(gpaChinhThuc, gpaTinhLai);

                    var hoSoXet = new HoSoXetBaoVe
                    {
                        KyLuat = kyLuat,
                        GVHDDongY = ykien.DongY,
                        LyDoGVHD = ykien.LyDoKhongDongY,
                        KetQuaGVDD = docDuyet.KetQua,
                        // Đã đọc lại vượt số vòng sửa gấp cho phép (D08): GVĐD phải quyết định, không mở vòng 2.
                        DaHetVongSuaGap = XetBaoVe.DaHetVongSuaGap(docDuyet.VongDoc, ruleSet.SoVongSuaGap),
                        GpaTichLuyTho = gpaChinhThuc ?? gpaTinhLai,
                        HocTap = new DuLieuHocTapSV
                        {
                            HocPhanCTDT = hocPhan,
                            BangDiem = bangDiem.Select(x => new DiemHocPhan(x.HocPhanId, x.TrangThaiDiem, x.LanHoc)).ToArray(),
                            KyCuoiKeHoach = HocKy.Parse(tienDo.KyCuoiKeHoach),
                        },
                    };
                    var ketLuan = XetBaoVe.Xet(hoSoXet, ThamSoQuyChe.Tu(ruleSet), kyXet, clock.Today, _lich!);

                    // Job hằng ngày: dữ liệu đầu vào không đổi so với lần xét gần nhất → không ghi snapshot trùng (nợ Phần 11).
                    var inputHash = XetBaoVeDauVaoHash.Tinh(hoSoXet, lanHocDiem, ketLuan.RuleVersion, gpaChinhThuc, gpaTinhLai, clock.Today);
                    var hashLanTruoc = nap.HashLanTruoc.TryGetValue(id, out var h) ? h : null;
                    if (!boQuaNeuDauVaoKhongDoi || hashLanTruoc != inputHash)
                    {
                        snapshots.Add(TaoSnapshot(hoSo.Id, ruleSet, ketLuan, nguoiChayId, gpaChinhThuc, gpaTinhLai, canhBaoGpa, inputHash));
                    }
                    thanhCong.Add((hoSo, ketLuan, canhBaoGpa));
                }
                catch (DomainException ex)
                {
                    GhiLoi(loi, hoSo, ex.Code, ex.Message);
                }
            }

            if (snapshots.Count > 0)
            {
                // Snapshot của cả lô ghi MỘT lần; chuyển trạng thái đọc snapshot này nên phải ghi trước.
                db.XetDieuKien.AddRange(snapshots);
                await db.SaveChangesAsync(ct);
            }

            var thu = new List<LichNhacViec>();
            try
            {
                foreach (var (hoSo, ketLuan, _) in thanhCong)
                {
                    await DongBoTrangThaiAsync(hoSo, ketLuan, thu, ct);
                }
            }
            catch (DomainException)
            {
                throw new LoCanXetTungHoSoException();
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            foreach (var lich in thu) await emailChos.GuiAsync(lich.Id, ct);

            var ketQua = thanhCong.Select(x => new XetBaoVeKetQuaItem(x.HoSo.Id, x.HoSo.SinhVien.MaSV, x.KetLuan.KetLuan.ToString(),
                x.KetLuan.MaNgoaiLe, x.KetLuan.LyDo, x.CanhBaoGpa)).ToList();
            return (ketQua, loi);
        }
        catch (LoCanXetTungHoSoException)
        {
            await tx.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            return null;
        }
    }

    /// <summary>Đường dự phòng: xét từng hồ sơ trong lô, mỗi hồ sơ một giao dịch (như trước khi có xét theo lô).</summary>
    private async Task<(List<XetBaoVeKetQuaItem> KetQua, List<XetBaoVeLoiItem> Loi)> XetTungHoSoAsync(
        DotDATN dot, long[] lo, long? nguoiChayId, bool boQuaNeuDauVaoKhongDoi, CancellationToken ct)
    {
        var ketQua = new List<XetBaoVeKetQuaItem>();
        var loi = new List<XetBaoVeLoiItem>();
        foreach (var id in lo)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                ketQua.Add(await XetMotHoSoAsync(id, dot, nguoiChayId, boQuaNeuDauVaoKhongDoi, ct));
            }
            catch (DomainException ex)
            {
                var maSV = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == id).Select(x => x.SinhVien.MaSV).SingleAsync(ct);
                loi.Add(new XetBaoVeLoiItem(id, maSV, ex.Code, ex.Message));
            }
        }
        db.ChangeTracker.Clear();
        return (ketQua, loi);
    }

    private void GhiLoi(List<XetBaoVeLoiItem> loi, SVTrongDot hoSo, string code, string message) =>
        loi.Add(new XetBaoVeLoiItem(hoSo.Id, hoSo.SinhVien.MaSV, code, message));

    private async Task<DuLieuBaoVeLo> NapDuLieuBaoVeLoAsync(List<SVTrongDot> hoSos, long[] lo, bool boQuaNeuDauVaoKhongDoi,
        CancellationToken ct)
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

        // Ý kiến GVHD và kết quả đọc duyệt MỚI NHẤT của mỗi hồ sơ (sắp giảm dần rồi lấy dòng đầu theo hồ sơ).
        var ykien = await db.YKienGVHD.AsNoTracking().Where(x => lo.Contains(x.SVTrongDotId))
            .OrderByDescending(x => x.NgayCho).Select(x => new { x.SVTrongDotId, x.DongY, x.LyDoKhongDongY }).ToListAsync(ct);
        var docDuyet = await db.KetQuaDocDuyet.AsNoTracking()
            .Where(x => lo.Contains(x.SVTrongDotId) && x.NgayQuyet != null)
            .OrderByDescending(x => x.NgayQuyet).ThenByDescending(x => x.Id)
            .Select(x => new { x.SVTrongDotId, x.VongDoc, x.KetQua }).ToListAsync(ct);
        var tienDo = await db.ThongTinTienDoSV.AsNoTracking().Where(x => svIds.Contains(x.SinhVienId)).ToListAsync(ct);
        var bangDiem = await db.BangDiem.AsNoTracking().Where(x => svIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVienId, x.HocPhanId, x.LanHoc, x.TrangThaiDiem, x.Diem4, x.HocPhan.SoTC, x.HocPhan.TinhDiem })
            .ToListAsync(ct);
        var kyLuat = await db.KyLuatSV.AsNoTracking().Where(x => svIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVienId, x.MucKyLuat, x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu })
            .ToListAsync(ct);

        var hashLanTruoc = new Dictionary<long, string?>();
        if (boQuaNeuDauVaoKhongDoi)
        {
            // Hash đầu vào của snapshot bảo vệ gần nhất mỗi hồ sơ: một truy vấn theo lô (id lớn nhất theo hồ sơ).
            var idMoiNhat = await db.XetDieuKien.AsNoTracking()
                .Where(x => lo.Contains(x.SVTrongDotId) && x.LoaiXet == LoaiXet.BaoVe)
                .GroupBy(x => x.SVTrongDotId).Select(g => g.Max(x => x.Id)).ToListAsync(ct);
            var hashTheoId = await db.XetDieuKien.AsNoTracking().Where(x => idMoiNhat.Contains(x.Id))
                .Select(x => new { x.Id, x.SVTrongDotId, x.InputHash }).ToListAsync(ct);
            foreach (var h in hashTheoId) hashLanTruoc[h.SVTrongDotId] = h.InputHash;
        }

        return new DuLieuBaoVeLo(
            ykien.GroupBy(x => x.SVTrongDotId).ToDictionary(g => g.Key, g => new YKienGVHDDong(g.First().DongY, g.First().LyDoKhongDongY)),
            docDuyet.GroupBy(x => x.SVTrongDotId).ToDictionary(g => g.Key, g => new DocDuyetDong(g.First().VongDoc, g.First().KetQua)),
            tienDo.ToDictionary(x => x.SinhVienId),
            bangDiem.GroupBy(x => x.SinhVienId).ToDictionary(g => g.Key, g => g.Select(x => new BangDiemDong(
                x.HocPhanId, x.LanHoc, x.TrangThaiDiem, x.Diem4, x.SoTC, x.TinhDiem)).ToList()),
            // Nợ kỹ thuật Phần 4: chuỗi mức kỷ luật từ CTSV chưa có bảng ánh xạ; G1 chỉ dựa vào cờ đình chỉ / hình sự.
            kyLuat.GroupBy(x => x.SinhVienId).ToDictionary(g => g.Key, g => g.Select(x => new KyLuat(
                Enum.TryParse<MucKyLuat>(x.MucKyLuat, true, out var muc) ? muc : MucKyLuat.KhienTrach,
                x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu)).ToArray()),
            hashLanTruoc);
    }

    private IReadOnlyList<HocPhanCTDT> HocPhanCTDTDaNap(long ctdtId) => _hocPhanTheoCTDT[ctdtId];

    /// <summary>Khóa độc quyền cho cả lô trong giao dịch hiện tại, cùng tài nguyên với <see cref="KhoaHoSoAsync"/>.</summary>
    private async Task KhoaNhieuHoSoAsync(long[] ids, CancellationToken ct)
    {
        var sb = new System.Text.StringBuilder("DECLARE @r int;\n");
        var thamSo = new object[ids.Length];
        for (var i = 0; i < ids.Length; i++)
        {
            sb.Append($"EXEC @r = sp_getapplock @Resource = {{{i}}}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;\n");
            sb.Append("IF @r < 0 THROW 51002, N'Không giữ được khóa xét bảo vệ của hồ sơ.', 1;\n");
            thamSo[i] = $"upm:xet-bao-ve:{ids[i].ToString(CultureInfo.InvariantCulture)}";
        }
        await db.Database.ExecuteSqlRawAsync(sb.ToString(), thamSo, ct);
    }

    /// <summary>Nội bộ: chuyển trạng thái của một hồ sơ trong lô bị từ chối → hủy giao dịch lô, xét lại từng hồ sơ.</summary>
    private sealed class LoCanXetTungHoSoException : Exception
    {
    }

    public async Task<int> ChuyenQuaHanHoanAsync(DateOnly homNay, CancellationToken ct = default)
    {
        var ids = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.TrangThai == TrangThaiSVTrongDot.HOAN_BAO_VE && x.NgayHanHoanBaoVe != null && x.NgayHanHoanBaoVe < homNay)
            .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);

        var dem = 0;
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await KhoaHoSoAsync(id, ct);
            var hoSo = await db.SVTrongDot.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (hoSo is null || hoSo.TrangThai != TrangThaiSVTrongDot.HOAN_BAO_VE || hoSo.NgayHanHoanBaoVe is not { } han || han >= homNay)
            {
                await transaction.CommitAsync(ct);
                continue; // đã được xử lý bởi lượt khác (idempotent)
            }

            var request = new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion), MaChuyen: "T14",
                LyDo: $"Quá hạn hoãn bảo vệ ({han:dd/MM/yyyy}) → làm lại (D01).");
            await workflow.TransitionHeThongAsync(hoSo.Id, request, ct);
            var lichT14 = await thongBao.GhiAsync(hoSo.Id, LoaiNhac.QuaHanHoanBaoVe, han, "Quá hạn hoãn bảo vệ ĐATN",
                $"Đã quá hạn hoãn bảo vệ ({han:dd/MM/yyyy}). Hồ sơ chuyển sang phải làm lại ĐATN (D01).", ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            if (lichT14 is not null) await emailChos.GuiAsync(lichT14.Id, ct);
            dem++;
        }
        return dem;
    }

    private async Task<XetBaoVeKetQuaItem> XetMotHoSoAsync(long svTrongDotId, DotDATN dot, long? nguoiChayId, bool boQuaNeuDauVaoKhongDoi,
        CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await KhoaHoSoAsync(svTrongDotId, ct);
            var hoSo = await db.SVTrongDot.Include(x => x.SinhVien).Include(x => x.CTDT)
                .SingleOrDefaultAsync(x => x.Id == svTrongDotId, ct)
                ?? throw new DomainException("UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ sinh viên trong đợt.");
            if (hoSo.TrangThai is not (TrangThaiSVTrongDot.DA_NOP_QUYEN or TrangThaiSVTrongDot.HOAN_BAO_VE))
                throw new DomainException("UPM_BAO_VE_TRANG_THAI_KHONG_HOP_LE", "Chỉ hồ sơ đã nộp quyển hoặc đang hoãn bảo vệ mới được xét.");

            var ruleSet = await ChonRuleSetAsync(hoSo.SinhVien.KhoaHoc, ct);
            var ykien = await db.YKienGVHD.AsNoTracking().Where(x => x.SVTrongDotId == hoSo.Id)
                .OrderByDescending(x => x.NgayCho).FirstOrDefaultAsync(ct)
                ?? throw new DomainException("UPM_BAO_VE_THIEU_Y_KIEN_GVHD", "Chưa có ý kiến của GVHD (K2).");
            var docDuyet = await db.KetQuaDocDuyet.AsNoTracking().Where(x => x.SVTrongDotId == hoSo.Id && x.NgayQuyet != null)
                .OrderByDescending(x => x.NgayQuyet).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct)
                ?? throw new DomainException("UPM_BAO_VE_THIEU_DOC_DUYET", "Chưa có kết quả đọc duyệt của GVĐD (K3).");
            var tienDo = await db.ThongTinTienDoSV.AsNoTracking().SingleOrDefaultAsync(x => x.SinhVienId == hoSo.SinhVienId, ct)
                ?? throw new DomainException("UPM_XET_GIAO_THIEU_TIEN_DO",
                    "Chưa đồng bộ thông tin tiến độ (kỳ cuối kế hoạch) của sinh viên.");

            var hocPhan = await db.CTDTHocPhan.AsNoTracking().Where(x => x.CTDTId == hoSo.CTDTId)
                .Select(x => new HocPhanCTDT(x.HocPhan.Id, x.HocPhan.MaHP, x.HocPhan.SoTC, x.HocPhan.LoaiHP, x.HocPhan.TinhDiem,
                    x.LaHPThayTheDATN))
                .ToListAsync(ct);
            var bangDiem = await db.BangDiem.AsNoTracking().Where(x => x.SinhVienId == hoSo.SinhVienId)
                .Select(x => new { x.HocPhanId, x.LanHoc, x.TrangThaiDiem, x.Diem4, x.HocPhan.SoTC, x.HocPhan.TinhDiem })
                .ToListAsync(ct);
            var kyLuat = (await db.KyLuatSV.AsNoTracking().Where(x => x.SinhVienId == hoSo.SinhVienId)
                    .Select(x => new { x.MucKyLuat, x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu }).ToListAsync(ct))
                .Select(x => new KyLuat(
                    Enum.TryParse<MucKyLuat>(x.MucKyLuat, true, out var muc) ? muc : MucKyLuat.KhienTrach,
                    x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu))
                .ToArray();

            // GPA: ưu tiên GPA chính thức của QLĐT; nếu chưa có thì tự tính theo CachLayDiemHocLai (BA xác nhận).
            var lanHocDiem = bangDiem.Select(x => new LanHocDiem(x.HocPhanId, x.LanHoc, x.Diem4 ?? 0m, x.SoTC, x.TrangThaiDiem, x.TinhDiem)).ToList();
            var gpaTinhLai = GpaRules.GpaTinhLai(
                lanHocDiem,
                ruleSet.CachLayDiemHocLai);
            var gpaChinhThuc = tienDo.GpaChinhThuc;
            var canhBaoGpa = CanhBaoLechGpa(gpaChinhThuc, gpaTinhLai);

            var hoSoXet = new HoSoXetBaoVe
            {
                KyLuat = kyLuat,
                GVHDDongY = ykien.DongY,
                LyDoGVHD = ykien.LyDoKhongDongY,
                KetQuaGVDD = docDuyet.KetQua,
                // Đã đọc lại vượt số vòng sửa gấp cho phép (D08): GVĐD phải quyết định, không mở vòng 2.
                DaHetVongSuaGap = XetBaoVe.DaHetVongSuaGap(docDuyet.VongDoc, ruleSet.SoVongSuaGap),
                GpaTichLuyTho = gpaChinhThuc ?? gpaTinhLai,
                HocTap = new DuLieuHocTapSV
                {
                    HocPhanCTDT = hocPhan,
                    BangDiem = bangDiem.Select(x => new DiemHocPhan(x.HocPhanId, x.TrangThaiDiem, x.LanHoc)).ToArray(),
                    KyCuoiKeHoach = HocKy.Parse(tienDo.KyCuoiKeHoach),
                },
            };

            var ketLuan = XetBaoVe.Xet(hoSoXet, ThamSoQuyChe.Tu(ruleSet), KyXetCuaDot(dot), clock.Today, _lich!);

            // Job hằng ngày: dữ liệu đầu vào không đổi so với lần xét gần nhất → không ghi snapshot trùng (nợ Phần 11).
            // Phòng ĐT bấm chạy (boQua = false) luôn ghi snapshot.
            var inputHash = XetBaoVeDauVaoHash.Tinh(hoSoXet, lanHocDiem, ketLuan.RuleVersion, gpaChinhThuc, gpaTinhLai, clock.Today);
            var hashLanTruoc = await db.XetDieuKien.AsNoTracking()
                .Where(x => x.SVTrongDotId == hoSo.Id && x.LoaiXet == LoaiXet.BaoVe)
                .OrderByDescending(x => x.Id).Select(x => x.InputHash).FirstOrDefaultAsync(ct);
            if (!boQuaNeuDauVaoKhongDoi || hashLanTruoc != inputHash)
            {
                db.XetDieuKien.Add(TaoSnapshot(hoSo.Id, ruleSet, ketLuan, nguoiChayId, gpaChinhThuc, gpaTinhLai, canhBaoGpa, inputHash));
                await db.SaveChangesAsync(ct);
            }

            var thu = new List<LichNhacViec>();
            await DongBoTrangThaiAsync(hoSo, ketLuan, thu, ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            foreach (var lich in thu) await emailChos.GuiAsync(lich.Id, ct);
            return new XetBaoVeKetQuaItem(hoSo.Id, hoSo.SinhVien.MaSV, ketLuan.KetLuan.ToString(), ketLuan.MaNgoaiLe, ketLuan.LyDo, canhBaoGpa);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    /// <summary>
    /// DA_NOP_QUYEN: DUOC → T10, HOAN → T11 (kèm hạn hoãn), PHAI_LAM_LAI → T12 (Phòng ĐT chạy).
    /// HOAN_BAO_VE: DUOC → T13. Còn lại không chuyển (YEU_CAU_CHINH_SUA chờ T08/T09; HOAN vẫn HOAN chờ hạn T14).
    /// </summary>
    private async Task DongBoTrangThaiAsync(SVTrongDot hoSo, KetQuaXetBaoVe ketLuan, List<LichNhacViec> thu, CancellationToken ct)
    {
        if (hoSo.TrangThai == TrangThaiSVTrongDot.HOAN_BAO_VE)
        {
            if (ketLuan.KetLuan != KetLuanXetBaoVe.DUOC_BAO_VE) return;
            await workflow.TransitionHeThongAsync(hoSo.Id,
                new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion), MaChuyen: "T13", LyDo: Cat(ketLuan.LyDo, 500)), ct);
            var lichT13 = await thongBao.GhiAsync(hoSo.Id, LoaiNhac.DuDieuKienBaoVe, clock.Today, "Đủ điều kiện bảo vệ ĐATN",
                "Hồ sơ ĐATN đã đủ điều kiện bảo vệ sau khi hoãn (K4–K6 đạt) (T13).", ct);
            if (lichT13 is not null) thu.Add(lichT13);
            return;
        }

        var maChuyen = ketLuan.KetLuan switch
        {
            KetLuanXetBaoVe.DUOC_BAO_VE => "T10",
            KetLuanXetBaoVe.HOAN_BAO_VE => "T11",
            KetLuanXetBaoVe.PHAI_LAM_LAI => "T12",
            _ => null,
        };
        if (maChuyen is null) return;

        if (ketLuan.KetLuan == KetLuanXetBaoVe.HOAN_BAO_VE)
        {
            // D01: hạn hoãn = hết học kỳ liền kề; lưu trước khi chuyển để T14 đối chiếu được.
            hoSo.NgayHanHoanBaoVe = ketLuan.NgayHanHoan;
        }
        var request = new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion), MaChuyen: maChuyen, LyDo: Cat(ketLuan.LyDo, 500));
        // T12 cho phép chuyển hệ thống (HeThongDuocPhep): job nền không có người dùng HTTP.
        await workflow.TransitionHeThongAsync(hoSo.Id, request, ct);
    }

    /// <summary>Cảnh báo khi GPA chính thức và GPA tính lại lệch > 0,01 (so trên giá trị đã làm tròn 2 số).</summary>
    internal static string? CanhBaoLechGpa(decimal? chinhThuc, decimal tinhLai)
    {
        if (chinhThuc is not { } ct) return null;
        var a = LamTron.Gpa(ct);
        var b = LamTron.Gpa(tinhLai);
        return Math.Abs(a - b) > 0.01m
            ? $"GPA chính thức {a:0.00} lệch GPA tính lại {b:0.00} (vượt 0,01): cần kiểm tra dữ liệu điểm."
            : null;
    }

    private static XetDieuKien TaoSnapshot(long svTrongDotId, RuleSet ruleSet, KetQuaXetBaoVe ketLuan, long? nguoiChayId,
        decimal? gpaChinhThuc, decimal gpaTinhLai, string? canhBaoGpa, string inputHash)
    {
        var luat = ketLuan.CacLuat.ToDictionary(x => x.MaLuat);
        var snapshot = new XetDieuKien
        {
            SVTrongDotId = svTrongDotId,
            LoaiXet = LoaiXet.BaoVe,
            RuleSetId = ruleSet.Id,
            RuleVersion = ketLuan.RuleVersion,
            ThoiDiemXet = DateTime.UtcNow,
            NguoiChayId = nguoiChayId,
            KetQua = ketLuan.KetLuan.ToString(),
            MaNgoaiLe = ketLuan.MaNgoaiLe,
            TCChuaTichLuy = ketLuan.TCConThieu.Sum(c => c.SoTC),
            GpaTichLuy = ketLuan.GpaLamTron,
            GpaChinhThuc = gpaChinhThuc,
            GpaTinhLai = LamTron.Gpa(gpaTinhLai),
            CanhBaoGpa = canhBaoGpa,
            K1_KyLuat = luat[MaLuat.K1].Dat,
            K2_GVHD = luat[MaLuat.K2].Dat,
            K3_GVDD = luat[MaLuat.K3].Dat,
            K4_DuTC = luat[MaLuat.K4].Dat,
            K5_Gpa = luat[MaLuat.K5].Dat,
            K6_TTTN = luat[MaLuat.K6].Dat,
            LyDo = Cat(ketLuan.LyDo, 500),
            InputHash = inputHash,
        };
        foreach (var c in ketLuan.TCConThieu)
        {
            snapshot.ChiTiets.Add(new XetDieuKienChiTiet
            {
                HocPhanId = c.HocPhanId,
                SoTC = c.SoTC,
                LoaiNo = c.LoaiNo,
                BiLoaiTru = c.BiLoaiTru,
                MaNgoaiLe = c.MaNgoaiLe,
                LyDo = Cat(c.LyDo, 300),
            });
        }
        return snapshot;
    }

    /// <summary>Kỳ xét = năm học bắt đầu của đợt + học kỳ của đợt (cùng quy ước với xét giao).</summary>
    private static HocKy KyXetCuaDot(DotDATN dot) =>
        new(int.Parse(dot.NamHoc.AsSpan(0, 4), CultureInfo.InvariantCulture), dot.HocKy);

    /// <summary>A15/A16: RuleSet theo KHÓA sinh viên. Nạp một lần trong lượt chạy (bộ đệm theo runner, scoped theo job).</summary>
    private async Task<RuleSet> ChonRuleSetAsync(int khoaHoc, CancellationToken ct)
    {
        if (_anhXaRuleSet is null || _ruleSetTheoMa is null)
        {
            var rows = await db.RuleSetKhoaHoc.AsNoTracking()
                .Select(x => new { x.RuleSet.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan }).ToListAsync(ct);
            _anhXaRuleSet = rows.Select(x => new AnhXaRuleSetKhoa(x.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan)).ToList();
            _ruleSetTheoMa = await db.RuleSet.AsNoTracking().ToDictionaryAsync(x => x.MaRuleSet, StringComparer.Ordinal, ct);
        }
        return _ruleSetTheoMa[ChonRuleSet.TheoKhoa(khoaHoc, _anhXaRuleSet).MaRuleSet];
    }

    /// <summary>Khóa độc quyền theo hồ sơ trong transaction hiện tại (giải phóng khi commit/rollback).</summary>
    private async Task KhoaHoSoAsync(long svTrongDotId, CancellationToken ct)
    {
        var resource = $"upm:xet-bao-ve:{svTrongDotId.ToString(CultureInfo.InvariantCulture)}";
        _ = await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @r int;
            EXEC @r = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
            IF @r < 0 THROW 51002, N'Không giữ được khóa xét bảo vệ của hồ sơ.', 1;
            """, ct);
    }

    private static string Cat(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
