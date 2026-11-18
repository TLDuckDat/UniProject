using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.Common;
using Upm.Application.LiemChinh;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.LiemChinh;

/// <summary>
/// Hồ sơ liêm chính (Phần 13.6). Phạm vi theo hồ sơ SV (CLAUDE.md §5.8: lọc qua SVTrongDot.CoSoId / CTDT.KhoaId);
/// ngoài phạm vi coi như không tìm thấy. Mở tự động khi vượt ngưỡng đạo văn nằm ở <c>QuyenService</c>.
/// </summary>
public sealed class HoSoLiemChinhService(
    UpmDbContext db,
    IScopeFilter scope,
    IClock clock,
    ICurrentUser currentUser) : IHoSoLiemChinhService
{
    private static readonly Expression<Func<HoSoLiemChinh, HoSoLiemChinhItem>> ChieuItem = x => new HoSoLiemChinhItem(
        x.Id, x.SVTrongDotId, x.SVTrongDot.DotId, x.SVTrongDot.SinhVien.MaSV, x.SVTrongDot.SinhVien.HoTen,
        x.TrangThai, x.HauKiemSauTotNghiep, x.NgayMo, x.LyDoMo, x.GhiNhan, x.CoViPham, x.KetLuan, x.NgayKetLuan, x.FileDinhKemId);

    public async Task<PagedResult<HoSoLiemChinhItem>> DanhSachAsync(TrangThaiLiemChinh? trangThai, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = await scope.LocAsync(db.HoSoLiemChinh.AsNoTracking(), ct: ct);
        if (trangThai is { } tt) query = query.Where(x => x.TrangThai == tt);
        var tong = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.NgayMo).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ChieuItem)
            .ToListAsync(ct);
        return new PagedResult<HoSoLiemChinhItem>(items, page, pageSize, tong);
    }

    public async Task<HoSoLiemChinhChiTietItem> ChiTietAsync(long id, CancellationToken ct = default)
    {
        var item = await (await scope.LocAsync(db.HoSoLiemChinh.AsNoTracking(), ct: ct))
            .Where(x => x.Id == id)
            .Select(ChieuItem)
            .SingleOrDefaultAsync(ct)
            ?? throw Loi("UPM_LIEM_CHINH_NOT_FOUND", "Không tìm thấy hồ sơ liêm chính trong phạm vi được phép.");
        var svTrongDotId = await db.HoSoLiemChinh.AsNoTracking().Where(x => x.Id == id).Select(x => x.SVTrongDotId).SingleAsync(ct);
        var phienBan = await db.PhienBanQuyen.AsNoTracking()
            .Where(x => x.SVTrongDotId == svTrongDotId)
            .OrderBy(x => x.SoPhienBan).ThenBy(x => x.Id)
            .Select(x => new PhienBanHashItem(x.Id, x.SoPhienBan, x.LoaiBan, x.HashSHA256, x.NgayNop, x.LaBanBaoVe))
            .ToListAsync(ct);
        return new HoSoLiemChinhChiTietItem(item, phienBan);
    }

    public async Task<HoSoLiemChinhItem> GhiNhanAsync(long id, LiemChinhGhiNhanRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var hs = await TaiTrongPhamViAsync(id, ct);
        if (!LiemChinhRules.CoTheXuLy(hs.TrangThai)) throw Loi("UPM_LIEM_CHINH_DA_KET_LUAN", "Hồ sơ đã kết luận; không ghi nhận thêm.");
        if (!LiemChinhRules.NoiDungHopLe(request.NoiDung)) throw Loi("UPM_LIEM_CHINH_NOI_DUNG_TRONG", "Ghi nhận phải có nội dung.");
        hs.GhiNhan = Cat(request.NoiDung.Trim(), 4000);
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).HoSo;
    }

    public async Task<HoSoLiemChinhItem> KetLuanAsync(long id, LiemChinhKetLuanRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var hs = await TaiTrongPhamViAsync(id, ct);
        if (!LiemChinhRules.CoTheXuLy(hs.TrangThai)) throw Loi("UPM_LIEM_CHINH_DA_KET_LUAN", "Hồ sơ đã kết luận; không kết luận lại tại đây.");
        if (!LiemChinhRules.NoiDungHopLe(request.KetLuan)) throw Loi("UPM_LIEM_CHINH_NOI_DUNG_TRONG", "Kết luận phải có nội dung.");
        hs.CoViPham = request.CoViPham;
        hs.KetLuan = Cat(request.KetLuan.Trim(), 4000);
        hs.NgayKetLuan = clock.Now.UtcDateTime;
        hs.NguoiKetLuanId = currentUser.TaiKhoanId;
        hs.TrangThai = TrangThaiLiemChinh.DaKetLuan;
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).HoSo;
    }

    public async Task<HoSoLiemChinhItem> DinhKemAsync(long id, LiemChinhDinhKemRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var hs = await TaiTrongPhamViAsync(id, ct);
        if (!LiemChinhRules.CoTheXuLy(hs.TrangThai)) throw Loi("UPM_LIEM_CHINH_DA_KET_LUAN", "Hồ sơ đã kết luận; không đính kèm thêm.");
        if (!await db.TepDinhKem.AnyAsync(x => x.Id == request.FileId, ct))
            throw Loi("UPM_LIEM_CHINH_FILE_KHONG_TON_TAI", "Không tìm thấy tệp đính kèm đã tải lên.");
        hs.FileDinhKemId = request.FileId;
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).HoSo;
    }

    public async Task<HoSoLiemChinhItem> MoHauKiemAsync(long svTrongDotId, LiemChinhMoHauKiemRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var hoSo = await (await scope.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct))
            .Where(x => x.Id == svTrongDotId)
            .Select(x => new { x.Id, x.TrangThai })
            .SingleOrDefaultAsync(ct)
            ?? throw Loi("UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ trong phạm vi được phép.");
        if (!LiemChinhRules.CoTheMoHauKiem(hoSo.TrangThai))
            throw Loi("UPM_LIEM_CHINH_CHUA_TOT_NGHIEP", "Chỉ mở hậu kiểm sau khi SV đã tốt nghiệp.");
        if (!LiemChinhRules.NoiDungHopLe(request.LyDo)) throw Loi("UPM_LIEM_CHINH_NOI_DUNG_TRONG", "Mở hậu kiểm phải ghi lý do.");
        if (await db.HoSoLiemChinh.AnyAsync(x => x.SVTrongDotId == svTrongDotId && x.TrangThai == TrangThaiLiemChinh.DangXuLy, ct))
            throw Loi("UPM_LIEM_CHINH_DANG_MO", "Hồ sơ đã có hồ sơ liêm chính đang xử lý.");

        var entity = new HoSoLiemChinh
        {
            SVTrongDotId = svTrongDotId,
            TrangThai = TrangThaiLiemChinh.DangXuLy,
            HauKiemSauTotNghiep = true,
            NgayMo = clock.Now.UtcDateTime,
            LyDoMo = Cat(request.LyDo.Trim(), 500),
        };
        db.HoSoLiemChinh.Add(entity);
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(entity.Id, ct)).HoSo;
    }

    private async Task<HoSoLiemChinh> TaiTrongPhamViAsync(long id, CancellationToken ct) =>
        await (await scope.LocAsync(db.HoSoLiemChinh, ct: ct)).SingleOrDefaultAsync(x => x.Id == id, ct)
        ?? throw Loi("UPM_LIEM_CHINH_NOT_FOUND", "Không tìm thấy hồ sơ liêm chính trong phạm vi được phép.");

    private static string Cat(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    private static DomainException Loi(string code, string message) => new(code, message);
}
