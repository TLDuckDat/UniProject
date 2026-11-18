using Upm.Domain.Enums;

namespace Upm.Domain.Rules;

/// <summary>
/// Vòng đời quyết định (Phần 13.5, P2.1c): Nháp → Ban hành. Hàm thuần; phạm vi do Infrastructure kiểm.
/// </summary>
public static class QuyetDinhRules
{
    /// <summary>Nháp mới sửa được số, ngày, loại, người ký, ghi chú và bản scan.</summary>
    public static bool CoTheSua(TrangThaiQuyetDinh trangThai) => trangThai == TrangThaiQuyetDinh.Nhap;

    /// <summary>Ban hành cần nháp, có số quyết định và bản scan đã tải lên.</summary>
    public static bool CoTheBanHanh(TrangThaiQuyetDinh trangThai, string? soQuyetDinh, long? fileScanId) =>
        trangThai == TrangThaiQuyetDinh.Nhap && !string.IsNullOrWhiteSpace(soQuyetDinh) && fileScanId is not null;

    /// <summary>Thay đổi sau ban hành chỉ qua quyết định điều chỉnh, và quyết định gốc phải đã ban hành.</summary>
    public static bool CoTheDieuChinh(TrangThaiQuyetDinh trangThaiGoc) => trangThaiGoc == TrangThaiQuyetDinh.BanHanh;
}
