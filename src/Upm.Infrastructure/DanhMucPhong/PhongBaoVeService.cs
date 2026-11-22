using Microsoft.EntityFrameworkCore;
using Upm.Application.DanhMucPhong;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.DanhMucPhong;

/// <summary>CRUD danh mục phòng bảo vệ. Phạm vi theo CƠ SỞ (IScopeFilter), tên phòng duy nhất trong cơ sở.</summary>
public sealed class PhongBaoVeService(UpmDbContext db, IScopeFilter scope) : IPhongBaoVeService
{
    public async Task<IReadOnlyList<PhongBaoVeItem>> DanhSachAsync(long? coSoId, CancellationToken ct = default)
    {
        var query = await scope.LocAsync(db.PhongBaoVe.AsNoTracking(), ct: ct);
        if (coSoId is { } id) query = query.Where(x => x.CoSoId == id);
        return await query.OrderBy(x => x.CoSoId).ThenBy(x => x.TenPhong)
            .Select(x => new PhongBaoVeItem(x.Id, x.CoSoId, x.TenPhong, x.SucChua, x.ConSuDung)).ToListAsync(ct);
    }

    public async Task<PhongBaoVeItem> TaoAsync(PhongBaoVeRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var ten = KiemTra(r);
        await KiemTraCoSoAsync(r.CoSoId, ct);
        if (await db.PhongBaoVe.AnyAsync(x => x.CoSoId == r.CoSoId && x.TenPhong == ten, ct))
            throw new DomainException("UPM_PHONG_TRUNG_TEN", $"Cơ sở đã có phòng {ten}.");
        var phong = new PhongBaoVe { CoSoId = r.CoSoId, TenPhong = ten, SucChua = r.SucChua, ConSuDung = r.ConSuDung };
        db.PhongBaoVe.Add(phong);
        await db.SaveChangesAsync(ct);
        return new PhongBaoVeItem(phong.Id, phong.CoSoId, phong.TenPhong, phong.SucChua, phong.ConSuDung);
    }

    public async Task<PhongBaoVeItem> CapNhatAsync(long id, PhongBaoVeRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var ten = KiemTra(r);
        var query = await scope.LocAsync(db.PhongBaoVe.AsQueryable(), ct: ct);
        var phong = await query.SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new DomainException("UPM_PHONG_NOT_FOUND", "Không tìm thấy phòng trong phạm vi được phép.");
        if (phong.CoSoId != r.CoSoId) throw new DomainException("UPM_PHONG_DOI_CO_SO", "Không chuyển phòng sang cơ sở khác.");
        if (await db.PhongBaoVe.AnyAsync(x => x.CoSoId == r.CoSoId && x.TenPhong == ten && x.Id != id, ct))
            throw new DomainException("UPM_PHONG_TRUNG_TEN", $"Cơ sở đã có phòng {ten}.");
        phong.TenPhong = ten;
        phong.SucChua = r.SucChua;
        phong.ConSuDung = r.ConSuDung;
        await db.SaveChangesAsync(ct);
        return new PhongBaoVeItem(phong.Id, phong.CoSoId, phong.TenPhong, phong.SucChua, phong.ConSuDung);
    }

    private static string KiemTra(PhongBaoVeRequest r)
    {
        var ten = r.TenPhong?.Trim() ?? string.Empty;
        if (ten.Length is 0 or > 50) throw new DomainException("UPM_PHONG_TEN_KHONG_HOP_LE", "Tên phòng từ 1 đến 50 ký tự.");
        if (r.SucChua < 1) throw new DomainException("UPM_PHONG_SUC_CHUA_KHONG_HOP_LE", "Sức chứa phải lớn hơn 0.");
        return ten;
    }

    private async Task KiemTraCoSoAsync(long coSoId, CancellationToken ct)
    {
        var coSo = await scope.LocAsync(db.CoSo.AsNoTracking(), ct: ct);
        // Phạm vi KHOA (Giáo vụ): được quản lý phòng của cơ sở chứa khoa của mình.
        var khoa = await scope.LocAsync(db.Khoa.AsNoTracking(), ct: ct);
        if (!await coSo.AnyAsync(x => x.Id == coSoId, ct) && !await khoa.AnyAsync(x => x.CoSoId == coSoId, ct))
            throw new DomainException("UPM_PERMISSION_DENIED", "Cơ sở nằm ngoài phạm vi được phép.");
    }
}
