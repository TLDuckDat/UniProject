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
/// <summary>Một dòng trong lịch bảo vệ của Hội đồng (Phần 11.4).</summary>
public sealed record LichBaoVePdfDong(DateOnly NgayBaoVe, byte Ca, int ThuTu, string TenPhong, string MaSV, string HoTen);

/// <summary>Lịch bảo vệ theo Hội đồng – in cho Giáo vụ và Hội đồng.</summary>
public sealed record LichBaoVePdfDuLieu(
    string TenDot,
    string NamHoc,
    string MaHD,
    string TenHD,
    IReadOnlyList<LichBaoVePdfDong> Dong);

/// <summary>
/// Dựng tài liệu PDF từ dữ liệu nghiệp vụ. Cài đặt bằng PDFsharp-MigraDoc (MIT) trong Infrastructure;
/// Application không biết thư viện PDF nào được dùng.
/// </summary>
public interface IPdfRenderer
{
    byte[] DungPhieuGiaoNhiemVu(PhieuGiaoPdfDuLieu d);

    byte[] DungLichBaoVe(LichBaoVePdfDuLieu d);

    byte[] DungBienBan(BienBanPdfDuLieu d);
}

/// <summary>Một thành viên Hội đồng có mặt, in trên biên bản.</summary>
public sealed record BienBanPdfThanhVien(string ChucDanh, string HoTen);

/// <summary>Biên bản buổi bảo vệ (Phần 12.4, PDF mục 12.8): chênh lệch điểm và xác nhận của Chủ tịch.</summary>
public sealed record BienBanPdfDuLieu(
    string TenDot,
    string NamHoc,
    string MaHD,
    DateOnly NgayBaoVe,
    byte Ca,
    string TenPhong,
    string MaSV,
    string HoTen,
    string TenDeTai,
    string NoiDung,
    decimal ChenhLechMax,
    decimal NguongChenhLech,
    bool ChuTichXacNhan,
    string ThuKy,
    IReadOnlyList<BienBanPdfThanhVien> ThanhVien);
