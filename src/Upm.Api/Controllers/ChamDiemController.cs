using Microsoft.AspNetCore.Mvc;
using Upm.Application.HoiDongBaoVe;

namespace Upm.Api.Controllers;

/// <summary>Phần 12.1 · Phiếu điểm của thành viên Hội đồng: nhập, nộp (khóa), Thư ký nhập hộ. Phạm vi kiểm theo thành viên.</summary>
[ApiController]
[Route("api/v1")]
[Tags("ChamDiem")]
public sealed class ChamDiemController(IChamDiemService service) : ControllerBase
{
    /// <summary>Phiếu của chính thành viên đang đăng nhập (null nếu chưa nhập). Không trả phiếu người khác.</summary>
    [HttpGet("lich-bao-ve/{id:long}/phieu/cua-toi", Name = "phieuCuaToi")]
    public Task<PhieuDiemItem?> PhieuCuaToi(long id, CancellationToken ct) => service.PhieuCuaToiAsync(id, ct);

    /// <summary>Số thành viên có mặt và số đã nộp phiếu (không lộ điểm).</summary>
    [HttpGet("lich-bao-ve/{id:long}/phieu/tinh-trang", Name = "phieuTinhTrang")]
    public Task<TinhTrangPhieuItem> TinhTrang(long id, CancellationToken ct) => service.TinhTrangAsync(id, ct);

    /// <summary>Nhập hoặc sửa điểm của chính mình khi chưa nộp.</summary>
    [HttpPut("lich-bao-ve/{id:long}/phieu/cua-toi", Name = "phieuLuu")]
    public Task<PhieuDiemItem> Luu(long id, LuuPhieuDiemRequest request, CancellationToken ct) =>
        service.LuuPhieuAsync(id, request, ct);

    /// <summary>Nộp phiếu của chính mình: khóa, bắt buộc có nhận xét (E09).</summary>
    [HttpPost("lich-bao-ve/{id:long}/phieu/cua-toi/nop", Name = "phieuNop")]
    public Task<PhieuDiemItem> Nop(long id, CancellationToken ct) => service.NopPhieuAsync(id, ct);

    /// <summary>Thư ký nhập hộ điểm cho thành viên có mặt chưa nộp (E11).</summary>
    [HttpPut("lich-bao-ve/{id:long}/phieu/{thanhVienId:long}/nhap-ho", Name = "phieuNhapHo")]
    public Task<PhieuDiemItem> NhapHo(long id, long thanhVienId, LuuPhieuDiemRequest request, CancellationToken ct) =>
        service.NhapHoAsync(id, thanhVienId, request, ct);
}
