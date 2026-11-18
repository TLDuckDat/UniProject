using System.Globalization;
using Upm.Domain.Common;

namespace Upm.Application.Files;

/// <summary>
/// Loại tệp tải lên. <c>QuyenDATN</c>: NopQuyen, BanSuaGap, BanSuaSauBV, BanCuoi.
/// <c>TaiLieuKhac</c>: scan quyết định, minh chứng, báo cáo tiến độ, tệp đính kèm, file import.
/// </summary>
public enum LoaiTepTaiLen
{
    QuyenDATN,
    TaiLieuKhac,
}

/// <summary>Giới hạn dung lượng của một loại tệp (MB) và mã nghiệp vụ trả về khi vượt.</summary>
public sealed record GioiHanTepTaiLen(LoaiTepTaiLen Loai, int MB, string MaLoi)
{
    public long DungLuongByte => GioiHanTaiLen.MotMB * MB;
}

/// <summary>Giới hạn tải lên cho FE: để kiểm kích thước trước khi gửi (Phần 15.4).</summary>
public sealed record GioiHanTaiLenItem(int TongMB, int QuyenMB, int TaiLieuKhacMB);

/// <summary>
/// Giới hạn tải tệp dẫn xuất từ MỘT tham số <c>Files:GioiHanToiDaMB</c> (trần của mọi tệp):
/// nginx <c>client_max_body_size</c>, IIS <c>maxAllowedContentLength</c>, Kestrel <c>MaxRequestBodySize</c>
/// và <c>FormOptions.MultipartBodyLengthLimit</c> đều = trần cộng 10% dư cho phần header multipart.
/// Giới hạn theo loại (quyển, tệp khác) kiểm trong ứng dụng và phải không vượt trần.
/// </summary>
public static class GioiHanTaiLen
{
    public const long MotMB = 1024L * 1024L;

    /// <summary>Quyển ĐATN vượt giới hạn quyển (422).</summary>
    public const string MaQuyenQuaGioiHan = "UPM_QUYEN_QUA_GIOI_HAN";

    /// <summary>Tệp khác vượt giới hạn tệp khác (422).</summary>
    public const string MaTepQuaGioiHan = "UPM_TEP_QUA_GIOI_HAN";

    /// <summary>Tệp vượt giới hạn truyền tải của hệ thống, chặn ở tầng máy chủ/proxy (413).</summary>
    public const string MaVuotTranGioiHan = "UPM_TEP_VUOT_TRAN_GIOI_HAN";

    /// <summary>Hệ số dư cho phần header multipart: 10%.</summary>
    public const double TyLeDuMultipart = 0.10;

    /// <summary>Giới hạn truyền tải theo byte = trần × 1,10 (làm tròn xuống). Dùng cho Kestrel, IIS, FormOptions.</summary>
    public static long TranByte(int gioiHanToiDaMB)
    {
        var goc = checked(gioiHanToiDaMB * MotMB);
        return goc + (long)Math.Floor(goc * TyLeDuMultipart);
    }

    /// <summary>Cùng giới hạn theo MB nguyên, làm tròn lên (nginx chỉ nhận số MB nguyên). Luôn ≥ <see cref="TranByte"/>.</summary>
    public static int TranMB(int gioiHanToiDaMB) => (int)((gioiHanToiDaMB * 11L + 9) / 10);

    /// <summary>Ném lỗi nghiệp vụ nếu tệp vượt giới hạn của loại đó (mã theo <see cref="GioiHanTepTaiLen.MaLoi"/>).</summary>
    public static void KiemKichThuoc(long dungLuongByte, GioiHanTepTaiLen gioiHan)
    {
        if (dungLuongByte <= gioiHan.DungLuongByte) return;
        throw new DomainException(gioiHan.MaLoi, ThongDiepVuotGioiHan(gioiHan, dungLuongByte));
    }

    public static string ThongDiepVuotGioiHan(GioiHanTepTaiLen gioiHan, long dungLuongByte)
    {
        var ten = gioiHan.Loai == LoaiTepTaiLen.QuyenDATN ? "Quyển ĐATN" : "Tệp này";
        return $"{ten} vượt giới hạn {gioiHan.MB} MB (tệp {DinhDangMB(dungLuongByte)} MB). Hãy nén tệp hoặc tách nhỏ rồi tải lại.";
    }

    public static string ThongDiepVuotTran(int tranMB) =>
        $"Tệp vượt giới hạn tải lên {tranMB} MB của hệ thống. Hãy nén tệp hoặc tách nhỏ rồi tải lại.";

    /// <summary>Số MB hiển thị theo tiếng Việt (dấu phẩy, tối đa 1 chữ số thập phân).</summary>
    public static string DinhDangMB(long bytes) =>
        (bytes / (double)MotMB).ToString("0.#", CultureInfo.GetCultureInfo("vi-VN"));
}
