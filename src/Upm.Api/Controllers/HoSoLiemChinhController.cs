using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Common;
using Upm.Application.LiemChinh;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 13.6 · Hồ sơ liêm chính (D11, G06): PĐT ghi nhận, kết luận, đính kèm; mở hậu kiểm sau tốt nghiệp.</summary>
[ApiController]
[Route("api/v1/liem-chinh")]
[Tags("LiemChinh")]
public sealed class HoSoLiemChinhController(IHoSoLiemChinhService service) : ControllerBase
{
    /// <summary>Danh sách hồ sơ liêm chính trong phạm vi cơ sở, lọc theo trạng thái, phân trang.</summary>
    [HttpGet(Name = "liemChinhDanhSach")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<PagedResult<HoSoLiemChinhItem>> DanhSach([FromQuery] TrangThaiLiemChinh? trangThai, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        service.DanhSachAsync(trangThai, page, pageSize, ct);

    /// <summary>Chi tiết hồ sơ liêm chính kèm các phiên bản quyển theo băm SHA-256 (G06).</summary>
    [HttpGet("{id:long}", Name = "liemChinhChiTiet")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<HoSoLiemChinhChiTietItem> ChiTiet(long id, CancellationToken ct) => service.ChiTietAsync(id, ct);

    /// <summary>Ghi nhận của PĐT (chỉ khi đang xử lý).</summary>
    [HttpPost("{id:long}/ghi-nhan", Name = "liemChinhGhiNhan")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<HoSoLiemChinhItem> GhiNhan(long id, [FromBody] LiemChinhGhiNhanRequest request, CancellationToken ct) =>
        service.GhiNhanAsync(id, request, ct);

    /// <summary>Kết luận: vi phạm hoặc không vi phạm (một lần). Vi phạm là đầu vào G05 khi RuleSet bật.</summary>
    [HttpPost("{id:long}/ket-luan", Name = "liemChinhKetLuan")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<HoSoLiemChinhItem> KetLuan(long id, [FromBody] LiemChinhKetLuanRequest request, CancellationToken ct) =>
        service.KetLuanAsync(id, request, ct);

    /// <summary>Đính kèm tệp đã tải lên qua API tệp đính kèm (chỉ khi đang xử lý).</summary>
    [HttpPut("{id:long}/tep-dinh-kem", Name = "liemChinhDinhKem")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<HoSoLiemChinhItem> DinhKem(long id, [FromBody] LiemChinhDinhKemRequest request, CancellationToken ct) =>
        service.DinhKemAsync(id, request, ct);

    /// <summary>G06: PĐT mở hậu kiểm cho SV đã tốt nghiệp (HOAN_TAT), kèm lý do.</summary>
    [HttpPost("~/api/v1/svtrongdot/{id:long}/mo-hau-kiem", Name = "liemChinhMoHauKiem")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<HoSoLiemChinhItem> MoHauKiem(long id, [FromBody] LiemChinhMoHauKiemRequest request, CancellationToken ct) =>
        service.MoHauKiemAsync(id, request, ct);
}
