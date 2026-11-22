using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Files;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.TienDo;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Form SV nộp minh chứng vắng (multipart/form-data): lý do + tệp PDF/DOCX.</summary>
public sealed class NopMinhChungForm
{
    public string LyDo { get; set; } = string.Empty;
    public IFormFile? File { get; set; }
}

/// <summary>UC-4 · Lịch bảo vệ (Giáo vụ): gợi ý, lưu lịch (E05), xem lịch đợt, PDF lịch theo Hội đồng.</summary>
[ApiController]
[Route("api/v1")]
[Tags("LichBaoVe")]
public sealed class LichBaoVeController(
    ILichBaoVeService service,
    ICaBaoVeService caBaoVe,
    IMoPhienService mo,
    ITruyCapTepService truyCap,
    IFileStorage files) : ControllerBase
{
    /// <summary>Lịch toàn đợt: PĐT, Lãnh đạo Khoa, Giáo vụ (phạm vi theo vai trò).</summary>
    [HttpGet("dot-datn/{dotId:long}/lich-bao-ve", Name = "lichBaoVeDanhSach")]
    [CoQuyen(Quyen.LichBaoVeXem)]
    public Task<IReadOnlyList<LichBaoVeItem>> DanhSach(long dotId, CancellationToken ct) =>
        service.DanhSachAsync(dotId, ct);

    /// <summary>SV DUOC_BAO_VE chờ xếp lịch (mã, họ tên): Giáo vụ xếp lịch mà không cần quyền xem danh sách hồ sơ của đợt.</summary>
    [HttpGet("dot-datn/{dotId:long}/lich-bao-ve/sinh-vien-cho-xep", Name = "lichBaoVeSinhVienChoXep")]
    [CoQuyen(Quyen.LichBaoVeXep, Quyen.LichBaoVeQuanLy, Quyen.DotQuanLy)]
    public Task<IReadOnlyList<SVChoXepLichItem>> SinhVienChoXep(long dotId, CancellationToken ct) =>
        service.SinhVienDuocBaoVeAsync(dotId, ct);

    /// <summary>"Lịch của tôi": đầy đủ lịch các Hội đồng mà người dùng là thành viên còn hiệu lực. Không cần quyền vai trò.</summary>
    [HttpGet("lich-bao-ve/cua-toi", Name = "lichBaoVeCuaToi")]
    public Task<IReadOnlyList<LichBaoVeItem>> CuaToi(CancellationToken ct) =>
        service.DanhSachCuaToiAsync(ct);

    /// <summary>Lịch bảo vệ của chính sinh viên đang đăng nhập (B8/B10). Chỉ trả lịch của mình.</summary>
    [HttpGet("lich-bao-ve/cua-sv", Name = "lichBaoVeCuaSv")]
    public Task<IReadOnlyList<LichBaoVeItem>> CuaSv(CancellationToken ct) =>
        service.DanhSachCuaSvAsync(ct);

    /// <summary>Gợi ý xếp lịch – chưa lưu. Giáo vụ xem, sửa rồi mới gọi lưu.</summary>
    [HttpPost("dot-datn/{dotId:long}/lich-bao-ve/goi-y", Name = "lichBaoVeGoiY")]
    [CoQuyen(Quyen.LichBaoVeXep)]
    public Task<LichGoiYKetQua> GoiY(long dotId, CauHinhGoiYRequest request, CancellationToken ct) =>
        service.GoiYAsync(dotId, request, ct);

    [HttpPost("dot-datn/{dotId:long}/lich-bao-ve", Name = "lichBaoVeLuu")]
    [CoQuyen(Quyen.LichBaoVeXep)]
    public Task<IReadOnlyList<LichBaoVeItem>> Luu(long dotId, LuuLichBaoVeRequest request, CancellationToken ct) =>
        service.LuuAsync(dotId, request, ct);

    /// <summary>Dời buổi đã lưu sang ngày, ca, phòng khác (Giáo vụ). Server kiểm lại E05 và E01.</summary>
    [HttpPost("lich-bao-ve/{id:long}/doi-lich", Name = "lichBaoVeDoiLich")]
    [CoQuyen(Quyen.LichBaoVeXep)]
    public Task<LichBaoVeItem> DoiLich(long id, DoiLichRequest request, CancellationToken ct) =>
        service.DoiLichAsync(id, request, ct);

    /// <summary>Giờ các ca của đợt (Phần 11.6b · A3). Xem: LichBaoVe.Xem.</summary>
    [HttpGet("dot-datn/{dotId:long}/ca-bao-ve", Name = "caBaoVeDanhSach")]
    [CoQuyen(Quyen.LichBaoVeXem)]
    public Task<IReadOnlyList<CaBaoVeItem>> CaDanhSach(long dotId, CancellationToken ct) =>
        caBaoVe.DanhSachAsync(dotId, ct);

    /// <summary>Thay giờ các ca của đợt (Giáo vụ). Không bỏ ca đang có lịch.</summary>
    [HttpPut("dot-datn/{dotId:long}/ca-bao-ve", Name = "caBaoVeLuu")]
    [CoQuyen(Quyen.LichBaoVeXep)]
    public Task<IReadOnlyList<CaBaoVeItem>> CaLuu(long dotId, LuuCaBaoVeRequest request, CancellationToken ct) =>
        caBaoVe.LuuAsync(dotId, request, ct);

    [HttpGet("hoi-dong/{id:long}/lich-bao-ve/pdf", Name = "lichBaoVePdfHoiDong")]
    [CoQuyen(Quyen.LichBaoVeXep, Quyen.DotQuanLy, Quyen.HoiDongDeXuat)]
    public async Task<IActionResult> PdfHoiDong(long id, CancellationToken ct)
    {
        var bytes = await service.XuatPdfHoiDongAsync(id, ct);
        return File(bytes, "application/pdf", $"lich-bao-ve-hd-{id}.pdf");
    }

    /// <summary>E06/E07: ghi vắng của SV trong buổi bảo vệ (sau khi Hội đồng mở phiên).</summary>
    [HttpPost("lich-bao-ve/{id:long}/vang", Name = "lichBaoVeGhiVang")]
    [CoQuyen(Quyen.HoiDongMoPhien)]
    public Task<MoPhienSvItem> GhiVang(long id, GhiVangRequest request, CancellationToken ct) =>
        mo.GhiVangAsync(id, request, ct);

    /// <summary>E06: SV chính chủ nộp minh chứng vắng có lý do (lịch của mình). Chờ PĐT duyệt.</summary>
    [HttpPost("lich-bao-ve/{id:long}/minh-chung", Name = "lichBaoVeNopMinhChung")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<MoPhienSvItem>> NopMinhChung(long id, [FromForm] NopMinhChungForm form, CancellationToken ct)
    {
        if (form.File is null || form.File.Length == 0)
            return Problem(title: "Thiếu tệp minh chứng.", statusCode: StatusCodes.Status400BadRequest);
        await using var stream = form.File.OpenReadStream();
        var item = await mo.NopMinhChungAsync(id, stream, form.File.FileName,
            form.File.ContentType ?? "application/octet-stream", new NopMinhChungRequest(form.LyDo), ct);
        return Ok(item);
    }

    /// <summary>E06: PĐT duyệt minh chứng SV đã nộp (đồng ý → T16; từ chối → giữ E07).</summary>
    [HttpPost("lich-bao-ve/{id:long}/duyet-minh-chung", Name = "lichBaoVeDuyetMinhChung")]
    [CoQuyen(Quyen.HoiDongMoPhien)]
    public Task<MoPhienSvItem> DuyetMinhChung(long id, DuyetMinhChungRequest request, CancellationToken ct) =>
        mo.DuyetMinhChungAsync(id, request, ct);

    /// <summary>E06: tải minh chứng vắng có lý do. Quyền theo lịch (SV chính chủ, PĐT/BM trong cơ sở, thành viên HĐ của phiên).</summary>
    [HttpGet("lich-bao-ve/{id:long}/minh-chung", Name = "lichBaoVeMinhChungVang")]
    public async Task<IActionResult> MinhChungVang(long id, CancellationToken ct)
    {
        var tep = await truyCap.KiemTraTruyCapMinhChungVangAsync(id, ct);
        var noi = await files.DocAsync(tep.DuongDan, ct);
        return File(noi, string.IsNullOrWhiteSpace(tep.ContentType) ? "application/octet-stream" : tep.ContentType, tep.TenGoc, enableRangeProcessing: true);
    }
}
