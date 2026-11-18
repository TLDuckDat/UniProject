using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.Common;
using Upm.Application.QuyetDinhQuanLy;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>Phần 13.5 · Quản lý tập trung quyết định (Phòng ĐT): danh sách, chi tiết, tạo, gắn bản scan.</summary>
[ApiController]
[Route("api/v1/quyet-dinh")]
[Tags("QuyetDinh")]
public sealed class QuyetDinhQuanLyController(IQuyetDinhQuanLyService service) : ControllerBase
{
    /// <summary>Danh sách quyết định trong phạm vi cơ sở, lọc theo loại, phân trang.</summary>
    [HttpGet(Name = "quyetDinhDanhSach")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<PagedResult<QuyetDinhItem>> DanhSach([FromQuery] LoaiQuyetDinh? loai, [FromQuery] TrangThaiQuyetDinh? trangThai, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        service.DanhSachAsync(loai, trangThai, page, pageSize, ct);

    /// <summary>Chi tiết quyết định và danh sách đối tượng chịu tác động. Ngoài phạm vi: 422 UPM_QD_NOT_FOUND.</summary>
    [HttpGet("{id:long}", Name = "quyetDinhChiTiet")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhChiTietItem> ChiTiet(long id, CancellationToken ct) => service.ChiTietAsync(id, ct);

    /// <summary>Tạo quyết định đã gắn số (khóa dữ liệu liên quan). Số trùng trong cơ sở: 422 UPM_QD_TRUNG_SO.</summary>
    [HttpPost(Name = "quyetDinhTao")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhItem> Tao([FromBody] QuyetDinhTaoRequest request, CancellationToken ct) => service.TaoAsync(request, ct);

    /// <summary>Gắn hoặc thay bản scan khi quyết định còn là nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    [HttpPut("{id:long}/file-scan", Name = "quyetDinhGanFileScan")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhItem> GanFileScan(long id, [FromBody] QuyetDinhGanFileRequest request, CancellationToken ct) =>
        service.GanFileScanAsync(id, request.FileId, ct);

    /// <summary>Sửa nháp (số, ngày, loại, người ký, ghi chú). Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    [HttpPut("{id:long}", Name = "quyetDinhCapNhat")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhItem> CapNhat(long id, [FromBody] QuyetDinhCapNhatRequest request, CancellationToken ct) =>
        service.CapNhatAsync(id, request, ct);

    /// <summary>Ban hành: cần số quyết định và bản scan. Khóa dữ liệu liên quan (DaKhoaDuLieu). Thiếu: 422 UPM_QD_CHUA_DU_DE_BAN_HANH.</summary>
    [HttpPost("{id:long}/ban-hanh", Name = "quyetDinhBanHanh")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhItem> BanHanh(long id, CancellationToken ct) => service.BanHanhAsync(id, ct);

    /// <summary>Quyết định điều chỉnh cho quyết định gốc đã ban hành: tạo nháp loại DieuChinh liên kết tới gốc.</summary>
    [HttpPost("{id:long}/dieu-chinh", Name = "quyetDinhDieuChinh")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhItem> DieuChinh(long id, [FromBody] QuyetDinhDieuChinhRequest request, CancellationToken ct) =>
        service.DieuChinhAsync(id, request, ct);

    /// <summary>P2.4: gắn đúng một đối tượng (SV trong đợt, hội đồng, phân công, hoặc bản ghi điểm) vào nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    [HttpPost("{id:long}/doi-tuong", Name = "quyetDinhGanDoiTuong")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhChiTietItem> GanDoiTuong(long id, [FromBody] QuyetDinhGanDoiTuongRequest request, CancellationToken ct) =>
        service.GanDoiTuongAsync(id, request, ct);

    /// <summary>P2.4: bỏ một đối tượng khỏi nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    [HttpDelete("{id:long}/doi-tuong/{doiTuongId:long}", Name = "quyetDinhBoDoiTuong")]
    [CoQuyen(Quyen.DotQuanLy)]
    public Task<QuyetDinhChiTietItem> BoDoiTuong(long id, long doiTuongId, CancellationToken ct) =>
        service.BoDoiTuongAsync(id, doiTuongId, ct);
}
