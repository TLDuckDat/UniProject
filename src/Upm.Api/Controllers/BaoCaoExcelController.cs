using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Excel;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>
/// Phần 14.3 · Báo cáo Excel theo đợt cho PĐT, lọc theo phạm vi quyền (IScopeFilter). Ngoài phạm vi: 422 UPM_DOT_NOT_FOUND.
/// Chỉ đọc; không đổi dữ liệu.
/// </summary>
[ApiController]
[Route("api/v1/dot-datn/{dotId:long}/bao-cao")]
[Tags("BaoCaoExcel")]
public sealed class BaoCaoExcelController(IXuatExcelService service) : ControllerBase
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Kết quả xét giao kèm lý do và mã ngoại lệ (lần xét gần nhất).</summary>
    [HttpGet("xet-giao/xlsx", Name = "baoCaoXetGiaoXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> XetGiao(long dotId, CancellationToken ct)
    {
        var (noi, ten) = await service.BaoCaoXetGiaoAsync(dotId, ct);
        return File(noi, KieuXlsx, ten);
    }

    /// <summary>Phân công GVHD/GVĐD còn hiệu lực theo hồ sơ.</summary>
    [HttpGet("phan-cong/xlsx", Name = "baoCaoPhanCongXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> PhanCong(long dotId, CancellationToken ct)
    {
        var (noi, ten) = await service.BaoCaoPhanCongAsync(dotId, ct);
        return File(noi, KieuXlsx, ten);
    }

    /// <summary>Lịch bảo vệ theo hội đồng: ngày, ca, thứ tự, phòng, trạng thái.</summary>
    [HttpGet("lich-bao-ve/xlsx", Name = "baoCaoLichBaoVeXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> LichBaoVe(long dotId, CancellationToken ct)
    {
        var (noi, ten) = await service.BaoCaoLichBaoVeAsync(dotId, ct);
        return File(noi, KieuXlsx, ten);
    }

    /// <summary>Danh sách hoãn bảo vệ, phải làm lại, không đủ điều kiện, kèm hạn hoãn.</summary>
    [HttpGet("hoan-lam-lai/xlsx", Name = "baoCaoHoanLamLaiXlsx")]
    [CoQuyen(Quyen.DotQuanLy)]
    [Produces(KieuXlsx)]
    public async Task<IActionResult> HoanLamLai(long dotId, CancellationToken ct)
    {
        var (noi, ten) = await service.BaoCaoHoanLamLaiAsync(dotId, ct);
        return File(noi, KieuXlsx, ten);
    }
}
