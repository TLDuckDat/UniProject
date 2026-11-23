using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.XacThuc;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.Identity;

namespace Upm.Api.Controllers;

/// <summary>
/// Quản trị chuyển vai trò để kiểm thử chức năng: nhận access token ngắn hạn của tài khoản đích (claim chuyen_tu), không
/// đổi cookie refresh – «Quay về Quản trị» chỉ cần làm mới phiên. Tắt mặc định ở production (QuanTri:ChoPhepChuyenVaiTro).
/// </summary>
[ApiController]
[Route("api/v1/auth/chuyen-vai-tro")]
[Tags("ChuyenVaiTro")]
public sealed class ChuyenVaiTroController(IChuyenVaiTroService service) : ControllerBase
{
    /// <summary>Chức năng có đang bật không (giao diện ẩn mục khi tắt).</summary>
    [HttpGet("trang-thai", Name = "chuyenVaiTroTrangThai")]
    [CoQuyen(Quyen.HeThongChuyenVaiTro)]
    public ActionResult<bool> TrangThai() => service.DuocBat;

    [HttpGet("ung-vien", Name = "chuyenVaiTroUngVien")]
    [CoQuyen(Quyen.HeThongChuyenVaiTro)]
    public Task<IReadOnlyList<ChuyenVaiTroUngVienItem>> UngVien([FromQuery] string? vaiTro, [FromQuery] string? q, CancellationToken ct) =>
        service.UngVienAsync(vaiTro, q, ct);

    [HttpPost(Name = "chuyenVaiTroBatDau")]
    [CoQuyen(Quyen.HeThongChuyenVaiTro)]
    public Task<TokenResponse> BatDau(ChuyenVaiTroRequest request, CancellationToken ct) =>
        service.BatDauAsync(request.TaiKhoanId, DangDongVai() is not null, ct);

    /// <summary>Kết thúc đóng vai (ghi AuditLog). Gọi bằng token đóng vai; với token thường thì không làm gì.</summary>
    [HttpPost("ket-thuc", Name = "chuyenVaiTroKetThuc")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> KetThuc(CancellationToken ct)
    {
        await service.KetThucAsync(DangDongVai(), ct);
        return NoContent();
    }

    private long? DangDongVai() =>
        long.TryParse(User.FindFirst(UpmClaims.ChuyenTu)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
}
