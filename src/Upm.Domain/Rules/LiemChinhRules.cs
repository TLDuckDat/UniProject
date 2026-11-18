using Upm.Domain.Enums;

namespace Upm.Domain.Rules;

/// <summary>
/// Hồ sơ liêm chính (Phần 13.6, D11/G06): điều kiện thao tác. Hàm thuần; phạm vi dữ liệu do Infrastructure kiểm.
/// </summary>
public static class LiemChinhRules
{
    /// <summary>Chỉ ghi nhận và kết luận khi hồ sơ đang xử lý; đã kết luận thì không đổi kết luận tại đây.</summary>
    public static bool CoTheXuLy(TrangThaiLiemChinh trangThai) => trangThai == TrangThaiLiemChinh.DangXuLy;

    /// <summary>Hậu kiểm (G06) chỉ mở lại khi SV đã tốt nghiệp (hồ sơ HOAN_TAT).</summary>
    public static bool CoTheMoHauKiem(TrangThaiSVTrongDot trangThaiHoSo) => trangThaiHoSo == TrangThaiSVTrongDot.HOAN_TAT;

    /// <summary>Ghi nhận, kết luận và mở lại bắt buộc có nội dung (không để trống).</summary>
    public static bool NoiDungHopLe(string? noiDung) => !string.IsNullOrWhiteSpace(noiDung);
}
