using Microsoft.AspNetCore.Mvc;
using Upm.Application.HoiDongBaoVe;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.6 · Phúc khảo điểm (F05): SV tạo đơn; không tự sửa điểm.</summary>
[ApiController]
[Route("api/v1/diem/{svTrongDotId:long}/phuc-khao")]
[Tags("PhucKhao")]
public sealed class PhucKhaoController(IPhucKhaoService service) : ControllerBase
{
    public sealed record TaoPhucKhaoRequest(string NoiDung);

    /// <summary>Sinh viên chính chủ gửi đơn phúc khảo sau khi có điểm đã chốt.</summary>
    [HttpPost(Name = "phucKhaoTao")]
    public async Task<ActionResult<long>> Tao(long svTrongDotId, TaoPhucKhaoRequest request, CancellationToken ct) =>
        Ok(await service.TaoAsync(svTrongDotId, request.NoiDung, ct));
}
