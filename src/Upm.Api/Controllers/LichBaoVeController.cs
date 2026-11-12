using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Files;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.TienDo;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>UC-4 · Lịch bảo vệ (Giáo vụ): gợi ý, lưu lịch (E05), xem lịch đợt, PDF lịch theo Hội đồng.</summary>
[ApiController]
[Route("api/v1")]
[Tags("LichBaoVe")]
public sealed class LichBaoVeController(
    ILichBaoVeService service,
    IMoPhienService mo,
    ITruyCapTepService truyCap,
    IFileStorage files) : ControllerBase
{
    /// <summary>Lịch toàn đợt: PĐT, Lãnh đạo Khoa, Giáo vụ (phạm vi theo vai trò).</summary>
    [HttpGet("dot-datn/{dotId:long}/lich-bao-ve", Name = "lichBaoVeDanhSach")]
    [CoQuyen(Quyen.LichBaoVeXem)]
    public Task<IReadOnlyList<LichBaoVeItem>> DanhSach(long dotId, CancellationToken ct) =>
        service.DanhSachAsync(dotId, ct);

    /// <summary>"Lịch của tôi": đầy đủ lịch các Hội đồng mà người dùng là thành viên còn hiệu lực. Không cần quyền vai trò.</summary>
    [HttpGet("lich-bao-ve/cua-toi", Name = "lichBaoVeCuaToi")]
    public Task<IReadOnlyList<LichBaoVeItem>> CuaToi(CancellationToken ct) =>
        service.DanhSachCuaToiAsync(ct);

    /// <summary>Gợi ý xếp lịch – chưa lưu. Giáo vụ xem, sửa rồi mới gọi lưu.</summary>
    [HttpPost("dot-datn/{dotId:long}/lich-bao-ve/goi-y", Name = "lichBaoVeGoiY")]
    [CoQuyen(Quyen.LichBaoVeXep)]
    public Task<LichGoiYKetQua> GoiY(long dotId, CauHinhGoiYRequest request, CancellationToken ct) =>
        service.GoiYAsync(dotId, request, ct);

    [HttpPost("dot-datn/{dotId:long}/lich-bao-ve", Name = "lichBaoVeLuu")]
    [CoQuyen(Quyen.LichBaoVeXep)]
    public Task<IReadOnlyList<LichBaoVeItem>> Luu(long dotId, LuuLichBaoVeRequest request, CancellationToken ct) =>
        service.LuuAsync(dotId, request, ct);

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

    /// <summary>E06: tải minh chứng vắng có lý do. Quyền theo lịch (SV chính chủ, PĐT/BM trong cơ sở, thành viên HĐ của phiên).</summary>
    [HttpGet("lich-bao-ve/{id:long}/minh-chung", Name = "lichBaoVeMinhChungVang")]
    public async Task<IActionResult> MinhChungVang(long id, CancellationToken ct)
    {
        var tep = await truyCap.KiemTraTruyCapMinhChungVangAsync(id, ct);
        var noi = await files.DocAsync(tep.DuongDan, ct);
        return File(noi, tep.ContentType, tep.TenGoc, enableRangeProcessing: true);
    }
}
