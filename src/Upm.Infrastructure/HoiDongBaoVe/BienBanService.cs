using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.TienDo;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// Biên bản buổi bảo vệ (Phần 12.4): Thư ký lập (chênh lệch tính từ phiếu có mặt), Chủ tịch xác nhận khi chênh lệch ≥ ngưỡng (E10).
/// Ngưỡng lấy từ RuleSet theo khóa SV (ThamSoTinhDiem.NguongChenhLech), không hard-code.
/// </summary>
public sealed class BienBanService(UpmDbContext db, ICurrentUser currentUser, IClock clock, IPdfRenderer pdf) : IBienBanService
{
    public async Task<BienBanItem> LapAsync(long lichBaoVeId, LapBienBanRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var (lich, thuKy) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        if (thuKy.ChucDanh != ChucDanhHoiDong.ThuKy) throw Loi("UPM_CHI_THU_KY_LAP_BIEN_BAN", "Chỉ Thư ký Hội đồng lập biên bản.");
        if (string.IsNullOrWhiteSpace(r.NoiDung)) throw Loi("UPM_BIEN_BAN_THIEU_NOI_DUNG", "Biên bản cần có nội dung.");

        var phieu = await db.PhieuDiem.AsNoTracking()
            .Where(p => p.LichBaoVeId == lichBaoVeId && p.DaNop && p.ThanhVienHoiDong.CoMat
                && !db.ThanhVienHoiDong.Any(x => x.ThayTheChoId == p.ThanhVienHoiDongId))
            .Select(p => p.Diem).ToListAsync(ct);
        var chenhLech = phieu.Count == 0 ? 0m : phieu.Max() - phieu.Min();

        var bb = await db.BienBan.SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId, ct);
        if (bb is null)
        {
            bb = new BienBan { LichBaoVeId = lichBaoVeId };
            db.BienBan.Add(bb);
        }
        // Đổi chênh lệch sau khi xác nhận → phải xác nhận lại.
        if (bb.ChenhLechMax != chenhLech) bb.ChuTichXacNhan = false;
        bb.ThuKyId = thuKy.Id;
        bb.NoiDung = r.NoiDung.Trim();
        bb.NgayLap = clock.Now.UtcDateTime;
        bb.ChenhLechMax = chenhLech;
        await db.SaveChangesAsync(ct);
        return await MapAsync(lich, bb, ct);
    }

    public async Task<BienBanItem> XacNhanAsync(long lichBaoVeId, CancellationToken ct = default)
    {
        var (lich, chuTich) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        if (chuTich.ChucDanh != ChucDanhHoiDong.ChuTich) throw Loi("UPM_CHI_CHU_TICH_XAC_NHAN", "Chỉ Chủ tịch Hội đồng xác nhận biên bản.");
        var bb = await db.BienBan.SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId, ct)
            ?? throw Loi("UPM_BIEN_BAN_CHUA_LAP", "Thư ký chưa lập biên bản.");
        bb.ChuTichXacNhan = true;
        bb.XacNhanLuc = clock.Now.UtcDateTime;
        await db.SaveChangesAsync(ct);
        return await MapAsync(lich, bb, ct);
    }

    public async Task<BienBanItem?> LayAsync(long lichBaoVeId, CancellationToken ct = default)
    {
        var (lich, _) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        var bb = await db.BienBan.AsNoTracking().SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId, ct);
        return bb is null ? null : await MapAsync(lich, bb, ct);
    }

    /// <summary>PDF biên bản (BA 12.8): chỉ thành viên Hội đồng còn hiệu lực của buổi (kiểm trong LayBuoiVaThanhVienAsync).</summary>
    public async Task<(byte[] Noi, string TenFile)> XuatPdfAsync(long lichBaoVeId, CancellationToken ct = default)
    {
        var (lich, _) = await LayBuoiVaThanhVienAsync(lichBaoVeId, ct);
        var bb = await db.BienBan.AsNoTracking().SingleOrDefaultAsync(x => x.LichBaoVeId == lichBaoVeId, ct)
            ?? throw new DomainException("UPM_BIEN_BAN_CHUA_LAP", "Chưa lập biên bản cho buổi bảo vệ này.");
        var mapped = await MapAsync(lich, bb, ct);

        var buoi = await db.LichBaoVe.AsNoTracking().Where(x => x.Id == lichBaoVeId).Select(x => new
        {
            x.NgayBaoVe, x.Ca, TenPhong = x.PhongBaoVe.TenPhong, x.HoiDong.MaHD, TenDot = x.HoiDong.Dot.TenDot, x.HoiDong.Dot.NamHoc,
            x.SVTrongDot.SinhVien.MaSV, x.SVTrongDot.SinhVien.HoTen, TenDeTai = x.SVTrongDot.DeTai != null ? x.SVTrongDot.DeTai.TenDeTai : null,
        }).SingleAsync(ct);
        var thuKy = await db.ThanhVienHoiDong.AsNoTracking().Where(x => x.Id == bb.ThuKyId).Select(x => x.GiangVien.HoTen).SingleAsync(ct);
        var thanhVien = await db.ThanhVienHoiDong.AsNoTracking()
            .Where(x => x.HoiDongId == lich.HoiDongId && x.CoMat)
            .OrderBy(x => x.ChucDanh).ThenBy(x => x.GiangVien.HoTen)
            .Select(x => new { x.ChucDanh, x.GiangVien.HoTen }).ToListAsync(ct);

        static string NhanChucDanh(ChucDanhHoiDong cd) => cd switch
        {
            ChucDanhHoiDong.ChuTich => "Chủ tịch",
            ChucDanhHoiDong.ThuKy => "Thư ký",
            _ => "Ủy viên",
        };

        var noi = pdf.DungBienBan(new BienBanPdfDuLieu(
            buoi.TenDot, buoi.NamHoc, buoi.MaHD, buoi.NgayBaoVe, buoi.Ca, buoi.TenPhong, buoi.MaSV, buoi.HoTen,
            buoi.TenDeTai ?? string.Empty, bb.NoiDung, bb.ChenhLechMax, mapped.NguongChenhLech, bb.ChuTichXacNhan, thuKy,
            thanhVien.Select(x => new BienBanPdfThanhVien(NhanChucDanh(x.ChucDanh), x.HoTen)).ToList()));
        return (noi, $"bien-ban-{buoi.MaSV}-{buoi.NgayBaoVe:yyyyMMdd}.pdf");
    }

    private async Task<BienBanItem> MapAsync(LichBaoVe lich, BienBan bb, CancellationToken ct)
    {
        var khoaHoc = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == lich.SVTrongDotId).Select(x => x.SinhVien.KhoaHoc).SingleAsync(ct);
        var ruleSet = await RuleSetTheoKhoa.RuleSetAsync(db, khoaHoc, ct);
        var nguong = ThamSoTinhDiem.Tu(ruleSet, null).NguongChenhLech;
        return new BienBanItem(bb.LichBaoVeId, bb.NoiDung, bb.ChenhLechMax, nguong,
            CanChuTichXacNhan: bb.ChenhLechMax >= nguong, ChuTichXacNhan: bb.ChuTichXacNhan, NgayLap: bb.NgayLap);
    }

    /// <summary>Buổi bảo vệ và thành viên Hội đồng (còn hiệu lực) của người đang đăng nhập.</summary>
    private async Task<(LichBaoVe Lich, ThanhVienHoiDong ThanhVien)> LayBuoiVaThanhVienAsync(long lichBaoVeId, CancellationToken ct)
    {
        var lich = await db.LichBaoVe.Include(x => x.HoiDong).SingleOrDefaultAsync(x => x.Id == lichBaoVeId, ct)
            ?? throw Loi("UPM_LICH_NOT_FOUND", "Không tìm thấy lịch bảo vệ.");
        if (currentUser.GiangVienId is not { } gv) throw Loi("UPM_CHI_THANH_VIEN_HOI_DONG", "Chỉ thành viên Hội đồng của buổi này mới thao tác được.");
        var tv = await db.ThanhVienHoiDong.FirstOrDefaultAsync(t => t.HoiDongId == lich.HoiDongId && t.GiangVienId == gv
            && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id), ct)
            ?? throw Loi("UPM_CHI_THANH_VIEN_HOI_DONG", "Chỉ thành viên Hội đồng của buổi này mới thao tác được.");
        return (lich, tv);
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
