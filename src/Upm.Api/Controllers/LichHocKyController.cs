using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.LichHocKyDaoTao;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Lịch học kỳ theo cơ sở (D01): Phòng ĐT quản lý (quyền hẹp LichHocKy.QuanLy, phạm vi cơ sở, có AuditLog).</summary>
[ApiController]
[Route("api/v1/lich-hoc-ky")]
[Tags("LichHocKy")]
[CoQuyen(Quyen.LichHocKyQuanLy)]
public sealed class LichHocKyController(ILichHocKyService service) : ControllerBase
{
    [HttpGet(Name = "lichHocKyDanhSach")]
    public Task<IReadOnlyList<LichHocKyItem>> DanhSach([FromQuery] long? coSoId, CancellationToken ct) =>
        service.DanhSachAsync(coSoId, ct);

    [HttpPost(Name = "lichHocKyTao")]
    public Task<LichHocKyItem> Tao(LichHocKyRequest request, CancellationToken ct) => service.TaoAsync(request, ct);

    [HttpPut("{id:long}", Name = "lichHocKyCapNhat")]
    public Task<LichHocKyItem> CapNhat(long id, LichHocKyRequest request, CancellationToken ct) =>
        service.CapNhatAsync(id, request, ct);

    [HttpDelete("{id:long}", Name = "lichHocKyXoa")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Xoa(long id, CancellationToken ct)
    {
        await service.XoaAsync(id, ct);
        return NoContent();
    }
}
