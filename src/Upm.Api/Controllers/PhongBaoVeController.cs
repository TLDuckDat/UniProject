using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.DanhMucPhong;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Danh mục phòng bảo vệ theo cơ sở (Phần 6 – bổ sung P5). Giáo vụ (LichBaoVeQuanLy) quản lý phòng của cơ sở trong phạm vi.</summary>
[ApiController]
[Route("api/v1/phong-bao-ve")]
[Tags("PhongBaoVe")]
[CoQuyen(Quyen.DanhMucQuanLy, Quyen.LichBaoVeQuanLy)]
public sealed class PhongBaoVeController(IPhongBaoVeService service) : ControllerBase
{
    [HttpGet(Name = "phongBaoVeDanhSach")]
    public Task<IReadOnlyList<PhongBaoVeItem>> DanhSach([FromQuery] long? coSoId, CancellationToken ct) =>
        service.DanhSachAsync(coSoId, ct);

    [HttpPost(Name = "phongBaoVeTao")]
    public Task<PhongBaoVeItem> Tao(PhongBaoVeRequest request, CancellationToken ct) => service.TaoAsync(request, ct);

    [HttpPut("{id:long}", Name = "phongBaoVeCapNhat")]
    public Task<PhongBaoVeItem> CapNhat(long id, PhongBaoVeRequest request, CancellationToken ct) =>
        service.CapNhatAsync(id, request, ct);
}
