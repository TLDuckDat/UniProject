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
/// UC-4 · Xét điều kiện bảo vệ K1–K6 cho hồ sơ DA_NOP_QUYEN. Mỗi hồ sơ một transaction + applock.
/// Lỗi dữ liệu của MỘT SV được ghi vào danh sách lỗi, không dừng cả đợt.
/// Snapshot LoaiXet.BaoVe mới mỗi lần chạy (không sửa snapshot cũ – đặc tả: lưu lịch sử xét).
/// </summary>
public sealed class XetBaoVeBatchRunner(
    UpmDbContext db,
    IWorkflowService workflow,
    IClock clock,
    ILichHocKy lichHocKy) : IXetBaoVeBatchRunner
{
    public async Task<XetBaoVeTongKet> ChayAsync(long dotId, long? nguoiChayId, CancellationToken ct = default)
    {
        var dot = await db.DotDATN.AsNoTracking().SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt để xét bảo vệ.");
        if (dot.TrangThai == TrangThaiDot.Dong)
            throw new DomainException("UPM_DOT_DA_DONG", "Đợt đã đóng, không thể chạy xét bảo vệ.");

        var ids = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.DA_NOP_QUYEN)
            .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);

        var ketQua = new List<XetBaoVeKetQuaItem>();
        var loi = new List<XetBaoVeLoiItem>();
        foreach (var lo in ids.Chunk(50))
        {
            foreach (var id in lo)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    ketQua.Add(await XetMotHoSoAsync(id, dot, nguoiChayId, ct));
                }
                catch (DomainException ex)
                {
                    var maSV = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == id).Select(x => x.SinhVien.MaSV).SingleAsync(ct);
                    loi.Add(new XetBaoVeLoiItem(id, maSV, ex.Code, ex.Message));
                }
            }
            db.ChangeTracker.Clear();
        }
        return new XetBaoVeTongKet(ids.Count, ketQua, loi);
    }

    private async Task<XetBaoVeKetQuaItem> XetMotHoSoAsync(long svTrongDotId, DotDATN dot, long? nguoiChayId, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await KhoaHoSoAsync(svTrongDotId, ct);
            var hoSo = await db.SVTrongDot.Include(x => x.SinhVien).Include(x => x.CTDT)
                .SingleOrDefaultAsync(x => x.Id == svTrongDotId, ct)
                ?? throw new DomainException("UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ sinh viên trong đợt.");
            if (hoSo.TrangThai != TrangThaiSVTrongDot.DA_NOP_QUYEN)
                throw new DomainException("UPM_BAO_VE_TRANG_THAI_KHONG_HOP_LE", "Chỉ hồ sơ đã nộp quyển mới được xét bảo vệ.");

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

            // GPA: tự tính từ bảng điểm theo CachLayDiemHocLai; nếu QLĐT đã có GPA chính thức thì ƯU TIÊN (BA).
            var gpaTinhLai = GpaRules.GpaTinhLai(
                bangDiem.Select(x => new LanHocDiem(x.HocPhanId, x.LanHoc, x.Diem4 ?? 0m, x.SoTC, x.TrangThaiDiem, x.TinhDiem)).ToList(),
                ruleSet.CachLayDiemHocLai);
            var gpaChinhThuc = tienDo.GpaChinhThuc;
            var canhBaoGpa = CanhBaoLechGpa(gpaChinhThuc, gpaTinhLai);

            var hoSoXet = new HoSoXetBaoVe
            {
                KyLuat = kyLuat,
                GVHDDongY = ykien.DongY,
                LyDoGVHD = ykien.LyDoKhongDongY,
                KetQuaGVDD = docDuyet.KetQua,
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

            var snapshot = TaoSnapshot(hoSo.Id, ruleSet, ketLuan, nguoiChayId, gpaChinhThuc, gpaTinhLai, canhBaoGpa);
            db.XetDieuKien.Add(snapshot);
            await db.SaveChangesAsync(ct);

            await DongBoTrangThaiAsync(hoSo, ketLuan, nguoiChayId, ct);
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
    /// DUOC_BAO_VE → T10 (hệ thống); HOAN_BAO_VE → T11 (hệ thống); PHAI_LAM_LAI → T12 (do Phòng ĐT chạy lượt xét).
    /// YEU_CAU_CHINH_SUA: không chuyển, chờ sửa gấp theo T08/T09.
    /// </summary>
    private async Task DongBoTrangThaiAsync(SVTrongDot hoSo, KetQuaXetBaoVe ketLuan, long? nguoiChayId, CancellationToken ct)
    {
        var (maChuyen, laHeThong) = ketLuan.KetLuan switch
        {
            KetLuanXetBaoVe.DUOC_BAO_VE => ("T10", true),
            KetLuanXetBaoVe.HOAN_BAO_VE => ("T11", true),
            KetLuanXetBaoVe.PHAI_LAM_LAI => ("T12", false),
            _ => (null, false),
        };
        if (maChuyen is null) return;

        var request = new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion), MaChuyen: maChuyen,
            LyDo: Cat(ketLuan.LyDo, 500));
        _ = laHeThong
            ? await workflow.TransitionHeThongAsync(hoSo.Id, request, ct)
            : await workflow.TransitionAsync(hoSo.Id, request, ct);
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
        decimal? gpaChinhThuc, decimal gpaTinhLai, string? canhBaoGpa)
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
