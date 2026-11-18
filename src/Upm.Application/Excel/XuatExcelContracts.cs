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

    /// <summary>P2.1a · Danh sách của một lượt đẩy xét (chỉ SV trong lượt đó).</summary>
    Task<(byte[] Noi, string TenFile)> DanhSachLuotXetTotNghiepAsync(long dotId, long luotId, CancellationToken ct = default);

    /// <summary>Phần 14.3 · Kết quả xét giao (lần xét gần nhất) kèm lý do và mã ngoại lệ.</summary>
    Task<(byte[] Noi, string TenFile)> BaoCaoXetGiaoAsync(long dotId, CancellationToken ct = default);

    /// <summary>Phần 14.3 · Phân công GVHD/GVĐD còn hiệu lực theo hồ sơ.</summary>
    Task<(byte[] Noi, string TenFile)> BaoCaoPhanCongAsync(long dotId, CancellationToken ct = default);

    /// <summary>Phần 14.3 · Lịch bảo vệ theo hội đồng (ngày, ca, thứ tự, phòng, trạng thái).</summary>
    Task<(byte[] Noi, string TenFile)> BaoCaoLichBaoVeAsync(long dotId, CancellationToken ct = default);

    /// <summary>Phần 14.3 · Danh sách hoãn bảo vệ, phải làm lại, không đủ điều kiện, theo hạn.</summary>
    Task<(byte[] Noi, string TenFile)> BaoCaoHoanLamLaiAsync(long dotId, CancellationToken ct = default);
}
