using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Upm.Application.LichHocKyDaoTao;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.LichHocKyDaoTao;

/// <summary>
/// Lịch học kỳ theo cơ sở (D01). CRUD cho PĐT trong phạm vi cơ sở; AuditLog ghi qua interceptor.
/// Cũng là nguồn <see cref="ILichHocKy"/> cho xét bảo vệ, mở phiên và kiểm tra khi mở đợt.
/// </summary>
public sealed class LichHocKyService(UpmDbContext db, IScopeFilter scope) : ILichHocKyService, ILichHocKyNguon
{
    public const string MaThieu = "UPM_LICH_HOC_KY_THIEU";

    public async Task<IReadOnlyList<LichHocKyItem>> DanhSachAsync(long? coSoId, CancellationToken ct = default)
    {
        var query = await scope.LocAsync(db.LichHocKy.AsNoTracking(), ct: ct);
        if (coSoId is { } id) query = query.Where(x => x.CoSoId == id);
        return await query.OrderBy(x => x.CoSoId).ThenBy(x => x.NamHoc).ThenBy(x => x.HocKy)
            .Select(x => new LichHocKyItem(x.Id, x.CoSoId, x.NamHoc, x.HocKy, x.NgayBatDau, x.NgayKetThuc)).ToListAsync(ct);
    }

    public async Task<LichHocKyItem> TaoAsync(LichHocKyRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var namHoc = KiemTra(r);
        await KiemTraCoSoAsync(r.CoSoId, ct);
        if (await db.LichHocKy.AnyAsync(x => x.CoSoId == r.CoSoId && x.NamHoc == namHoc && x.HocKy == r.HocKy, ct))
            throw new DomainException("UPM_LICH_HOC_KY_TRUNG", $"Cơ sở đã có lịch học kỳ {r.HocKy} năm học {namHoc}.");
        var lich = new LichHocKy
        {
            CoSoId = r.CoSoId, NamHoc = namHoc, HocKy = r.HocKy, NgayBatDau = r.NgayBatDau, NgayKetThuc = r.NgayKetThuc,
        };
        db.LichHocKy.Add(lich);
        await db.SaveChangesAsync(ct);
        return Map(lich);
    }

    public async Task<LichHocKyItem> CapNhatAsync(long id, LichHocKyRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var namHoc = KiemTra(r);
        var lich = await TimAsync(id, ct);
        if (lich.CoSoId != r.CoSoId)
            throw new DomainException("UPM_LICH_HOC_KY_DOI_CO_SO", "Không chuyển lịch học kỳ sang cơ sở khác.");
        if ((lich.NamHoc != namHoc || lich.HocKy != r.HocKy)
            && await db.LichHocKy.AnyAsync(x => x.CoSoId == r.CoSoId && x.NamHoc == namHoc && x.HocKy == r.HocKy && x.Id != id, ct))
            throw new DomainException("UPM_LICH_HOC_KY_TRUNG", $"Cơ sở đã có lịch học kỳ {r.HocKy} năm học {namHoc}.");
        if (lich.NamHoc != namHoc || lich.HocKy != r.HocKy) await KiemTraKhongDangDungAsync(lich, ct);
        lich.NamHoc = namHoc;
        lich.HocKy = r.HocKy;
        lich.NgayBatDau = r.NgayBatDau;
        lich.NgayKetThuc = r.NgayKetThuc;
        await db.SaveChangesAsync(ct);
        return Map(lich);
    }

    public async Task XoaAsync(long id, CancellationToken ct = default)
    {
        var lich = await TimAsync(id, ct);
        await KiemTraKhongDangDungAsync(lich, ct);
        db.LichHocKy.Remove(lich);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ILichHocKy> ChoCoSoAsync(long coSoId, CancellationToken ct = default)
    {
        var rows = await db.LichHocKy.AsNoTracking().Where(x => x.CoSoId == coSoId)
            .Select(x => new { x.NamHoc, x.HocKy, x.NgayKetThuc }).ToListAsync(ct);
        var theoKy = rows.ToDictionary(x => KhoaHocKy(x.NamHoc, x.HocKy), x => x.NgayKetThuc, StringComparer.Ordinal);
        return new LichHocKyBang(coSoId, theoKy);
    }

    /// <summary>"2026-2027" + HK 1 → "2026.1" (cùng quy ước <see cref="HocKy"/> và kỳ xét của đợt).</summary>
    internal static string KhoaHocKy(string namHoc, byte hocKy) =>
        new HocKy(int.Parse(namHoc.AsSpan(0, 4), CultureInfo.InvariantCulture), hocKy).ToString();

    /// <summary>Đợt chưa đóng của cơ sở có học kỳ liền kề trùng lịch này → không xóa/đổi kỳ (mất hạn hoãn D01).</summary>
    private async Task KiemTraKhongDangDungAsync(LichHocKy lich, CancellationToken ct)
    {
        var khoa = KhoaHocKy(lich.NamHoc, lich.HocKy);
        var dots = await db.DotDATN.AsNoTracking().Where(x => x.CoSoId == lich.CoSoId && x.TrangThai != TrangThaiDot.Dong)
            .Select(x => new { x.MaDot, x.NamHoc, x.HocKy }).ToListAsync(ct);
        var dung = dots.Where(d => new HocKy(int.Parse(d.NamHoc.AsSpan(0, 4), CultureInfo.InvariantCulture), d.HocKy).KeTiep().ToString() == khoa)
            .Select(d => d.MaDot).ToList();
        if (dung.Count > 0)
            throw new DomainException("UPM_LICH_HOC_KY_DANG_DUNG",
                $"Học kỳ {khoa} là học kỳ liền kề của đợt đang mở ({string.Join(", ", dung)}); không xóa hoặc đổi kỳ.");
    }

    private async Task<LichHocKy> TimAsync(long id, CancellationToken ct)
    {
        var query = await scope.LocAsync(db.LichHocKy.AsQueryable(), ct: ct);
        return await query.SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new DomainException("UPM_LICH_HOC_KY_NOT_FOUND", "Không tìm thấy lịch học kỳ trong phạm vi được phép.");
    }

    private async Task KiemTraCoSoAsync(long coSoId, CancellationToken ct)
    {
        var coSo = await scope.LocAsync(db.CoSo.AsNoTracking(), ct: ct);
        if (!await coSo.AnyAsync(x => x.Id == coSoId, ct))
            throw new DomainException("UPM_PERMISSION_DENIED", "Cơ sở nằm ngoài phạm vi được phép.");
    }

    private static string KiemTra(LichHocKyRequest r)
    {
        var namHoc = r.NamHoc?.Trim() ?? string.Empty;
        if (namHoc.Length != 9 || namHoc[4] != '-'
            || !int.TryParse(namHoc.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var dau)
            || !int.TryParse(namHoc.AsSpan(5, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var cuoi)
            || cuoi != dau + 1)
            throw new DomainException("UPM_LICH_HOC_KY_NAM_HOC_KHONG_HOP_LE", "Năm học phải có dạng NNNN-NNNN liên tiếp (ví dụ 2026-2027).");
        if (r.HocKy is < 1 or > 3)
            throw new DomainException("UPM_LICH_HOC_KY_HOC_KY_KHONG_HOP_LE", "Học kỳ là 1, 2 hoặc 3 (hè).");
        if (r.NgayBatDau >= r.NgayKetThuc)
            throw new DomainException("UPM_LICH_HOC_KY_NGAY_KHONG_HOP_LE", "Ngày bắt đầu phải trước ngày kết thúc.");
        return namHoc;
    }

    private static LichHocKyItem Map(LichHocKy x) => new(x.Id, x.CoSoId, x.NamHoc, x.HocKy, x.NgayBatDau, x.NgayKetThuc);

    /// <summary>Lịch của một cơ sở đã nạp vào bộ nhớ.</summary>
    private sealed class LichHocKyBang(long coSoId, IReadOnlyDictionary<string, DateOnly> theoKy) : ILichHocKy
    {
        public DateOnly NgayKetThuc(HocKy hocKy) =>
            theoKy.TryGetValue(hocKy.ToString(), out var ngay)
                ? ngay
                : throw new DomainException(MaThieu,
                    $"Chưa có ngày kết thúc học kỳ {hocKy} của cơ sở (Id {coSoId}). Phòng ĐT nhập ở «Lịch học kỳ».");
    }
}
