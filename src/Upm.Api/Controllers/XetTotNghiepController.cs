using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Excel;
using Upm.Application.TotNghiep;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 13.2 · Danh sách SV đủ điều kiện đẩy xét tốt nghiệp (Phòng ĐT), kèm bản xuất .xlsx.</summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/xet-tot-nghiep")]
[Tags("XetTotNghiep")]
public sealed class XetTotNghiepController(IXetTotNghiepService service, IXuatExcelService excel) : ControllerBase
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet(Name = "xetTotNghiepDanhSach")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSach(long dotId, CancellationToken ct) => service.DanhSachAsync(dotId, ct);

    /// <summary>Danh sách đẩy xét (.xlsx). Chỉ xuất, không đổi trạng thái hồ sơ. Ngoài phạm vi: 422 UPM_DOT_NOT_FOUND.</summary>
    [HttpGet("xlsx", Name = "xetTotNghiepXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> DanhSachXlsx(long dotId, CancellationToken ct)
    {
        var (noi, tenFile) = await excel.DanhSachXetTotNghiepAsync(dotId, ct);
        return File(noi, KieuXlsx, tenFile);
    }
}
