using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Excel;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.8 · Xuất Excel bảng điểm đợt cho PĐT (phạm vi theo quyền).</summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}")]
[Tags("Excel")]
public sealed class XuatExcelController(IXuatExcelService service) : ControllerBase
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Bảng điểm đợt (.xlsx): một dòng cho mỗi hồ sơ SV trong đợt. Ngoài phạm vi: 422 UPM_DOT_NOT_FOUND.</summary>
    [HttpGet("bang-diem/xlsx", Name = "bangDiemDotXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> BangDiemDot(long dotId, CancellationToken ct)
    {
        var (noi, tenFile) = await service.BangDiemDotAsync(dotId, ct);
        return File(noi, KieuXlsx, tenFile);
    }
}
