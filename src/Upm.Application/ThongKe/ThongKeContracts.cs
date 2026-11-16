namespace Upm.Application.ThongKe;

/// <summary>Một nhóm số liệu (nhãn + số lượng).</summary>
public sealed record ThongKeNhomItem(string Nhom, int SoLuong);

/// <summary>Số liệu tổng hợp của một đợt (Phần 14.1): tính bằng truy vấn GROUP BY phía SQL, không kéo bảng về bộ nhớ.</summary>
public sealed record ThongKeDotItem(
    int TongSinhVien,
    int SoDat,
    int SoKhongDat,
    int SoHoanBaoVe,
    int SoLamLai,
    int SoKhongDuDieuKien,
    IReadOnlyList<ThongKeNhomItem> TheoTrangThai,
    IReadOnlyList<ThongKeNhomItem> TheoCoSo,
    IReadOnlyList<ThongKeNhomItem> PhanBoDiemChu);

public interface IThongKeService
{
    Task<ThongKeDotItem> ThongKeDotAsync(long dotId, CancellationToken ct = default);
}
