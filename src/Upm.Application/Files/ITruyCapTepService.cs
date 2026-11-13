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

    /// <summary>
    /// Quyền trên một lịch bảo vệ: SV chính chủ của lịch, PĐT/Trưởng BM trong cơ sở của SV, hoặc thành viên HĐ
    /// còn hiệu lực của Hội đồng của lịch (Chủ tịch, Thư ký, Ủy viên).
    /// </summary>
    Task KiemTraQuyenLichBaoVeAsync(long lichBaoVeId, CancellationToken ct = default);

    /// <summary>Minh chứng vắng có lý do (E06) của lịch, kiểm theo <see cref="KiemTraQuyenLichBaoVeAsync"/>.</summary>
    Task<TepDinhKem> KiemTraTruyCapMinhChungVangAsync(long lichBaoVeId, CancellationToken ct = default);

    /// <summary>
    /// Gắn tệp vào một đối tượng (QĐ, minh chứng, QĐ giao…): tệp phải do CHÍNH người đang gắn tải lên, hoặc người đang gắn
    /// là PĐT của cơ sở <paramref name="coSoId"/>. null = không gắn tệp nào. Không đủ quyền → UPM_TEP_KHONG_DUNG_NGUOI_TAO.
    /// </summary>
    Task KiemTraGanTepAsync(long? tepId, long coSoId, CancellationToken ct = default);
}
