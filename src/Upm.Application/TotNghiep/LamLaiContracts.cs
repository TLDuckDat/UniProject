using Upm.Domain.Enums;

namespace Upm.Application.TotNghiep;

/// <summary>Đăng ký làm lại ĐATN ở đợt sau (Phần 13.3 · G04): tạo hồ sơ mới liên kết hồ sơ cũ.</summary>
public sealed record DangKyLamLaiRequest(long DotId);

/// <summary>Đợt đang mở ở cơ sở của hồ sơ cũ mà SV có thể đăng ký làm lại.</summary>
public sealed record LamLaiDotItem(long Id, string MaDot, string TenDot, string NamHoc, byte HocKy);

/// <summary>
/// Điều kiện làm lại của một hồ sơ (chính chủ): CoTheDangKy = không có lý do chặn và còn đợt mở ở cùng cơ sở.
/// LyDo nêu rõ điều kiện chưa đạt (trạng thái, G04, thiếu đợt mở).
/// </summary>
public sealed record LamLaiKiemTraItem(
    bool CoTheDangKy,
    string? LyDo,
    DateOnly? HanToiDa,
    IReadOnlyList<LamLaiDotItem> DotMo);

/// <summary>Hồ sơ làm lại trong một đợt (PĐT): liên kết tới hồ sơ cũ (HoSoTruocId) và lần làm lại.</summary>
public sealed record HoSoLamLaiItem(
    long Id,
    long SinhVienId,
    string MaSV,
    string HoTen,
    int LanLamLai,
    TrangThaiSVTrongDot TrangThai,
    long HoSoTruocId,
    long DotCuId,
    string MaDotCu);

public interface ILamLaiService
{
    Task<long> DangKyAsync(long svTrongDotCuId, DangKyLamLaiRequest request, CancellationToken ct = default);

    Task<LamLaiKiemTraItem> KiemTraAsync(long svTrongDotCuId, CancellationToken ct = default);

    Task<IReadOnlyList<HoSoLamLaiItem>> HoSoLamLaiTrongDotAsync(long dotId, CancellationToken ct = default);
}
