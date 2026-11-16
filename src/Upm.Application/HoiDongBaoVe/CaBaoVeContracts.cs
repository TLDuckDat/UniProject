namespace Upm.Application.HoiDongBaoVe;

/// <summary>Giờ của một ca trong đợt (Phần 11.6b · A3).</summary>
public sealed record CaBaoVeItem(byte Ca, TimeOnly GioBatDau, TimeOnly GioKetThuc);

/// <summary>Thay toàn bộ cấu hình giờ các ca của đợt.</summary>
public sealed record LuuCaBaoVeRequest(IReadOnlyList<CaBaoVeItem> Cac);

public interface ICaBaoVeService
{
    Task<IReadOnlyList<CaBaoVeItem>> DanhSachAsync(long dotId, CancellationToken ct = default);

    /// <summary>Lưu cấu hình ca (Giáo vụ). Không cho bỏ ca đã có lịch bảo vệ trong đợt.</summary>
    Task<IReadOnlyList<CaBaoVeItem>> LuuAsync(long dotId, LuuCaBaoVeRequest request, CancellationToken ct = default);
}
