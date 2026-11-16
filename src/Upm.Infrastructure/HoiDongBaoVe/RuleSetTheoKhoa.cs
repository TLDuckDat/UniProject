using Microsoft.EntityFrameworkCore;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>Chọn RuleSet theo KHÓA sinh viên (RuleSetKhoaHoc, cùng cách chọn như xét bảo vệ) rồi đọc tham số quy chế.</summary>
internal static class RuleSetTheoKhoa
{
    /// <summary>RuleSet (entity) áp cho khóa sinh viên – dùng khi cần ghi RuleSetId/RuleVersion vào DiemDATN.</summary>
    public static async Task<Upm.Domain.Entities.RuleSet> RuleSetAsync(UpmDbContext db, int khoaHoc, CancellationToken ct)
    {
        var rows = await db.RuleSetKhoaHoc.AsNoTracking()
            .Select(x => new { x.RuleSet.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan }).ToListAsync(ct);
        var anhXa = rows.Select(x => new AnhXaRuleSetKhoa(x.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan)).ToList();
        var maRuleSet = ChonRuleSet.TheoKhoa(khoaHoc, anhXa).MaRuleSet;
        return await db.RuleSet.AsNoTracking().SingleAsync(x => x.MaRuleSet == maRuleSet, ct);
    }

    public static async Task<ThamSoQuyChe> ThamSoAsync(UpmDbContext db, int khoaHoc, CancellationToken ct)
    {
        var rows = await db.RuleSetKhoaHoc.AsNoTracking()
            .Select(x => new { x.RuleSet.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan }).ToListAsync(ct);
        var anhXa = rows.Select(x => new AnhXaRuleSetKhoa(x.MaRuleSet, x.KhoaHocTu, x.KhoaHocDen, x.CanXacNhan)).ToList();
        var maRuleSet = ChonRuleSet.TheoKhoa(khoaHoc, anhXa).MaRuleSet;
        var ruleSet = await db.RuleSet.AsNoTracking().SingleAsync(x => x.MaRuleSet == maRuleSet, ct);
        return ThamSoQuyChe.Tu(ruleSet);
    }
}
