using Upm.Domain.Rules;

namespace Upm.Application.LichHocKyDaoTao;

public sealed record LichHocKyItem(long Id, long CoSoId, string NamHoc, byte HocKy, DateOnly NgayBatDau, DateOnly NgayKetThuc);

public sealed record LichHocKyRequest(long CoSoId, string NamHoc, byte HocKy, DateOnly NgayBatDau, DateOnly NgayKetThuc);

/// <summary>CRUD lịch học kỳ cho Phòng ĐT (quyền hẹp LichHocKy.QuanLy, phạm vi cơ sở; AuditLog qua interceptor).</summary>
public interface ILichHocKyService
{
    Task<IReadOnlyList<LichHocKyItem>> DanhSachAsync(long? coSoId, CancellationToken ct = default);
    Task<LichHocKyItem> TaoAsync(LichHocKyRequest request, CancellationToken ct = default);
    Task<LichHocKyItem> CapNhatAsync(long id, LichHocKyRequest request, CancellationToken ct = default);
    Task XoaAsync(long id, CancellationToken ct = default);
}

/// <summary>
/// Nguồn lịch học kỳ cho luật nghiệp vụ (D01): nạp lịch của MỘT cơ sở thành <see cref="ILichHocKy"/> (tra trong bộ nhớ).
/// Học kỳ chưa có → DomainException UPM_LICH_HOC_KY_THIEU (lô xét ghi lỗi theo hồ sơ, không bỏ qua im lặng).
/// </summary>
public interface ILichHocKyNguon
{
    Task<ILichHocKy> ChoCoSoAsync(long coSoId, CancellationToken ct = default);
}
