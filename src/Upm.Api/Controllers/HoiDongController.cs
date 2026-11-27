using Microsoft.AspNetCore.Mvc;
using Upm.Api.Authorization;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.PhanQuyen;

namespace Upm.Api.Controllers;

/// <summary>UC-4 · Hội đồng bảo vệ: đề xuất (Khoa), cấu hình trực tuyến (E08), QĐ thành lập (E01), thay thành viên (E04).</summary>
[ApiController]
[Route("api/v1")]
[Tags("HoiDong")]
public sealed class HoiDongController(IHoiDongService service, IMoPhienService mo) : ControllerBase
{
    /// <summary>
    /// Hội đồng mà người đang đăng nhập là thành viên còn hiệu lực, kèm chức danh của mình. Không cần quyền vai trò: phạm vi là
    /// chính tư cách thành viên (như «lịch của tôi»); thao tác chấm phiếu, nhập hộ, biên bản vẫn kiểm lại theo thành viên.
    /// </summary>
    [HttpGet("hoi-dong/cua-toi", Name = "hoiDongCuaToi")]
    public Task<IReadOnlyList<HoiDongCuaToiItem>> CuaToi(CancellationToken ct) => service.CuaToiAsync(ct);

    [HttpGet("dot-datn/{dotId:long}/hoi-dong", Name = "hoiDongDanhSach")]
    [CoQuyen(Quyen.HoiDongDeXuat, Quyen.DotQuanLy, Quyen.QuyetDinhGhiNhan, Quyen.LichBaoVeQuanLy)]
    public Task<IReadOnlyList<HoiDongItem>> DanhSach(long dotId, CancellationToken ct) =>
        service.DanhSachAsync(dotId, ct);

    [HttpPost("dot-datn/{dotId:long}/hoi-dong", Name = "hoiDongTao")]
    [CoQuyen(Quyen.HoiDongDeXuat)]
    public Task<HoiDongItem> Tao(long dotId, HoiDongTaoRequest request, CancellationToken ct) =>
        service.TaoAsync(dotId, request, ct);

    [HttpPut("hoi-dong/{id:long}", Name = "hoiDongSua")]
    [CoQuyen(Quyen.HoiDongDeXuat)]
    public Task<HoiDongItem> Sua(long id, HoiDongSuaRequest request, CancellationToken ct) => service.SuaAsync(id, request, ct);

    [HttpPut("hoi-dong/{id:long}/truc-tuyen", Name = "hoiDongCauHinhTrucTuyen")]
    [CoQuyen(Quyen.HoiDongDeXuat)]
    public Task<HoiDongItem> CauHinhTrucTuyen(long id, HoiDongTrucTuyenRequest request, CancellationToken ct) =>
        service.CapNhatTrucTuyenAsync(id, request, ct);

    [HttpPost("hoi-dong/{id:long}/quyet-dinh", Name = "hoiDongGhiNhanQuyetDinh")]
    [CoQuyen(Quyen.QuyetDinhGhiNhan)]
    public Task<HoiDongItem> GhiNhanQuyetDinh(long id, GhiNhanQuyetDinhHoiDongRequest request, CancellationToken ct) =>
        service.GhiNhanQuyetDinhAsync(id, request, ct);

    [HttpPost("hoi-dong/{id:long}/thay-thanh-vien", Name = "hoiDongThayThanhVien")]
    [CoQuyen(Quyen.HoiDongDeXuat, Quyen.QuyetDinhGhiNhan)]
    public Task<HoiDongItem> ThayThanhVien(long id, ThayThanhVienRequest request, CancellationToken ct) =>
        service.ThayThanhVienAsync(id, request, ct);

    /// <summary>Mở phiên: quyền do service kiểm (PĐT/Giáo vụ trong phạm vi, hoặc Chủ tịch/Thư ký của chính HĐ).</summary>
    [HttpPost("hoi-dong/{id:long}/mo-phien", Name = "hoiDongMoPhien")]
    public Task<MoPhienKetQua> MoPhien(long id, MoPhienRequest request, CancellationToken ct) =>
        mo.MoPhienAsync(id, request, ct);
}
