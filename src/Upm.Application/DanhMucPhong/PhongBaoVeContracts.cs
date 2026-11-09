namespace Upm.Application.DanhMucPhong;

/// <summary>Phòng bảo vệ theo cơ sở (danh mục, Phần 6 – bổ sung P5). Ngừng sử dụng bằng ConSuDung = false, không xóa (lịch đã tham chiếu).</summary>
public sealed record PhongBaoVeRequest(long CoSoId, string TenPhong, int SucChua, bool ConSuDung = true);

public sealed record PhongBaoVeItem(long Id, long CoSoId, string TenPhong, int SucChua, bool ConSuDung);

public interface IPhongBaoVeService
{
    Task<IReadOnlyList<PhongBaoVeItem>> DanhSachAsync(long? coSoId, CancellationToken ct = default);
    Task<PhongBaoVeItem> TaoAsync(PhongBaoVeRequest request, CancellationToken ct = default);
    Task<PhongBaoVeItem> CapNhatAsync(long id, PhongBaoVeRequest request, CancellationToken ct = default);
}
