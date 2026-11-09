namespace Upm.Application.TienDo;

/// <summary>Dữ liệu in phiếu giao nhiệm vụ (mẫu đồ án tốt nghiệp).</summary>
public sealed record PhieuGiaoPdfDuLieu(
    string MaSV,
    string HoTen,
    string TenCTDT,
    string TenDot,
    string NamHoc,
    string GVHD,
    string NoiDungNhiemVu,
    string? YeuCauSanPham,
    DateOnly NgayGiao);

/// <summary>
/// Dựng tài liệu PDF từ dữ liệu nghiệp vụ. Cài đặt bằng PDFsharp-MigraDoc (MIT) trong Infrastructure;
/// Application không biết thư viện PDF nào được dùng.
/// </summary>
public interface IPdfRenderer
{
    byte[] DungPhieuGiaoNhiemVu(PhieuGiaoPdfDuLieu d);
}
