using Microsoft.AspNetCore.Mvc;
using Upm.Application.HoiDongBaoVe;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.4 · Biên bản buổi bảo vệ: Thư ký lập, Chủ tịch xác nhận (E10). Chỉ thành viên Hội đồng của buổi.</summary>
[ApiController]
[Route("api/v1/lich-bao-ve/{id:long}/bien-ban")]
[Tags("BienBan")]
public sealed class BienBanController(IBienBanService service) : ControllerBase
{
    [HttpGet(Name = "bienBanLay")]
    public Task<BienBanItem?> Lay(long id, CancellationToken ct) => service.LayAsync(id, ct);

    /// <summary>Thư ký lập hoặc cập nhật biên bản.</summary>
    [HttpPut(Name = "bienBanLap")]
    public Task<BienBanItem> Lap(long id, LapBienBanRequest request, CancellationToken ct) => service.LapAsync(id, request, ct);

    /// <summary>Chủ tịch xác nhận biên bản.</summary>
    [HttpPost("xac-nhan", Name = "bienBanXacNhan")]
    public Task<BienBanItem> XacNhan(long id, CancellationToken ct) => service.XacNhanAsync(id, ct);

    /// <summary>Biên bản dạng PDF (thành viên Hội đồng của buổi; chưa lập biên bản thì 422).</summary>
    [HttpGet("pdf", Name = "bienBanPdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> Pdf(long id, CancellationToken ct)
    {
        var (noi, tenFile) = await service.XuatPdfAsync(id, ct);
        return File(noi, "application/pdf", tenFile);
    }
}
