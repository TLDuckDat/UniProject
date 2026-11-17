using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.DonTuTongQuat;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>
/// Phần 13.4 · Khung đơn tổng quát: SV tạo đơn theo cấu hình loại; người duyệt xem hộp đơn chờ xử lý và xử lý đơn
/// (trong phạm vi vai trò). Đồng ý đơn tạm dừng (C03) chuyển T05 qua máy trạng thái.
/// </summary>
[ApiController]
[Route("api/v1/don-tu")]
[Tags("DonTuTongQuat")]
public sealed class DonTuTongQuatController(IDonTuTongQuatService service) : ControllerBase
{
    /// <summary>SV chính chủ tạo đơn thuộc khung (loại phải có cấu hình luồng duyệt).</summary>
    [HttpPost("~/api/v1/svtrongdot/{id:long}/don-tu", Name = "donTuTongQuatTao")]
    [CoQuyen(Quyen.HoSoCuaToi)]
    [ProducesResponseType<DonTuTongQuatItem>(StatusCodes.Status200OK)]
    public Task<DonTuTongQuatItem> Tao(long id, [FromBody] DonTuTaoRequest request, CancellationToken ct) =>
        service.TaoAsync(id, request, ct);

    /// <summary>Hộp đơn chờ xử lý của người dùng theo vai trò và phạm vi.</summary>
    [HttpGet("cho-xu-ly", Name = "donTuTongQuatChoXuLy")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<IReadOnlyList<DonTuTongQuatItem>> ChoXuLy(CancellationToken ct) => service.ChoXuLyAsync(ct);

    /// <summary>Đồng ý hoặc từ chối đơn (từ chối bắt buộc lý do). Ngoài phạm vi: 422 UPM_DON_NOT_FOUND.</summary>
    [HttpPost("{id:long}/xu-ly", Name = "donTuTongQuatXuLy")]
    [CoQuyen(Quyen.DotQuanLy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> XuLy(long id, [FromBody] DonTuXuLyRequest request, CancellationToken ct)
    {
        await service.XuLyAsync(id, request, ct);
        return NoContent();
    }
}
