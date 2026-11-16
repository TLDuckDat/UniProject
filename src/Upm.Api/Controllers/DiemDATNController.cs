using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.2 · Điểm ĐATN theo đợt (PĐT): tạo bù điểm 0 cho SV vắng không lý do đã thiếu bản ghi.</summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/diem")]
[Tags("DiemDATN")]
public sealed class DiemDATNController(IDiemBuE07Service service) : ControllerBase
{
    /// <summary>Tạo bù DiemDATN (điểm bảo vệ 0, KHÔNG ĐẠT) cho SV vắng không lý do đã PHAI_LAM_LAI nhưng chưa có bản ghi điểm. Idempotent.</summary>
    [HttpPost("tao-bu-e07", Name = "diemTaoBuE07")]
    [CoQuyen(Quyen.DiemChot)]
    public Task<TaoBuDiemE07Ket> TaoBuE07(long dotId, CancellationToken ct) => service.TaoBuAsync(dotId, ct);
}
