using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Workflow;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>UC-4 · Kết quả xét bảo vệ từng SV (K1–K6, GPA, hạn hoãn) cho Phòng ĐT.</summary>
[ApiController]
[Route("api/v1")]
[Tags("XetBaoVe")]
public sealed class XetBaoVeHoSoController(IXetBaoVeHoSoQuery query) : ControllerBase
{
    [HttpGet("dot-datn/{id:long}/xet-bao-ve/ho-so", Name = "xetBaoVeHoSoDanhSach")]
    [CoQuyen(Quyen.XetDieuKienChay)]
    public Task<IReadOnlyList<XetBaoVeHoSoItem>> DanhSach(long id, CancellationToken ct) =>
        query.DanhSachAsync(id, ct);
}
