using Microsoft.AspNetCore.Mvc;
using Upm.Application.Files;
using Upm.Application.TienDo;

namespace Upm.Api.Controllers;

/// <summary>Tải tệp đính kèm dùng chung (báo cáo, phiếu, minh chứng đơn, biên bản, quyết định). Quyền kiểm theo đối tượng sở hữu.</summary>
[ApiController]
[Route("api/v1/tep")]
[Tags("TepDinhKem")]
public sealed class TepDinhKemController(ITruyCapTepService truyCap, IFileStorage files) : ControllerBase
{
    [HttpGet("{id:long}", Name = "tepTai")]
    public async Task<IActionResult> Tai(long id, CancellationToken ct)
    {
        var tep = await truyCap.KiemTraTruyCapAsync(id, ct);
        var noi = await files.DocAsync(tep.DuongDan, ct);
        return File(noi, tep.ContentType, tep.TenGoc, enableRangeProcessing: true);
    }
}
