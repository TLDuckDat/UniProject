using Upm.Domain.Entities;

namespace Upm.Application.Files;

/// <summary>
/// Kiểm quyền truy cập một tệp <b>theo đối tượng sở hữu</b> (báo cáo, phiếu, quyển, minh chứng đơn, biên bản, quyết định).
/// Mọi endpoint tải tệp phải đi qua đây, không tin vào đường dẫn hay id do client gửi.
/// Không đủ quyền → <c>UPM_PERMISSION_DENIED</c> (403). Tệp không tồn tại hoặc không gắn với đối tượng nào → <c>UPM_TEP_NOT_FOUND</c>.
/// </summary>
public interface ITruyCapTepService
{
    Task<TepDinhKem> KiemTraTruyCapAsync(long tepId, CancellationToken ct = default);
}
