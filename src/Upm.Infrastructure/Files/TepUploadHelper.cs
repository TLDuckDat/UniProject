using Upm.Application.TienDo;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Files;

/// <summary>
/// Lưu một tệp tải lên (PDF/DOCX) qua <see cref="IFileStorage"/> sau khi kiểm đuôi và magic bytes
/// (<see cref="KiemTraTepUpload"/>). Trả về id <c>TepDinhKem</c>. Cột NguoiTaoId do interceptor audit điền.
/// </summary>
internal static class TepUploadHelper
{
    private static readonly string[] DinhDangTepCho = [".pdf", ".docx"];

    public static async Task<long> LuuAsync(UpmDbContext db, IFileStorage files, long gioiHanByte, Stream file,
        string tenFile, string contentType, CancellationToken ct)
    {
        var ext = Path.GetExtension(tenFile).ToLowerInvariant();
        if (!DinhDangTepCho.Contains(ext)) throw new DomainException("UPM_TEP_DINH_DANG", "Chỉ nhận file PDF hoặc DOCX.");
        if (file.CanSeek && file.Length > gioiHanByte)
            throw new DomainException("UPM_TEP_QUA_DUNG_LUONG", "File vượt dung lượng cho phép.");

        await using var noi = await KiemTraTepUpload.DocVaKiemTraAsync(file, tenFile, gioiHanByte, ct);
        var kieu = KiemTraTepUpload.KieuNoiDung(tenFile); // không tin kiểu do client gửi (Phần 15.2)
        var luu = await files.LuuAsync(noi, tenFile, kieu, ct);
        var tep = new TepDinhKem
        {
            TenGoc = Path.GetFileName(tenFile),
            ContentType = kieu,
            KichThuocByte = luu.KichThuocByte,
            DuongDan = luu.DuongDan,
            HashSHA256 = luu.HashSHA256,
        };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(ct);
        return tep.Id;
    }
}
