namespace Upm.Application.Workflow;

/// <summary>Kết quả xét bảo vệ của một SV trong lượt chạy (K1–K6 nằm trong snapshot XetDieuKien).</summary>
public sealed record XetBaoVeKetQuaItem(long SVTrongDotId, string MaSV, string KetLuan, string? MaNgoaiLe, string LyDo, string? CanhBaoGpa);

/// <summary>Lỗi dữ liệu của một SV (thiếu ý kiến GVHD, thiếu đọc duyệt, thiếu cấu hình lịch…) – không dừng cả đợt.</summary>
public sealed record XetBaoVeLoiItem(long SVTrongDotId, string MaSV, string Code, string Message);

/// <summary>Tổng hợp một lượt xét bảo vệ của đợt.</summary>
public sealed record XetBaoVeTongKet(
    int TongSo,
    IReadOnlyList<XetBaoVeKetQuaItem> KetQua,
    IReadOnlyList<XetBaoVeLoiItem> Loi);

/// <summary>
/// UC-4 · Job xét điều kiện bảo vệ (K1–K6): với mỗi hồ sơ DA_NOP_QUYEN, nạp dữ liệu, gọi <c>XetBaoVe.Xet</c>,
/// lưu snapshot LoaiXet.BaoVe, rồi chuyển T10/T11/T12 (job hệ thống). YEU_CAU_CHINH_SUA giữ nguyên trạng thái
/// (chờ GVĐD/SV sửa gấp theo T08/T09).
/// </summary>
public interface IXetBaoVeBatchRunner
{
    Task<XetBaoVeTongKet> ChayAsync(long dotId, long? nguoiChayId, CancellationToken ct = default);
}
