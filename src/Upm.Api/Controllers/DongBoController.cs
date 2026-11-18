using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Upm.Api.Authorization;
using Upm.Application.DongBo;
using Upm.Application.Files;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.Controllers;

[ApiController]
[Route("api/v1/dong-bo")]
[CoQuyen(Quyen.DanhMucQuanLy)]
[Tags("DongBo")]
public sealed class DongBoController(IQldtGateway gateway, IOptions<TepOptions> tepOptions) : ControllerBase
{
    [HttpGet("{loai}/mau")]
    public IActionResult Mau(LoaiImport loai) => File(gateway.TaoFileMau(loai), "text/csv; charset=utf-8", $"mau-{loai}.csv");

    [HttpPost("{loai}/xem-truoc")]
    [Consumes("multipart/form-data")]
    public async Task<ImportPreview> XemTruoc(LoaiImport loai, IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0) throw new BadHttpRequestException("File import đang trống.");
        // File import là tệp khác (giới hạn 20 MB, Phần 15.4).
        GioiHanTaiLen.KiemKichThuoc(file.Length, tepOptions.Value.GioiHan(LoaiTepTaiLen.TaiLieuKhac));
        await using var stream = file.OpenReadStream();
        return await gateway.XemTruocAsync(loai, file.FileName, stream, ct);
    }

    [HttpPost("xac-nhan")]
    public Task<ImportCommitResult> XacNhan([FromBody] ImportConfirmRequest request, CancellationToken ct) => gateway.XacNhanAsync(request.PreviewId, ct);
}

public sealed record ImportConfirmRequest(Guid PreviewId);
