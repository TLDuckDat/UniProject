using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.6 · Sửa điểm sau chốt (PĐT, F06).</summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/diem/{svTrongDotId:long}/sua-sau-chot")]
[Tags("SuaDiem")]
public sealed class SuaDiemController(ISuaDiemSauChotService service) : ControllerBase
{
    /// <summary>Sửa thành phần điểm sau chốt: bắt buộc số QĐ và lý do; không được làm đổi đạt/không đạt.</summary>
    [HttpPost(Name = "diemSuaSauChot")]
    [CoQuyen(Quyen.DiemSuaSauChot)]
    public Task<DiemDATNItem> Sua(long dotId, long svTrongDotId, SuaDiemSauChotRequest request, CancellationToken ct) =>
        service.SuaAsync(dotId, svTrongDotId, request, ct);
}
