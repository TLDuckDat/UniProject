using Upm.Application.Common;
using Upm.Domain.Enums;

namespace Upm.Application.QuyetDinhQuanLy;

/// <summary>PĐT tạo quyết định NHÁP (chưa khóa dữ liệu; gắn số và bản scan rồi mới ban hành, P2.1c). Để trống số QĐ sẽ tự tăng (VD: QD001).</summary>
public sealed record QuyetDinhTaoRequest(
    long CoSoId,
    string? SoQuyetDinh,
    DateOnly NgayKy,
    LoaiQuyetDinh LoaiQD,
    string? NguoiKy,
    long? FileScanId,
    string? GhiChu);

/// <summary>Sửa nháp: số, ngày, loại, người ký, ghi chú. Chỉ khi còn là nháp.</summary>
public sealed record QuyetDinhCapNhatRequest(
    string SoQuyetDinh,
    DateOnly NgayKy,
    LoaiQuyetDinh LoaiQD,
    string? NguoiKy,
    string? GhiChu);

/// <summary>Gắn bản scan (tệp đã tải lên qua API tệp đính kèm). Khi còn là nháp thì được thay thế.</summary>
public sealed record QuyetDinhGanFileRequest(long FileId);

/// <summary>Quyết định điều chỉnh cho một quyết định đã ban hành: nháp mới, liên kết tới quyết định gốc. Để trống số QĐ sẽ tự tăng.</summary>
public sealed record QuyetDinhDieuChinhRequest(string? SoQuyetDinh, DateOnly NgayKy, string? NguoiKy, string? GhiChu);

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
    int SoDoiTuong,
    TrangThaiQuyetDinh TrangThai = TrangThaiQuyetDinh.Nhap,
    long? QuyetDinhGocId = null);

public sealed record QuyetDinhDoiTuongItem(
    long Id,
    long? SVTrongDotId,
    string? MaSV,
    long? HoiDongId,
    long? PhanCongId,
    long? DiemDATNId);

/// <summary>Chi tiết: đối tượng gắn vào quyết định và các quyết định điều chỉnh trỏ tới nó (P2.4).</summary>
public sealed record QuyetDinhChiTietItem(
    QuyetDinhItem QuyetDinh,
    IReadOnlyList<QuyetDinhDoiTuongItem> DoiTuong,
    IReadOnlyList<QuyetDinhItem> DieuChinh);

/// <summary>Gắn đúng một đối tượng vào nháp: SV trong đợt, hội đồng, phân công GV, hoặc bản ghi điểm (P2.4).</summary>
public sealed record QuyetDinhGanDoiTuongRequest(long? SVTrongDotId, long? HoiDongId, long? PhanCongId, long? DiemDATNId);

/// <summary>
/// Quản lý tập trung quyết định (Phần 13.5, P2.1c). Vòng đời: Nháp (sửa tự do; gắn đối tượng ở 13.5 sau) → Ban hành
/// (bắt buộc số và bản scan; khi đó DaKhoaDuLieu = true và khóa dữ liệu liên quan). Sau ban hành chỉ đổi qua quyết định điều chỉnh.
/// Phạm vi theo cơ sở (IScopeFilter); ngoài phạm vi coi như không tìm thấy (422 UPM_QD_NOT_FOUND).
/// </summary>
public interface IQuyetDinhQuanLyService
{
    Task<PagedResult<QuyetDinhItem>> DanhSachAsync(LoaiQuyetDinh? loai, TrangThaiQuyetDinh? trangThai, int page, int pageSize, CancellationToken ct = default);

    Task<QuyetDinhChiTietItem> ChiTietAsync(long id, CancellationToken ct = default);

    Task<QuyetDinhItem> TaoAsync(QuyetDinhTaoRequest request, CancellationToken ct = default);

    Task<QuyetDinhItem> CapNhatAsync(long id, QuyetDinhCapNhatRequest request, CancellationToken ct = default);

    Task<QuyetDinhItem> GanFileScanAsync(long id, long fileId, CancellationToken ct = default);

    Task<QuyetDinhItem> BanHanhAsync(long id, CancellationToken ct = default);

    Task<QuyetDinhItem> DieuChinhAsync(long idGoc, QuyetDinhDieuChinhRequest request, CancellationToken ct = default);

    /// <summary>P2.4: gắn một đối tượng vào nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    Task<QuyetDinhChiTietItem> GanDoiTuongAsync(long id, QuyetDinhGanDoiTuongRequest request, CancellationToken ct = default);

    /// <summary>P2.4: bỏ một đối tượng khỏi nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    Task<QuyetDinhChiTietItem> BoDoiTuongAsync(long id, long doiTuongId, CancellationToken ct = default);
}
