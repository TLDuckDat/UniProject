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

namespace Upm.Infrastructure.Workflow;

/// <summary>
/// UC-4 · Xét điều kiện bảo vệ K1–K6. Mỗi hồ sơ một transaction + applock. Lỗi dữ liệu của MỘT SV ghi vào danh sách lỗi.
/// Mỗi lần xét ghi snapshot LoaiXet.BaoVe mới (lịch sử xét, không sửa snapshot cũ).
/// </summary>
public sealed class XetBaoVeBatchRunner(
    UpmDbContext db,
    IWorkflowService workflow,
    IClock clock,
    ILichHocKy lichHocKy) : IXetBaoVeBatchRunner
{
    /// <summary>Số hồ sơ mỗi lô: sau mỗi lô dọn ChangeTracker để job dài không phình bộ nhớ.</summary>
    internal const int KichThuocLo = 50;

    private const int SoLoiGhiLaiToiDa = 200;

    public async Task<XetBaoVeTongKet> ChayAsync(long dotId, long? nguoiChayId, IProgress<XetBaoVeTienDo>? progress = null, CancellationToken ct = default,
        bool boQuaNeuDauVaoKhongDoi = false)
    {
        var dot = await db.DotDATN.AsNoTracking().SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt để xét bảo vệ.");
        if (dot.TrangThai == TrangThaiDot.Dong)
            throw new DomainException("UPM_DOT_DA_DONG", "Đợt đã đóng, không thể chạy xét bảo vệ.");

        var ids = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && (x.TrangThai == TrangThaiSVTrongDot.DA_NOP_QUYEN || x.TrangThai == TrangThaiSVTrongDot.HOAN_BAO_VE))
            .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);

        var ketQua = new List<XetBaoVeKetQuaItem>();
        var loi = new List<XetBaoVeLoiItem>();
        progress?.Report(new XetBaoVeTienDo(0, ids.Count, []));
        foreach (var lo in ids.Chunk(KichThuocLo))
        {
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
                    if (loi.Count < SoLoiGhiLaiToiDa) loi.Add(new XetBaoVeLoiItem(id, maSV, ex.Code, ex.Message));
                }
                progress?.Report(new XetBaoVeTienDo(ketQua.Count + loi.Count, ids.Count, loi.ToArray()));
            }
            db.ChangeTracker.Clear();
        }
        return new XetBaoVeTongKet(ids.Count, ketQua, loi);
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
            await ThongBaoAsync(hoSo.Id, "Quá hạn hoãn bảo vệ ĐATN",
                $"Đã quá hạn hoãn bảo vệ ({han:dd/MM/yyyy}). Hồ sơ chuyển sang phải làm lại ĐATN (D01).", ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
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

            var ketLuan = XetBaoVe.Xet(hoSoXet, ThamSoQuyChe.Tu(ruleSet), KyXetCuaDot(dot), clock.Today, lichHocKy);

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

            await DongBoTrangThaiAsync(hoSo, ketLuan, ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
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
    private async Task DongBoTrangThaiAsync(SVTrongDot hoSo, KetQuaXetBaoVe ketLuan, CancellationToken ct)
    {
        if (hoSo.TrangThai == TrangThaiSVTrongDot.HOAN_BAO_VE)
        {
            if (ketLuan.KetLuan != KetLuanXetBaoVe.DUOC_BAO_VE) return;
            await workflow.TransitionHeThongAsync(hoSo.Id,
                new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion), MaChuyen: "T13", LyDo: Cat(ketLuan.LyDo, 500)), ct);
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

    /// <summary>Thông báo SV và GVHD còn hiệu lực (D01/T14).</summary>
    private async Task ThongBaoAsync(long hoSoId, string tieuDe, string noiDung, CancellationToken ct)
    {
        var hoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == hoSoId)
            .Select(x => new { x.SinhVienId, x.Id }).SingleAsync(ct);
        var gvIds = await db.PhanCong.AsNoTracking()
            .Where(p => p.SVTrongDotId == hoSo.Id && p.VaiTro == VaiTroPhanCong.GVHD && p.NgayKetThuc == null)
            .Select(p => p.GiangVienId).ToListAsync(ct);
        var taiKhoan = await db.TaiKhoan.AsNoTracking()
            .Where(t => t.SinhVienId == hoSo.SinhVienId || (t.GiangVienId != null && gvIds.Contains(t.GiangVienId.Value)))
            .Select(t => t.Id).ToListAsync(ct);
        foreach (var tk in taiKhoan)
        {
            db.ThongBao.Add(new ThongBao { TaiKhoanId = tk, TieuDe = tieuDe, NoiDung = noiDung });
        }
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

    private async Task<RuleSet> ChonRuleSetAsync(int khoaHoc, CancellationToken ct)
    {
        var rows = await db.RuleSetKhoaHoc.AsNoTracking()
            .Select(x => new { x.RuleSet.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan }).ToListAsync(ct);
        var anhXa = rows.Select(x => new AnhXaRuleSetKhoa(x.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan)).ToList();
        var ruleSets = await db.RuleSet.AsNoTracking().ToDictionaryAsync(x => x.MaRuleSet, StringComparer.Ordinal, ct);
        return ruleSets[ChonRuleSet.TheoKhoa(khoaHoc, anhXa).MaRuleSet];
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
