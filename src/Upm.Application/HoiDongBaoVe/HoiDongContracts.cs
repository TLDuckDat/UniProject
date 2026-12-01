using Upm.Domain.Enums;

namespace Upm.Application.HoiDongBaoVe;

/// <summary>Thành viên khi đề xuất Hội đồng: giảng viên + chức danh.</summary>
public sealed record ThanhVienHoiDongRequest(long GiangVienId, ChucDanhHoiDong ChucDanh);

/// <summary>Lãnh đạo Khoa đề xuất Hội đồng cho một đợt (UC-4 · Đề xuất Hội đồng). Trạng thái ban đầu: Nhap.</summary>
/// <summary>Sửa Hội đồng NHÁP (chưa có QĐ): mã, tên. Thành viên đổi bằng thay thành viên; hình thức bằng cấu hình trực tuyến.</summary>
public sealed record HoiDongSuaRequest(string MaHD, string TenHD);

public sealed record HoiDongTaoRequest(
    long KhoaId,
    string? MaHD,
    string TenHD,
    HinhThucBaoVe HinhThuc,
    string? LinkGhiHinh,
    IReadOnlyList<ThanhVienHoiDongRequest> ThanhViens);

/// <summary>Ý kiến đồng ý bảo vệ trực tuyến của từng thành viên (E08).</summary>
public sealed record TrucTuyenThanhVienRequest(long ThanhVienId, bool? DongY);

/// <summary>Cấu hình hình thức và link ghi hình (E08). Chỉ sửa khi Hội đồng còn Nhap.</summary>
public sealed record HoiDongTrucTuyenRequest(
    HinhThucBaoVe HinhThuc,
    string? LinkGhiHinh,
    IReadOnlyList<TrucTuyenThanhVienRequest> ThanhViens);

/// <summary>QĐ thành lập Hội đồng do Phòng ĐT ghi nhận (Hội đồng → DaDuyet). Để trống số QĐ sẽ tự động tăng (VD: QD001).</summary>
public sealed record GhiNhanQuyetDinhHoiDongRequest(
    string? SoQuyetDinh,
    DateOnly NgayKy,
    long? FileScanId,
    string? NguoiKy = null);

/// <summary>
/// Thay thành viên (E04). Chức danh được giữ nguyên. Khi Hội đồng đã có QĐ (DaDuyet/DaMoPhien) thì bắt buộc
/// QĐ thay thế (SoQuyetDinh, NgayKy).
/// </summary>
public sealed record ThayThanhVienRequest(
    long ThanhVienId,
    long GiangVienMoiId,
    string LyDo,
    string? SoQuyetDinh = null,
    DateOnly? NgayKy = null,
    long? FileScanId = null);

public sealed record ThanhVienHoiDongItem(
    long Id,
    long GiangVienId,
    string HoTen,
    ChucDanhHoiDong ChucDanh,
    bool CoMat,
    bool? DongYTrucTuyen,
    bool DangHieuLuc,
    long? ThayTheChoId,
    string? LyDoThayThe);

/// <summary>Kết quả một luật (E01, E08) tại thời điểm xem – để giao diện hiển thị cảnh báo, không phải lỗi lưu.</summary>
public sealed record KiemTraHoiDongItem(string MaLuat, bool Dat, string LyDo, string? MaNgoaiLe);

public sealed record HoiDongItem(
    long Id,
    long DotId,
    long KhoaId,
    string MaHD,
    string TenHD,
    HinhThucBaoVe HinhThuc,
    string? LinkGhiHinh,
    TrangThaiHoiDong TrangThai,
    long? QuyetDinhId,
    string? SoQuyetDinh,
    IReadOnlyList<ThanhVienHoiDongItem> ThanhViens,
    IReadOnlyList<KiemTraHoiDongItem> KiemTra,
    IReadOnlyList<string> CanhBao);

/// <summary>
/// Hội đồng mà người đang đăng nhập là thành viên CÒN HIỆU LỰC (trang «Hội đồng &amp; bảo vệ» của giảng viên): thông tin Hội đồng,
/// tên đợt và vai trò của chính mình (để giao diện chỉ hiện thao tác đúng chức danh; server vẫn kiểm lại từng thao tác).
/// </summary>
public sealed record HoiDongCuaToiItem(
    HoiDongItem HoiDong,
    string TenDot,
    long ThanhVienIdCuaToi,
    ChucDanhHoiDong ChucDanhCuaToi,
    bool CoMatCuaToi);

public interface IHoiDongService
{
    /// <summary>Hội đồng mình là thành viên còn hiệu lực (không cần quyền vai trò; tài khoản không gắn giảng viên → rỗng).</summary>
    Task<IReadOnlyList<HoiDongCuaToiItem>> CuaToiAsync(CancellationToken ct = default);
    Task<IReadOnlyList<HoiDongItem>> DanhSachAsync(long dotId, CancellationToken ct = default);
    Task<HoiDongItem> TaoAsync(long dotId, HoiDongTaoRequest request, CancellationToken ct = default);
    Task<HoiDongItem> SuaAsync(long hoiDongId, HoiDongSuaRequest request, CancellationToken ct = default);
    Task<HoiDongItem> CapNhatTrucTuyenAsync(long hoiDongId, HoiDongTrucTuyenRequest request, CancellationToken ct = default);
    Task<HoiDongItem> GhiNhanQuyetDinhAsync(long hoiDongId, GhiNhanQuyetDinhHoiDongRequest request, CancellationToken ct = default);
    Task<HoiDongItem> ThayThanhVienAsync(long hoiDongId, ThayThanhVienRequest request, CancellationToken ct = default);
}
