using Microsoft.AspNetCore.Mvc;
using Upm.Application.TotNghiep;

namespace Upm.Api.Controllers;

/// <summary>Phần 13.3 · Đăng ký làm lại ĐATN ở đợt sau (sinh viên chính chủ).</summary>
[ApiController]
[Route("api/v1/svtrongdot/{id:long}/dang-ky-lam-lai")]
[Tags("LamLai")]
public sealed class LamLaiController(ILamLaiService service) : ControllerBase
{
    [HttpPost(Name = "svLamLai")]
    public Task<long> DangKy(long id, DangKyLamLaiRequest request, CancellationToken ct) => service.DangKyAsync(id, request, ct);
}
