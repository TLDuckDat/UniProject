using Upm.Application.Files;
using Upm.Domain.Common;
using Upm.Domain.Rules;

namespace Upm.Infrastructure.Files;

/// <summary>
/// Đọc file upload có chặn kích thước rồi kiểm <b>nội dung</b> khớp đuôi (PDF/DOCX).
/// Mọi nơi nhận file người dùng (báo cáo, quyển, file đính kèm) đều dùng hàm này trước khi lưu.
/// </summary>
internal static class KiemTraTepUpload
{
    /// <summary>
    /// Kiểu nội dung lưu cùng tệp, suy từ phần mở rộng (đã được kiểm chữ ký trong DocVaKiemTraAsync). Không tin kiểu
    /// do trình duyệt gửi: kiểu rỗng từng làm tải về lỗi 500 (Phần 15.2).
    /// </summary>
    public static string KieuNoiDung(string tenFile) => Path.GetExtension(tenFile).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        _ => "application/octet-stream",
    };

    /// <summary>Trả về một MemoryStream đã kiểm (vị trí = 0). Người gọi dispose.</summary>
    public static async Task<MemoryStream> DocVaKiemTraAsync(Stream file, string tenFile, GioiHanTepTaiLen gioiHan, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(file);
        var ext = Path.GetExtension(tenFile).ToLowerInvariant();

        var mem = new MemoryStream();
        try
        {
            var dem = new byte[81920];
            int doc;
            while ((doc = await file.ReadAsync(dem.AsMemory(), ct)) > 0)
            {
                if (mem.Length + doc > gioiHan.DungLuongByte)
                    throw new DomainException(gioiHan.MaLoi, GioiHanTaiLen.ThongDiepVuotGioiHan(gioiHan, mem.Length + doc));
                await mem.WriteAsync(dem.AsMemory(0, doc), ct);
            }
            mem.Position = 0;

            var hopLe = ext switch
            {
                ".pdf" => DinhDangTepRules.LaPdf(mem.GetBuffer().AsSpan(0, (int)Math.Min(mem.Length, 16))),
                ".docx" => DinhDangTepRules.LaDocx(mem),
                _ => false,
            };
            if (!hopLe)
                throw new DomainException("UPM_TEP_NOI_DUNG_KHONG_KHOP_DUOI", $"Nội dung file không đúng định dạng {ext}.");

            mem.Position = 0;
            return mem;
        }
        catch
        {
            await mem.DisposeAsync();
            throw;
        }
    }
}
