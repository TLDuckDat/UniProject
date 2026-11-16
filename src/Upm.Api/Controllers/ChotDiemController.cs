using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.5 · Chốt điểm Hội đồng (PĐT).</summary>
[ApiController]
[Route("api/v1/hoi-dong/{id:long}/chot-diem")]
[Tags("ChotDiem")]
public sealed class ChotDiemController(IChotDiemService service) : ControllerBase
{
    /// <summary>Chốt điểm: kiểm đủ phiếu, quorum, trực tuyến và E10; lưu DiemDATN và chuyển trạng thái SV.</summary>
    [HttpPost(Name = "hoiDongChotDiem")]
    [CoQuyen(Quyen.DiemChot)]
    public Task<ChotDiemKetQua> Chot(long id, CancellationToken ct) => service.ChotAsync(id, ct);
}
