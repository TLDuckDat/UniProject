using Upm.Application.Common;
using Upm.Domain.Enums;

namespace Upm.Application.LiemChinh;

public sealed record HoSoLiemChinhItem(
    long Id,
    long SVTrongDotId,
    long DotId,
    string MaSV,
    string HoTen,
    TrangThaiLiemChinh TrangThai,
    bool HauKiemSauTotNghiep,
    DateTime NgayMo,
    string LyDoMo,
    string? GhiNhan,
    bool? CoViPham,
    string? KetLuan,
    DateTime? NgayKetLuan,
    long? FileDinhKemId);

/// <summary>Một phiên bản quyển của SV kèm băm SHA-256 để đối chiếu (G06: xem mọi phiên bản theo hash).</summary>
public sealed record PhienBanHashItem(long Id, int SoPhienBan, LoaiBanQuyen LoaiBan, string HashSHA256, DateTime NgayNop, bool LaBanBaoVe);

public sealed record HoSoLiemChinhChiTietItem(HoSoLiemChinhItem HoSo, IReadOnlyList<PhienBanHashItem> PhienBan);

public sealed record LiemChinhGhiNhanRequest(string NoiDung);

public sealed record LiemChinhKetLuanRequest(bool CoViPham, string KetLuan);

public sealed record LiemChinhDinhKemRequest(long FileId);

public sealed record LiemChinhMoHauKiemRequest(string LyDo);

/// <summary>
/// Hồ sơ liêm chính (Phần 13.6, D11/G06). PĐT quản lý; phạm vi theo cơ sở qua IScopeFilter (ngoài phạm vi: 422 UPM_LIEM_CHINH_NOT_FOUND).
/// Hồ sơ mở tự động khi tỉ lệ trùng vượt ngưỡng (nhập/quét đạo văn); PĐT mở lại sau tốt nghiệp để hậu kiểm.
/// </summary>
public interface IHoSoLiemChinhService
{
    Task<PagedResult<HoSoLiemChinhItem>> DanhSachAsync(TrangThaiLiemChinh? trangThai, int page, int pageSize, CancellationToken ct = default);

    Task<HoSoLiemChinhChiTietItem> ChiTietAsync(long id, CancellationToken ct = default);

    Task<HoSoLiemChinhItem> GhiNhanAsync(long id, LiemChinhGhiNhanRequest request, CancellationToken ct = default);

    Task<HoSoLiemChinhItem> KetLuanAsync(long id, LiemChinhKetLuanRequest request, CancellationToken ct = default);

    Task<HoSoLiemChinhItem> DinhKemAsync(long id, LiemChinhDinhKemRequest request, CancellationToken ct = default);

    Task<HoSoLiemChinhItem> MoHauKiemAsync(long svTrongDotId, LiemChinhMoHauKiemRequest request, CancellationToken ct = default);
}
