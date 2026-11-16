namespace Upm.Application.HoiDongBaoVe;

/// <summary>Kết quả chốt điểm từng sinh viên của Hội đồng (Phần 12.5).</summary>
public sealed record ChotDiemSvItem(
    long SVTrongDotId,
    string MaSV,
    decimal DiemQuaTrinh,
    decimal DiemBaoVe,
    decimal DiemDATN,
    string DiemChu,
    decimal DiemHe4,
    bool Dat);

public sealed record ChotDiemKetQua(long HoiDongId, IReadOnlyList<ChotDiemSvItem> SinhVien);

public interface IChotDiemService
{
    /// <summary>
    /// Chốt điểm Hội đồng (PĐT): kiểm F04 (đủ phiếu), E08 (trực tuyến), quorum, E10 (chênh lệch đã được Chủ tịch xác nhận);
    /// tính điểm qua TinhDiemDATN, lưu DiemDATN, lịch → DaBaoVe, rồi chuyển T17 → T18/T19 (→ T20 nếu không đạt).
    /// Không ghi gì nếu còn sinh viên chưa đủ điều kiện.
    /// </summary>
    Task<ChotDiemKetQua> ChotAsync(long hoiDongId, CancellationToken ct = default);
}
