using Microsoft.AspNetCore.Mvc;
using Upm.Application.TotNghiep;

namespace Upm.Api.Controllers;

/// <summary>Phần 13.3 · Đăng ký làm lại ĐATN ở đợt sau (sinh viên chính chủ).</summary>
[ApiController]
[Route("api/v1/svtrongdot/{id:long}/dang-ky-lam-lai")]
[Tags("LamLai")]
public sealed class LamLaiController(ILamLaiService service) : ControllerBase
{
    [HttpPost(Name = "svLamLai")]
    public Task<long> DangKy(long id, DangKyLamLaiRequest request, CancellationToken ct) => service.DangKyAsync(id, request, ct);

    /// <summary>Điều kiện làm lại (G04, cùng cơ sở) và các đợt đang mở có thể chọn; chỉ sinh viên chính chủ.</summary>
    [HttpGet("kiem-tra", Name = "svLamLaiKiemTra")]
    public Task<LamLaiKiemTraItem> KiemTra(long id, CancellationToken ct) => service.KiemTraAsync(id, ct);
}

/// <summary>Phần 13.3 · Hồ sơ làm lại trong một đợt (PĐT): liên kết tới hồ sơ cũ.</summary>
[ApiController]
[Route("api/v1/dot-datn/{id:long}/ho-so-lam-lai")]
[Tags("LamLai")]
public sealed class LamLaiDotController(ILamLaiService service) : ControllerBase
{
    [HttpGet(Name = "dotHoSoLamLai")]
    [Upm.Api.Authorization.CoQuyen(Upm.Domain.PhanQuyen.Quyen.DotQuanLy)]
    public Task<IReadOnlyList<HoSoLamLaiItem>> HoSoLamLai(long id, CancellationToken ct) => service.HoSoLamLaiTrongDotAsync(id, ct);
}
