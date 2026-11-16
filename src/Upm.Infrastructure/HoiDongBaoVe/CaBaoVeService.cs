using Microsoft.EntityFrameworkCore;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// Giờ các ca của đợt (Phần 11.6b · A3). Xem: LichBaoVe.Xem; sửa: LichBaoVe.Xep. Đợt lấy qua IScopeFilter.
/// </summary>
public sealed class CaBaoVeService(
    UpmDbContext db,
    IScopeFilter scope,
    IQuyenHienTai quyen) : ICaBaoVeService
{
    public async Task<IReadOnlyList<CaBaoVeItem>> DanhSachAsync(long dotId, CancellationToken ct = default)
    {
        await KiemTraQuyenAsync(Quyen.LichBaoVeXem, ct);
        await LayDotAsync(dotId, ct);
        return await db.CaBaoVe.AsNoTracking().Where(x => x.DotId == dotId).OrderBy(x => x.Ca)
            .Select(x => new CaBaoVeItem(x.Ca, x.GioBatDau, x.GioKetThuc)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CaBaoVeItem>> LuuAsync(long dotId, LuuCaBaoVeRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await KiemTraQuyenAsync(Quyen.LichBaoVeXep, ct);
        var dot = await LayDotAsync(dotId, ct);
        if (dot.TrangThai == TrangThaiDot.Dong) throw Loi("UPM_DOT_DA_DONG", "Đợt đã đóng, không sửa cấu hình ca.");

        var moi = request.Cac.Select(x => new CaGio(x.Ca, x.GioBatDau, x.GioKetThuc)).ToList();
        CaBaoVeRules.KiemTra(moi);

        var caDangDung = await db.LichBaoVe.AsNoTracking().Where(x => x.HoiDong.DotId == dotId)
            .Select(x => x.Ca).Distinct().ToListAsync(ct);
        var caBiBo = caDangDung.Where(c => moi.All(m => m.Ca != c)).OrderBy(c => c).ToList();
        if (caBiBo.Count > 0)
            throw Loi("UPM_CA_DANG_DUNG", $"Không được bỏ ca {string.Join(", ", caBiBo)} vì đang có lịch bảo vệ.");

        var hien = await db.CaBaoVe.Where(x => x.DotId == dotId).ToListAsync(ct);
        db.CaBaoVe.RemoveRange(hien.Where(h => moi.All(m => m.Ca != h.Ca)));
        foreach (var m in moi)
        {
            var dong = hien.FirstOrDefault(h => h.Ca == m.Ca);
            if (dong is null)
            {
                db.CaBaoVe.Add(new CaBaoVe { DotId = dotId, Ca = m.Ca, GioBatDau = m.GioBatDau, GioKetThuc = m.GioKetThuc });
            }
            else
            {
                dong.GioBatDau = m.GioBatDau;
                dong.GioKetThuc = m.GioKetThuc;
            }
        }
        await db.SaveChangesAsync(ct);
        return await DanhSachAsync(dotId, ct);
    }

    private async Task<DotDATN> LayDotAsync(long dotId, CancellationToken ct)
    {
        var query = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        return await query.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");
    }

    private async Task KiemTraQuyenAsync(string permission, CancellationToken ct)
    {
        var current = await quyen.LayAsync(ct);
        if (!current.CoQuyen(permission)) throw Loi("UPM_PERMISSION_DENIED", "Bạn không có quyền thực hiện thao tác này.");
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
