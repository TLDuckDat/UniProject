using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.ThongKe;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 14.1 · Số liệu tổng hợp của đợt (truy vấn SQL, phạm vi theo quyền).</summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/thong-ke")]
[Tags("ThongKe")]
public sealed class ThongKeController(IThongKeService service) : ControllerBase
{
    [HttpGet(Name = "thongKeDot")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<ThongKeDotItem> ThongKe(long dotId, CancellationToken ct) => service.ThongKeDotAsync(dotId, ct);
}
