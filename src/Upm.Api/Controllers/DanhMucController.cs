using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Common;
using Upm.Application.DanhMuc;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>
/// Danh mục dùng chung. Ghi: chỉ Quản trị (DanhMuc.QuanLy). Đọc: Quản trị mọi loại; Lãnh đạo Khoa (HoiDong.DeXuat, 23/11/2026)
/// chỉ đọc «khoa» và «giang-vien» để lập đề xuất Hội đồng – vẫn lọc theo phạm vi khoa (ScopeFilter).
/// </summary>
[ApiController]
[Route("api/v1/danh-muc")]
[Tags("DanhMuc")]
public sealed class DanhMucController(IDanhMucService service, IQuyenHienTai quyen) : ControllerBase
{
    /// <summary>Loại danh mục Lãnh đạo Khoa được ĐỌC để chọn khoa và thành viên Hội đồng.</summary>
    private static readonly HashSet<string> LoaiDocChoDeXuatHoiDong = new(["khoa", "giang-vien"], StringComparer.OrdinalIgnoreCase);

    [HttpGet("{loai}")]
    [CoQuyen(Quyen.DanhMucQuanLy, Quyen.HoiDongDeXuat)]
    public async Task<PagedResult<DanhMucItem>> DanhSach(string loai, [FromQuery] string? q, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, [FromQuery] string? sort = null, [FromQuery] bool desc = false, CancellationToken ct = default)
    {
        await KiemTraDocAsync(loai, ct);
        return await service.DanhSachAsync(loai, new DanhMucQuery(q, page, pageSize, sort, desc), ct);
    }

    [HttpGet("{loai}/{id:long}")]
    [CoQuyen(Quyen.DanhMucQuanLy, Quyen.HoiDongDeXuat)]
    public async Task<DanhMucItem> Lay(string loai, long id, CancellationToken ct)
    {
        await KiemTraDocAsync(loai, ct);
        return await service.LayAsync(loai, id, ct);
    }

    [HttpPost("{loai}")]
    [CoQuyen(Quyen.DanhMucQuanLy)]
    public async Task<ActionResult<DanhMucItem>> Tao(string loai, DanhMucRequest request, CancellationToken ct)
    {
        var item = await service.TaoAsync(loai, request, ct);
        return CreatedAtAction(nameof(Lay), new { loai, id = item.Id }, item);
    }

    [HttpPut("{loai}/{id:long}")]
    [CoQuyen(Quyen.DanhMucQuanLy)]
    public Task<DanhMucItem> Sua(string loai, long id, DanhMucRequest request, CancellationToken ct) => service.SuaAsync(loai, id, request, ct);

    [HttpDelete("{loai}/{id:long}")]
    [CoQuyen(Quyen.DanhMucQuanLy)]
    public async Task<IActionResult> Xoa(string loai, long id, CancellationToken ct)
    {
        await service.XoaAsync(loai, id, ct);
        return NoContent();
    }

    /// <summary>Không có DanhMuc.QuanLy (Lãnh đạo Khoa): chỉ đọc khoa và giảng viên.</summary>
    private async Task KiemTraDocAsync(string loai, CancellationToken ct)
    {
        if ((await quyen.LayAsync(ct)).CoQuyen(Quyen.DanhMucQuanLy)) return;
        if (!LoaiDocChoDeXuatHoiDong.Contains(loai))
            throw new DomainException("UPM_PERMISSION_DENIED", "Bạn chỉ được xem danh mục khoa và giảng viên.");
    }
}
