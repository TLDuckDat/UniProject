using Upm.Application.Common;
using Upm.Domain.Enums;

namespace Upm.Application.QuyetDinhQuanLy;

/// <summary>PĐT tạo quyết định (đã gắn số → khóa dữ liệu liên quan, CLAUDE.md §5.6).</summary>
public sealed record QuyetDinhTaoRequest(
    long CoSoId,
    string SoQuyetDinh,
    DateOnly NgayKy,
    LoaiQuyetDinh LoaiQD,
    string? NguoiKy,
    long? FileScanId,
    string? GhiChu);

/// <summary>Gắn bản scan (tệp đã tải lên qua API tệp đính kèm) cho quyết định.</summary>
public sealed record QuyetDinhGanFileRequest(long FileId);

public sealed record QuyetDinhItem(
    long Id,
    long CoSoId,
    string SoQuyetDinh,
    DateOnly NgayKy,
    LoaiQuyetDinh LoaiQD,
    string? NguoiKy,
    long? FileScanId,
    bool DaKhoaDuLieu,
    string? GhiChu,
    int SoDoiTuong);

public sealed record QuyetDinhDoiTuongItem(
    long Id,
    long? SVTrongDotId,
    string? MaSV,
    long? HoiDongId,
    long? PhanCongId,
    long? DiemDATNId);

public sealed record QuyetDinhChiTietItem(QuyetDinhItem QuyetDinh, IReadOnlyList<QuyetDinhDoiTuongItem> DoiTuong);

/// <summary>
/// Quản lý tập trung quyết định (Phần 13.5): danh sách và chi tiết theo phạm vi cơ sở, tạo quyết định đã gắn số,
/// gắn bản scan một lần. Quyết định đã có bản scan không đổi nữa (sửa sau chốt cần quy trình riêng – nợ 13.5).
/// </summary>
public interface IQuyetDinhQuanLyService
{
    Task<PagedResult<QuyetDinhItem>> DanhSachAsync(LoaiQuyetDinh? loai, int page, int pageSize, CancellationToken ct = default);

    Task<QuyetDinhChiTietItem> ChiTietAsync(long id, CancellationToken ct = default);

    Task<QuyetDinhItem> TaoAsync(QuyetDinhTaoRequest request, CancellationToken ct = default);

    Task<QuyetDinhItem> GanFileScanAsync(long id, long fileId, CancellationToken ct = default);
}
