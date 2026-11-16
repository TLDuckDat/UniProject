using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.TotNghiep;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 13.2 · Danh sách SV đủ điều kiện đẩy xét tốt nghiệp (Phòng ĐT).</summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/xet-tot-nghiep")]
[Tags("XetTotNghiep")]
public sealed class XetTotNghiepController(IXetTotNghiepService service) : ControllerBase
{
    [HttpGet(Name = "xetTotNghiepDanhSach")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSach(long dotId, CancellationToken ct) => service.DanhSachAsync(dotId, ct);
}
