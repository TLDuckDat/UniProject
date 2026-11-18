using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Excel;
using Upm.Application.TotNghiep;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>
/// Phần 13.2 · Danh sách SV đủ điều kiện đẩy xét tốt nghiệp (Phòng ĐT), xuất .xlsx. P2.1a: đẩy xét ghi lại thành lượt
/// (thời điểm, người đẩy, danh sách SV); đẩy xét không đổi trạng thái hồ sơ.
/// </summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/xet-tot-nghiep")]
[Tags("XetTotNghiep")]
public sealed class XetTotNghiepController(IXetTotNghiepService service, IXuatExcelService excel) : ControllerBase
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet(Name = "xetTotNghiepDanhSach")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSach(long dotId, CancellationToken ct) => service.DanhSachAsync(dotId, ct);

    /// <summary>Danh sách đủ điều kiện (.xlsx) không ghi lượt. Chỉ xuất, không đổi trạng thái hồ sơ. Ngoài phạm vi: 422 UPM_DOT_NOT_FOUND.</summary>
    [HttpGet("xlsx", Name = "xetTotNghiepXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> DanhSachXlsx(long dotId, CancellationToken ct)
    {
        var (noi, tenFile) = await excel.DanhSachXetTotNghiepAsync(dotId, ct);
        return File(noi, KieuXlsx, tenFile);
    }

    /// <summary>
    /// Đẩy xét các SV đã chọn: ghi một lượt (thời điểm, người đẩy, SV). SV chưa đủ điều kiện: 422 UPM_DAY_XET_KHONG_DU_DK.
    /// SV đã đẩy trước đó: 422 UPM_DAY_XET_DA_DAY trừ khi <c>xacNhanDayLai</c> = true.
    /// </summary>
    [HttpPost("day-xet", Name = "xetTotNghiepDayXet")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<LuotDayXetItem> DayXet(long dotId, [FromBody] DayXetRequest request, CancellationToken ct) =>
        service.DayXetAsync(dotId, request, ct);

    /// <summary>Các lượt đẩy xét của đợt, mới nhất trước.</summary>
    [HttpGet("luot", Name = "xetTotNghiepDanhSachLuot")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<IReadOnlyList<LuotDayXetItem>> DanhSachLuot(long dotId, CancellationToken ct) => service.DanhSachLuotAsync(dotId, ct);

    /// <summary>Danh sách (.xlsx) của một lượt đẩy xét. Lượt ngoài phạm vi: 422 UPM_DAY_XET_LUOT_NOT_FOUND.</summary>
    [HttpGet("luot/{luotId:long}/xlsx", Name = "xetTotNghiepLuotXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> LuotXlsx(long dotId, long luotId, CancellationToken ct)
    {
        var (noi, tenFile) = await excel.DanhSachLuotXetTotNghiepAsync(dotId, luotId, ct);
        return File(noi, KieuXlsx, tenFile);
    }
}
