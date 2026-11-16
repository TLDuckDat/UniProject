using Microsoft.EntityFrameworkCore;
using Upm.Application.PhanQuyen;
using Upm.Application.ThongKe;
using Upm.Domain.Common;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.ThongKe;

/// <summary>
/// Số liệu đợt (Phần 14.1). Mỗi nhóm là một truy vấn GROUP BY trên SQL (chỉ trả số đếm); đợt lấy qua IScopeFilter.
/// </summary>
public sealed class ThongKeService(UpmDbContext db, IScopeFilter scope) : IThongKeService
{
    private static readonly TrangThaiSVTrongDot[] KhongDuDieuKien = [TrangThaiSVTrongDot.KHONG_DU_DK, TrangThaiSVTrongDot.KHONG_DU_DK_CHUYEN_THAY_THE];
    private static readonly TrangThaiSVTrongDot[] Dat = [TrangThaiSVTrongDot.DAT, TrangThaiSVTrongDot.CHO_BAN_CUOI, TrangThaiSVTrongDot.HOAN_TAT];

    public async Task<ThongKeDotItem> ThongKeDotAsync(long dotId, CancellationToken ct = default)
    {
        var dotQuery = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        _ = await dotQuery.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

        var theoTrangThai = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dotId)
            .GroupBy(x => x.TrangThai).Select(g => new { Nhom = g.Key, SoLuong = g.Count() }).ToListAsync(ct);
        var theoCoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dotId)
            .GroupBy(x => x.CoSo.MaCoSo).Select(g => new { Nhom = g.Key, SoLuong = g.Count() }).ToListAsync(ct);
        var phanBoDiem = await db.DiemDATN.AsNoTracking().Where(x => x.SVTrongDot.DotId == dotId)
            .GroupBy(x => x.DiemChu).Select(g => new { Nhom = g.Key, SoLuong = g.Count() }).ToListAsync(ct);

        int Dem(IEnumerable<TrangThaiSVTrongDot> ds) => theoTrangThai.Where(x => ds.Contains(x.Nhom)).Sum(x => x.SoLuong);

        return new ThongKeDotItem(
            TongSinhVien: theoTrangThai.Sum(x => x.SoLuong),
            SoDat: Dem(Dat),
            SoKhongDat: Dem([TrangThaiSVTrongDot.KHONG_DAT]),
            SoHoanBaoVe: Dem([TrangThaiSVTrongDot.HOAN_BAO_VE]),
            SoLamLai: Dem([TrangThaiSVTrongDot.PHAI_LAM_LAI]),
            SoKhongDuDieuKien: Dem(KhongDuDieuKien),
            TheoTrangThai: theoTrangThai.Select(x => new ThongKeNhomItem(x.Nhom.ToString(), x.SoLuong))
                .OrderBy(x => x.Nhom, StringComparer.Ordinal).ToList(),
            TheoCoSo: theoCoSo.Select(x => new ThongKeNhomItem(x.Nhom, x.SoLuong)).OrderBy(x => x.Nhom, StringComparer.Ordinal).ToList(),
            PhanBoDiemChu: phanBoDiem.Select(x => new ThongKeNhomItem(x.Nhom, x.SoLuong)).OrderBy(x => x.Nhom, StringComparer.Ordinal).ToList());
    }
}
