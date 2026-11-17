namespace Upm.Application.Excel;

/// <summary>
/// Xuất Excel theo phạm vi quyền (Phần 12.8 · bảng điểm đợt; Phần 14.3 sẽ dùng cùng cơ chế).
/// Trả về nội dung .xlsx và tên tệp. Phạm vi dữ liệu do Infrastructure kiểm qua IScopeFilter.
/// </summary>
public interface IXuatExcelService
{
    /// <summary>Bảng điểm đợt: một dòng cho mỗi hồ sơ SV trong đợt (điểm thành phần, điểm ĐATN, chữ, hệ 4, đạt, chốt lúc).</summary>
    Task<(byte[] Noi, string TenFile)> BangDiemDotAsync(long dotId, CancellationToken ct = default);

    /// <summary>Danh sách đẩy xét tốt nghiệp (Phần 13.2): điều kiện G01/G02, xếp loại, gợi ý hạ hạng và cảnh báo G03.</summary>
    Task<(byte[] Noi, string TenFile)> DanhSachXetTotNghiepAsync(long dotId, CancellationToken ct = default);
}
