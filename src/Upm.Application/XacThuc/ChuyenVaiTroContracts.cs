namespace Upm.Application.XacThuc;

/// <summary>Tài khoản Quản trị có thể đóng vai (không phải Quản trị, đang hoạt động).</summary>
public sealed record ChuyenVaiTroUngVienItem(
    long TaiKhoanId,
    string TenDangNhap,
    string? HoTen,
    IReadOnlyList<PhamViResponse> VaiTro);

public sealed record ChuyenVaiTroRequest(long TaiKhoanId);

/// <summary>
/// Chuyển vai trò (Quản trị kiểm thử chức năng): cấp access token NGẮN HẠN của tài khoản đích, có claim <c>chuyen_tu</c>,
/// KHÔNG cấp refresh token – cookie phiên của Quản trị giữ nguyên để quay về. Ghi AuditLog khi bắt đầu và kết thúc.
/// Chỉ khi cấu hình <c>QuanTri:ChoPhepChuyenVaiTro = true</c> (mặc định tắt ở production).
/// </summary>
public interface IChuyenVaiTroService
{
    bool DuocBat { get; }

    Task<IReadOnlyList<ChuyenVaiTroUngVienItem>> UngVienAsync(string? maVaiTro, string? q, CancellationToken ct = default);

    /// <param name="dangDongVai">Token hiện tại đã là token đóng vai (claim chuyen_tu) → từ chối đóng vai lồng.</param>
    Task<TokenResponse> BatDauAsync(long taiKhoanId, bool dangDongVai, CancellationToken ct = default);

    /// <summary>Ghi AuditLog kết thúc khi token hiện tại là token đóng vai (chuyenTu = Id Quản trị); không thì bỏ qua.</summary>
    Task KetThucAsync(long? chuyenTuTaiKhoanId, CancellationToken ct = default);
}
