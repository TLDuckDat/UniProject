namespace Upm.Application.Workflow;

/// <summary>
/// Kết quả xét bảo vệ MỚI NHẤT của từng SV trong đợt (snapshot LoaiXet.BaoVe): K1–K6, GPA, cảnh báo, hạn hoãn.
/// Dùng cho màn hình Phòng ĐT (tab Được bảo vệ / Hoãn / Phải làm lại, drawer chi tiết).
/// </summary>
public sealed record XetBaoVeHoSoItem(
    long SVTrongDotId,
    string MaSV,
    string HoTen,
    string TrangThai,
    string? KetLuan,
    string? MaNgoaiLe,
    string? LyDo,
    string? CanhBaoGpa,
    bool? K1,
    bool? K2,
    bool? K3,
    bool? K4,
    bool? K5,
    bool? K6,
    int? TCChuaTichLuy,
    decimal? GpaTichLuy,
    decimal? GpaChinhThuc,
    decimal? GpaTinhLai,
    DateTime? ThoiDiemXet,
    DateOnly? NgayHanHoanBaoVe);

public interface IXetBaoVeHoSoQuery
{
    /// <summary>Hồ sơ trong đợt (theo phạm vi người dùng), kèm snapshot xét bảo vệ mới nhất (null nếu chưa xét).</summary>
    Task<IReadOnlyList<XetBaoVeHoSoItem>> DanhSachAsync(long dotId, CancellationToken ct = default);
}
