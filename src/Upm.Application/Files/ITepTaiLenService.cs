namespace Upm.Application.Files;

/// <summary>Kết quả tải tệp lên: id để gắn vào đối tượng (vd QĐ thành lập FileScanId).</summary>
public sealed record TepTaiLenKetQua(long TepId, string TenGoc);

/// <summary>Tải một tệp (PDF/DOCX, kiểm magic bytes) lên kho; trả id TepDinhKem. Gắn vào đối tượng ở bước sau.</summary>
public interface ITepTaiLenService
{
    Task<TepTaiLenKetQua> TaiLenAsync(Stream noiDung, string tenFile, string contentType, CancellationToken ct = default);
}
