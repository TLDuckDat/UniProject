namespace Upm.Application.HoiDongBaoVe;

/// <summary>Biên bản của một buổi bảo vệ (Phần 12.4 · E10): chênh lệch điểm lớn nhất và xác nhận của Chủ tịch.</summary>
public sealed record BienBanItem(
    long LichBaoVeId,
    string NoiDung,
    decimal ChenhLechMax,
    decimal NguongChenhLech,
    bool CanChuTichXacNhan,
    bool ChuTichXacNhan,
    DateTime NgayLap);

public sealed record LapBienBanRequest(string NoiDung);

public interface IBienBanService
{
    /// <summary>Thư ký lập hoặc cập nhật biên bản buổi bảo vệ; tính chênh lệch từ phiếu của thành viên có mặt.</summary>
    Task<BienBanItem> LapAsync(long lichBaoVeId, LapBienBanRequest request, CancellationToken ct = default);

    /// <summary>Chủ tịch xác nhận biên bản (bắt buộc khi chênh lệch ≥ ngưỡng, E10).</summary>
    Task<BienBanItem> XacNhanAsync(long lichBaoVeId, CancellationToken ct = default);

    Task<BienBanItem?> LayAsync(long lichBaoVeId, CancellationToken ct = default);

    /// <summary>Biên bản dạng PDF (thành viên Hội đồng của buổi). Chưa lập biên bản thì báo lỗi nghiệp vụ.</summary>
    Task<(byte[] Noi, string TenFile)> XuatPdfAsync(long lichBaoVeId, CancellationToken ct = default);
}
