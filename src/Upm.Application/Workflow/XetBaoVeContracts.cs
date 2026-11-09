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

/// <summary>Tiến độ lượt xét (đã xử lý / tổng số hồ sơ / lỗi).</summary>
public sealed record XetBaoVeTienDo(int DaXuLy, int TongSo, IReadOnlyList<XetBaoVeLoiItem> Loi);

/// <summary>Trạng thái job xét bảo vệ Hangfire của một đợt (xem tiến độ và kết quả).</summary>
public sealed record XetBaoVeJobItem(
    string JobId,
    long DotId,
    string TrangThai,
    int DaXuLy,
    int TongSo,
    IReadOnlyList<XetBaoVeLoiItem> Loi,
    XetBaoVeTongKet? KetQua);

/// <summary>
/// UC-4 · Xét điều kiện bảo vệ K1–K6. Hồ sơ DA_NOP_QUYEN: kết luận → T10 (DUOC_BAO_VE), T11 (HOAN_BAO_VE, có hạn học kỳ
/// liền kề), T12 (PHAI_LAM_LAI, Phòng ĐT chạy). Hồ sơ HOAN_BAO_VE: xét lại → T13 khi K4–K6 đạt. YEU_CAU_CHINH_SUA: giữ nguyên.
/// Chạy lại được (idempotent): hồ sơ đã chuyển trạng thái không bị chuyển lần nữa.
/// </summary>
public interface IXetBaoVeBatchRunner
{
    /// <param name="boQuaNeuDauVaoKhongDoi">true (job hằng ngày): hồ sơ có InputHash trùng lần xét BaoVe gần nhất thì không ghi snapshot mới.
    /// false (Phòng ĐT bấm chạy): luôn ghi snapshot.</param>
    Task<XetBaoVeTongKet> ChayAsync(long dotId, long? nguoiChayId, IProgress<XetBaoVeTienDo>? progress = null, CancellationToken ct = default,
        bool boQuaNeuDauVaoKhongDoi = false);

    /// <summary>T14: hồ sơ HOAN_BAO_VE đã quá hạn hoãn (hết học kỳ liền kề) → PHAI_LAM_LAI, thông báo SV và GVHD. Trả về số hồ sơ chuyển.</summary>
    Task<int> ChuyenQuaHanHoanAsync(DateOnly homNay, CancellationToken ct = default);
}

/// <summary>Đưa job xét bảo vệ vào hàng đợi và đọc tiến độ/kết quả.</summary>
public interface IXetBaoVeJobScheduler
{
    XetBaoVeJobItem DuaVaoHangDoi(long dotId, long? nguoiChayId);
    XetBaoVeJobItem? LayGanNhat(long dotId);
    XetBaoVeJobItem? Lay(long dotId, string jobId);
}
