using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Upm.Api.Authorization;
using Upm.Application.Files;
using Upm.Application.TienDo;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.Controllers;

/// <summary>Form tải tệp lên (multipart/form-data).</summary>
public sealed class TaiLenTepForm
{
    public IFormFile? File { get; set; }
}

/// <summary>Tải tệp đính kèm dùng chung (báo cáo, phiếu, minh chứng đơn, biên bản, quyết định). Quyền kiểm theo đối tượng sở hữu.</summary>
[ApiController]
[Route("api/v1/tep")]
[Tags("TepDinhKem")]
public sealed class TepDinhKemController(ITruyCapTepService truyCap, IFileStorage files, ITepTaiLenService taiLen, IOptions<TepOptions> tepOptions) : ControllerBase
{
    /// <summary>Giới hạn tải tệp hiện hành (MB) để FE kiểm kích thước TRƯỚC khi gửi. Mọi người đăng nhập đều đọc được (Phần 15.4).</summary>
    [HttpGet("gioi-han", Name = "tepGioiHan")]
    public ActionResult<GioiHanTaiLenItem> GioiHan()
    {
        var o = tepOptions.Value;
        return new GioiHanTaiLenItem(o.GioiHanToiDaMB, o.GioiHanQuyenMB, o.GioiHanTaiLieuKhacMB);
    }

    [HttpGet("{id:long}", Name = "tepTai")]
    public async Task<IActionResult> Tai(long id, CancellationToken ct)
    {
        var tep = await truyCap.KiemTraTruyCapAsync(id, ct);
        var noi = await files.DocAsync(tep.DuongDan, ct);
        return File(noi, string.IsNullOrWhiteSpace(tep.ContentType) ? "application/octet-stream" : tep.ContentType, tep.TenGoc, enableRangeProcessing: true);
    }

    /// <summary>
    /// Phòng ĐT tải tệp (vd scan QĐ thành lập) rồi gắn id vào đối tượng ở bước sau. Kiểm đuôi + magic bytes.
    /// </summary>
    [HttpPost(Name = "tepTaiLen")]
    [CoQuyen(Quyen.QuyetDinhGhiNhan)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<TepTaiLenKetQua>> TaiLen([FromForm] TaiLenTepForm form, CancellationToken ct)
    {
        if (form.File is null || form.File.Length == 0)
            return Problem(title: "Thiếu tệp.", statusCode: StatusCodes.Status400BadRequest);
        await using var stream = form.File.OpenReadStream();
        return Ok(await taiLen.TaiLenAsync(stream, form.File.FileName, form.File.ContentType ?? "application/octet-stream", ct));
    }
}
