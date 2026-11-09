using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Upm.Application.TienDo;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.TienDo;

/// <summary>
/// Hàng đợi email của bản nhắc (LichNhacViec → EmailCho). Gửi từng người nhận; thư lỗi tăng SoLanThu và ghi LoiCuoi.
/// Mỗi bản nhắc gửi lại tối đa <see cref="SoLanGuiToiDa"/> lần. DaGui của bản nhắc = true khi không còn thư chờ.
/// Dùng chung cho thông báo chuyển trạng thái (T13/T14) và nhắc việc (Phần 9).
/// </summary>
public sealed class EmailChoService(UpmDbContext db, IEmailSender email, ILogger<EmailChoService> logger)
{
    public const int SoLanGuiToiDa = 5;

    /// <summary>Gửi các thư chờ của một bản nhắc. Trả về số thư gửi thành công trong lượt này.</summary>
    public async Task<int> GuiAsync(long lichNhacViecId, CancellationToken ct = default)
    {
        var lich = await db.LichNhacViec.SingleAsync(x => x.Id == lichNhacViecId, ct);
        var cho = await db.EmailCho
            .Where(x => x.LichNhacViecId == lichNhacViecId && !x.DaGui && x.SoLanThu < SoLanGuiToiDa)
            .ToListAsync(ct);

        var thanhCong = 0;
        foreach (var thu in cho)
        {
            try
            {
                await email.GuiAsync(thu.DiaChi, thu.TieuDe, thu.NoiDung, ct);
                thu.DaGui = true;
                thu.GuiLuc = DateTime.UtcNow;
                thanhCong++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                thu.SoLanThu++;
                thu.LoiCuoi = Cat(ex.Message);
                lich.SoLanThu = Math.Max(lich.SoLanThu, thu.SoLanThu);
                lich.LoiCuoi = thu.LoiCuoi;
                logger.LogWarning(ex, "Lỗi gửi email nhắc việc {Id} tới {Email} (lần {Lan}).", lichNhacViecId, thu.DiaChi, thu.SoLanThu);
            }
        }

        // Lưu trạng thái thư trước, rồi mới đếm thư còn chờ (đếm trước khi lưu sẽ đọc trạng thái cũ).
        await db.SaveChangesAsync(ct);
        var conCho = await db.EmailCho.AnyAsync(x => x.LichNhacViecId == lichNhacViecId && !x.DaGui, ct);
        lich.DaGui = !conCho;
        if (!conCho) lich.GuiLuc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return thanhCong;
    }

    /// <summary>Job gửi lại (định kỳ 15 phút): mọi bản nhắc còn thư chờ và còn lượt thử.</summary>
    public async Task<int> GuiLaiAsync(CancellationToken ct = default)
    {
        var ids = await db.EmailCho.AsNoTracking()
            .Where(x => !x.DaGui && x.SoLanThu < SoLanGuiToiDa)
            .Select(x => x.LichNhacViecId).Distinct().ToListAsync(ct);
        var tong = 0;
        foreach (var id in ids)
        {
            db.ChangeTracker.Clear();
            tong += await GuiAsync(id, ct);
        }
        return tong;
    }

    private static string Cat(string value) => value.Length <= 500 ? value : value[..499] + "…";
}
