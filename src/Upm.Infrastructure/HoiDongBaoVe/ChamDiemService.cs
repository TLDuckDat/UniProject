using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// Phiếu điểm của thành viên Hội đồng (Phần 12.1): chỉ thành viên CÓ MẶT, khi Hội đồng đã mở phiên và buổi còn dự kiến.
/// Phiếu của người khác không được trả về; nộp xong thì khóa; Thư ký nhập hộ có cờ NhapHo (E11).
/// </summary>
public sealed class ChamDiemService(UpmDbContext db, ICurrentUser currentUser, IClock clock) : IChamDiemService
{
    public async Task<PhieuDiemItem?> PhieuCuaToiAsync(long lichBaoVeId, CancellationToken ct = default)
    {
        var (_, tv) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        var phieu = await db.PhieuDiem.AsNoTracking()
            .SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId && x.ThanhVienHoiDongId == tv.Id, ct);
        return phieu is null ? null : Map(phieu);
    }

    public async Task<TinhTrangPhieuItem> TinhTrangAsync(long lichBaoVeId, CancellationToken ct = default)
    {
        var (lich, _) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        var soCoMat = await db.ThanhVienHoiDong.AsNoTracking()
            .CountAsync(t => t.HoiDongId == lich.HoiDongId && t.CoMat && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id), ct);
        var soDaNop = await db.PhieuDiem.AsNoTracking()
            .CountAsync(p => p.LichBaoVeId == lichBaoVeId && p.DaNop && p.ThanhVienHoiDong.CoMat
                && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == p.ThanhVienHoiDongId), ct);
        return new TinhTrangPhieuItem(lichBaoVeId, soCoMat, soDaNop);
    }

    public async Task<PhieuDiemItem> LuuPhieuAsync(long lichBaoVeId, LuuPhieuDiemRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var (lich, tv) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        KiemTraDuocChamDiem(lich);
        if (!tv.CoMat) throw Loi("UPM_CHI_THANH_VIEN_CO_MAT", "Chỉ thành viên có mặt mới nhập được phiếu điểm.");
        PhieuDiemRules.KiemTraDiem(r.Diem);

        var phieu = await db.PhieuDiem.SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId && x.ThanhVienHoiDongId == tv.Id, ct);
        if (phieu is { DaNop: true }) throw Loi("UPM_PHIEU_DA_NOP", "Phiếu đã nộp, không sửa được.");
        if (phieu is null)
        {
            phieu = new PhieuDiem { LichBaoVeId = lichBaoVeId, ThanhVienHoiDongId = tv.Id };
            db.PhieuDiem.Add(phieu);
        }
        phieu.Diem = r.Diem;
        phieu.NhanXet = r.NhanXet?.Trim();
        phieu.SVKhongGiaiTrinhDuoc = r.SVKhongGiaiTrinhDuoc;
        phieu.NhapHo = false;
        phieu.NguoiNhapId = LayTaiKhoan();
        phieu.NgayNhap = clock.Now.UtcDateTime;
        await db.SaveChangesAsync(ct);
        return Map(phieu);
    }

    public async Task<PhieuDiemItem> NopPhieuAsync(long lichBaoVeId, CancellationToken ct = default)
    {
        var (lich, tv) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        KiemTraDuocChamDiem(lich);
        if (!tv.CoMat) throw Loi("UPM_CHI_THANH_VIEN_CO_MAT", "Chỉ thành viên có mặt mới nộp được phiếu điểm.");
        var phieu = await db.PhieuDiem.SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId && x.ThanhVienHoiDongId == tv.Id, ct)
            ?? throw Loi("UPM_PHIEU_CHUA_CO_DIEM", "Chưa nhập điểm, không nộp được phiếu.");
        if (phieu.DaNop) throw Loi("UPM_PHIEU_DA_NOP", "Phiếu đã nộp.");
        PhieuDiemRules.KiemTraNhanXet(phieu.Diem, phieu.SVKhongGiaiTrinhDuoc, phieu.NhanXet, await NguongDatAsync(lich.SVTrongDotId, ct));
        phieu.DaNop = true;
        await db.SaveChangesAsync(ct);
        return Map(phieu);
    }

    public async Task<PhieuDiemItem> NhapHoAsync(long lichBaoVeId, long thanhVienHoiDongId, LuuPhieuDiemRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var (lich, thuKy) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        KiemTraDuocChamDiem(lich);
        if (thuKy.ChucDanh != ChucDanhHoiDong.ThuKy) throw Loi("UPM_CHI_THU_KY_NHAP_HO", "Chỉ Thư ký Hội đồng mới nhập điểm hộ.");

        var nguoi = await db.ThanhVienHoiDong.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == thanhVienHoiDongId && x.HoiDongId == lich.HoiDongId
                && !db.ThanhVienHoiDong.Any(r2 => r2.ThayTheChoId == x.Id), ct)
            ?? throw Loi("UPM_NHAP_HO_KHONG_HOP_LE", "Thành viên không thuộc Hội đồng này.");
        if (!nguoi.CoMat) throw Loi("UPM_NHAP_HO_KHONG_HOP_LE", "Chỉ nhập hộ cho thành viên có mặt.");
        PhieuDiemRules.KiemTraDiem(r.Diem);
        PhieuDiemRules.KiemTraNhanXet(r.Diem, r.SVKhongGiaiTrinhDuoc, r.NhanXet, await NguongDatAsync(lich.SVTrongDotId, ct));

        var phieu = await db.PhieuDiem.SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId && x.ThanhVienHoiDongId == nguoi.Id, ct);
        if (phieu is { DaNop: true }) throw Loi("UPM_PHIEU_DA_NOP", "Thành viên này đã nộp phiếu, không nhập hộ được.");
        if (phieu is null)
        {
            phieu = new PhieuDiem { LichBaoVeId = lichBaoVeId, ThanhVienHoiDongId = nguoi.Id };
            db.PhieuDiem.Add(phieu);
        }
        phieu.Diem = r.Diem;
        phieu.NhanXet = r.NhanXet?.Trim();
        phieu.SVKhongGiaiTrinhDuoc = r.SVKhongGiaiTrinhDuoc;
        phieu.NhapHo = true;
        phieu.DaNop = true;
        phieu.NguoiNhapId = LayTaiKhoan();
        phieu.NgayNhap = clock.Now.UtcDateTime;
        await db.SaveChangesAsync(ct);
        return Map(phieu);
    }

    /// <summary>Buổi bảo vệ và thành viên Hội đồng (còn hiệu lực) của người đang đăng nhập; ném lỗi nếu không phải thành viên.</summary>
    private async Task<(LichBaoVe Lich, ThanhVienHoiDong ThanhVien)> LayBuoiVaThanhVienAsync(long lichBaoVeId, CancellationToken ct)
    {
        var lich = await db.LichBaoVe.Include(x => x.HoiDong).SingleOrDefaultAsync(x => x.Id == lichBaoVeId, ct)
            ?? throw Loi("UPM_LICH_NOT_FOUND", "Không tìm thấy lịch bảo vệ.");
        if (currentUser.GiangVienId is not { } gv)
            throw Loi("UPM_CHI_THANH_VIEN_HOI_DONG", "Chỉ thành viên Hội đồng của buổi này mới chấm điểm.");
        var tv = await db.ThanhVienHoiDong.FirstOrDefaultAsync(t => t.HoiDongId == lich.HoiDongId && t.GiangVienId == gv
            && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id), ct)
            ?? throw Loi("UPM_CHI_THANH_VIEN_HOI_DONG", "Chỉ thành viên Hội đồng của buổi này mới chấm điểm.");
        return (lich, tv);
    }

    private static void KiemTraDuocChamDiem(LichBaoVe lich)
    {
        if (lich.HoiDong.TrangThai == TrangThaiHoiDong.DaChot) throw Loi("UPM_HOI_DONG_DA_CHOT", "Hội đồng đã chốt điểm.");
        if (lich.HoiDong.TrangThai != TrangThaiHoiDong.DaMoPhien) throw Loi("UPM_HOI_DONG_CHUA_MO_PHIEN", "Hội đồng chưa mở phiên bảo vệ.");
        if (lich.TrangThai != TrangThaiLichBaoVe.DuKien) throw Loi("UPM_LICH_KHONG_CHAM", "Buổi bảo vệ này không còn ở trạng thái chấm điểm.");
    }

    private long LayTaiKhoan() =>
        currentUser.TaiKhoanId ?? throw Loi("UPM_CHUA_DANG_NHAP", "Cần đăng nhập để nhập phiếu điểm.");

    private static PhieuDiemItem Map(PhieuDiem p) => new(p.LichBaoVeId, p.ThanhVienHoiDongId, p.Diem, p.NhanXet, p.DaNop, p.NhapHo, p.SVKhongGiaiTrinhDuoc);

    /// <summary>Ngưỡng đạt ĐATN (E09) lấy từ RuleSet theo khóa của SV, không hard-code.</summary>
    private async Task<decimal> NguongDatAsync(long svTrongDotId, CancellationToken ct)
    {
        var khoaHoc = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == svTrongDotId).Select(x => x.SinhVien.KhoaHoc).SingleAsync(ct);
        var ruleSet = await RuleSetTheoKhoa.RuleSetAsync(db, khoaHoc, ct);
        return ThamSoTinhDiem.Tu(ruleSet, null).DiemDatDATN;
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
