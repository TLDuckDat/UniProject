using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Upm.Application.TienDo;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Workflow;

/// <summary>Email chờ gửi: chỉ gửi SAU khi transaction đã commit.</summary>
public sealed record EmailChoGui(string DenEmail, string TieuDe, string NoiDung);

/// <summary>
/// Thông báo chuyển trạng thái hồ sơ bảo vệ (T13, T14): ghi thông báo trong app cho SV và GVHD còn hiệu lực, rồi gửi email.
/// Chống gửi trùng bằng <see cref="LichNhacViec"/> (UK: hồ sơ + loại nhắc + hạn) – cùng cơ chế với job nhắc việc (Phần 9).
/// </summary>
public sealed class ThongBaoHoSoService(UpmDbContext db, IEmailSender email, ILogger<ThongBaoHoSoService> logger)
{
    /// <summary>
    /// Ghi bản nhắc + thông báo trong transaction hiện tại (chưa SaveChanges – người gọi lưu cùng transaction).
    /// Trả về danh sách email cần gửi sau commit; rỗng nếu (hồ sơ, loại, hạn) đã có bản nhắc.
    /// </summary>
    public async Task<List<EmailChoGui>> GhiAsync(long hoSoId, LoaiNhac loai, DateOnly hanNgay, string tieuDe, string noiDung, CancellationToken ct)
    {
        var emails = new List<EmailChoGui>();
        if (await db.LichNhacViec.AnyAsync(x => x.SVTrongDotId == hoSoId && x.LoaiNhac == loai && x.HanNgay == hanNgay, ct))
            return emails;

        db.LichNhacViec.Add(new LichNhacViec
        {
            SVTrongDotId = hoSoId,
            LoaiNhac = loai,
            HanNgay = hanNgay,
            DaGui = true,
            GuiLuc = DateTime.UtcNow,
        });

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
            if (!string.IsNullOrWhiteSpace(diaChi)) emails.Add(new EmailChoGui(diaChi, tieuDe, noiDung));
        }
        return emails;
    }

    /// <summary>Gửi các email đã ghi. Lỗi gửi chỉ ghi log: bản nhắc đã ghi nên không gửi lại (không retry tự động).</summary>
    public async Task GuiEmailAsync(IEnumerable<EmailChoGui> thu, CancellationToken ct)
    {
        foreach (var t in thu)
        {
            try
            {
                await email.GuiAsync(t.DenEmail, t.TieuDe, t.NoiDung, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Lỗi gửi email thông báo bảo vệ tới {Email}.", t.DenEmail);
            }
        }
    }
}
