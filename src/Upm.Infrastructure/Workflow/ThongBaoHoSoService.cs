using Microsoft.EntityFrameworkCore;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Workflow;

/// <summary>
/// Thông báo chuyển trạng thái hồ sơ bảo vệ (T13, T14): ghi thông báo trong app cho SV và GVHD còn hiệu lực, và
/// xếp email vào hàng đợi <see cref="LichNhacViec"/> + <see cref="EmailCho"/>. Việc gửi do <c>EmailChoService</c>
/// thực hiện SAU commit; lỗi SMTP được job gửi lại xử lý (Phần 11.2c + P4).
/// </summary>
public sealed class ThongBaoHoSoService(UpmDbContext db)
{
    /// <summary>
    /// Ghi bản nhắc + thông báo + thư chờ trong transaction hiện tại (chưa SaveChanges – người gọi lưu cùng transaction).
    /// Trả về bản nhắc mới (để gửi sau commit), hoặc null nếu (hồ sơ, loại, hạn) đã có bản nhắc (không ghi trùng).
    /// </summary>
    public async Task<LichNhacViec?> GhiAsync(long hoSoId, LoaiNhac loai, DateOnly hanNgay, string tieuDe, string noiDung, CancellationToken ct)
    {
        if (await db.LichNhacViec.AnyAsync(x => x.SVTrongDotId == hoSoId && x.LoaiNhac == loai && x.HanNgay == hanNgay, ct))
            return null;

        var lich = new LichNhacViec { SVTrongDotId = hoSoId, LoaiNhac = loai, HanNgay = hanNgay, DaGui = false };
        db.LichNhacViec.Add(lich);

        var hoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == hoSoId)
            .Select(x => new { x.SinhVienId, EmailSv = x.SinhVien.Email }).SingleAsync(ct);
        var gvs = await db.PhanCong.AsNoTracking()
            .Where(p => p.SVTrongDotId == hoSoId && p.VaiTro == VaiTroPhanCong.GVHD && p.NgayKetThuc == null)
            .Select(p => new { p.GiangVienId, EmailGv = p.GiangVien.Email }).ToListAsync(ct);
        var gvIds = gvs.Select(x => x.GiangVienId).ToList();
        var taiKhoan = await db.TaiKhoan.AsNoTracking()
            .Where(t => t.SinhVienId == hoSo.SinhVienId || (t.GiangVienId != null && gvIds.Contains(t.GiangVienId.Value)))
            .Select(t => new { t.Id, t.SinhVienId, t.GiangVienId, t.Email }).ToListAsync(ct);

        foreach (var tk in taiKhoan)
        {
            db.ThongBao.Add(new ThongBao { TaiKhoanId = tk.Id, TieuDe = tieuDe, NoiDung = noiDung });
            // Ưu tiên email nghiệp vụ của SV/GV, không có thì dùng email tài khoản (cùng quy tắc với nhắc việc).
            var diaChi = tk.SinhVienId == hoSo.SinhVienId
                ? (hoSo.EmailSv ?? tk.Email)
                : (gvs.FirstOrDefault(g => g.GiangVienId == tk.GiangVienId)?.EmailGv ?? tk.Email);
            if (!string.IsNullOrWhiteSpace(diaChi))
                lich.EmailChos.Add(new EmailCho { DiaChi = diaChi, TieuDe = tieuDe, NoiDung = noiDung });
        }

        if (lich.EmailChos.Count == 0)
        {
            lich.DaGui = true;
            lich.GuiLuc = DateTime.UtcNow;
        }
        return lich;
    }
}
