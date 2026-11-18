// Phần 3 · P2.3 — tính hạn mốc tiến độ dùng chung cho đơn gia hạn (C05) và khung đơn tổng quát.
using Microsoft.EntityFrameworkCore;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Workflow;

namespace Upm.Infrastructure.TienDo;

/// <summary>
/// Hạn mốc tiến độ của một đợt và hạn hiện tại của mốc chưa nộp của SV. Tách khỏi <see cref="TienDoService"/> để các bộ xử
/// lý hiệu lực đơn (P2.3) dùng chung, không tạo vòng phụ thuộc DI.
/// </summary>
internal static class TienDoHan
{
    /// <summary>Danh sách mốc của đợt; đợt cũ chưa có mốc thì sinh mặc định một lần (như trước đây).</summary>
    public static async Task<List<MocTienDo>> LayMocAsync(UpmDbContext db, long dotId, CancellationToken ct)
    {
        var mocs = await db.MocTienDo.Where(x => x.DotId == dotId).OrderBy(x => x.MaMoc).ToListAsync(ct);
        if (mocs.Count == 0)
        {
            // Đợt tạo trước khi có tính năng mốc: sinh mặc định một lần.
            var dot = await db.DotDATN.AsNoTracking().SingleAsync(x => x.Id == dotId, ct);
            db.MocTienDo.AddRange(DotDATNService.SinhMocMacDinh(dot));
            await db.SaveChangesAsync(ct);
            mocs = await db.MocTienDo.Where(x => x.DotId == dotId).OrderBy(x => x.MaMoc).ToListAsync(ct);
        }
        return mocs;
    }

    /// <summary>Hạn hiện tại của mốc chưa nộp (hoặc mốc cuối nếu đã nộp hết): dùng làm mốc so sánh khi gia hạn (C05).</summary>
    public static async Task<DateOnly> HanHienTaiCuaMocChuaNopAsync(UpmDbContext db, SVTrongDot hoSo, CancellationToken ct)
    {
        var mocs = (await LayMocAsync(db, hoSo.DotId, ct))
            .Select(m => new TienDoService.MocRow(m.Id, m.MaMoc, m.NgayHan, m.YeuCauToiThieuPct)).ToArray();
        var bao = await db.BaoCaoTienDo.AsNoTracking().Where(b => b.SVTrongDotId == hoSo.Id)
            .Select(b => new TienDoService.BaoRow(b.Id, b.SVTrongDotId, b.MocTienDoId, b.NgayNop, b.FileId, b.TyLeHoanThanhPct, b.KetQua, b.DiemTienDo, b.GVHDNhanXet, b.CamKetAI))
            .ToListAsync(ct);
        var theo = bao.GroupBy(b => b.MocTienDoId).ToDictionary(g => g.Key, g => g.First());
        var chuaNop = mocs.Where(m => !theo.ContainsKey(m.Id)).OrderBy(m => m.MaMoc).FirstOrDefault()
            ?? mocs.OrderBy(m => m.MaMoc).Last();
        var tinh = TienDoService.TinhHan(mocs, theo.ToDictionary(kv => kv.Key, kv => kv.Value), null);
        return tinh.Single(t => t.Moc.Id == chuaNop.Id).Han;
    }
}
