using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upm.Application.Abstractions;
using Upm.Domain.Entities;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Identity;

/// <summary>
/// Đếm lần đăng nhập sai theo cặp (TenDangNhap, IP). Đủ <see cref="DangNhapSaiOptions.SoLanToiDa"/> lần trong
/// <see cref="DangNhapSaiOptions.ThoiGianKhoaPhut"/> phút → khóa tạm cặp đó (tài khoản khác cùng IP vẫn đăng nhập được;
/// cùng tài khoản từ IP khác cũng không bị ảnh hưởng – tránh kẻ xấu cố tình khóa tài khoản người khác).
/// Bộ đếm nằm trong bảng <c>DangNhapSai</c> (SQL Server) nên mọi instance API dùng chung (Phần 15.2).
/// Cập nhật bằng MERGE có HOLDLOCK để không mất lần đếm khi hai yêu cầu sai đồng thời.
/// </summary>
public sealed class DangNhapSaiTracker(UpmDbContext db, IOptions<XacThucOptions> options, IClock clock)
{
    private DangNhapSaiOptions Cfg => options.Value.DangNhapSai;

    /// <summary>Thời gian còn bị khóa, null nếu không bị khóa.</summary>
    public async Task<TimeSpan?> ConBiKhoaAsync(string tenDangNhap, string? ip, CancellationToken ct = default)
    {
        var khoa = Key(tenDangNhap, ip);
        var now = clock.Now.UtcDateTime;
        var d = await db.DangNhapSai.AsNoTracking()
            .Where(x => x.Khoa == khoa)
            .Select(x => new { x.SoLan, x.HetHanLuc })
            .SingleOrDefaultAsync(ct);
        return d is not null && d.SoLan >= Cfg.SoLanToiDa && d.HetHanLuc > now
            ? d.HetHanLuc - now
            : null;
    }

    /// <summary>Ghi nhận một lần sai; trả về true nếu cặp (tài khoản, IP) đang bị khóa sau lần này.</summary>
    public async Task<bool> GhiNhanSaiAsync(string tenDangNhap, string? ip, CancellationToken ct = default)
    {
        var khoa = Key(tenDangNhap, ip);
        var now = clock.Now.UtcDateTime;
        var hetHanMoi = now + TimeSpan.FromMinutes(Cfg.ThoiGianKhoaPhut);
        var nguong = Cfg.SoLanToiDa;

        // Dọn các khóa đã hết hạn (có chỉ mục trên HetHanLuc); khóa hết hạn luôn coi như chưa đếm.
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM DangNhapSai WHERE HetHanLuc < {now}", ct);

        // Hết hạn thì đếm lại từ 1; còn hạn thì cộng 1. Một lệnh MERGE nên không có khoảng hở giữa đọc và ghi.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            MERGE DangNhapSai WITH (HOLDLOCK) AS t
            USING (VALUES ({khoa})) AS s (Khoa) ON t.Khoa = s.Khoa
            WHEN MATCHED THEN UPDATE SET
                SoLan = CASE WHEN t.HetHanLuc <= {now} THEN 1 ELSE t.SoLan + 1 END,
                HetHanLuc = CASE WHEN t.HetHanLuc <= {now} THEN {hetHanMoi} ELSE t.HetHanLuc END
            WHEN NOT MATCHED THEN INSERT (Khoa, SoLan, HetHanLuc) VALUES ({khoa}, 1, {hetHanMoi});
            """, ct);

        // Đủ ngưỡng thì khóa đủ thời gian tính từ lần sai cuối (như bản bộ nhớ trước đây).
        var soLan = await db.DangNhapSai.AsNoTracking().Where(x => x.Khoa == khoa).Select(x => x.SoLan).SingleAsync(ct);
        if (soLan < nguong) return false;
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE DangNhapSai SET HetHanLuc = {hetHanMoi} WHERE Khoa = {khoa}", ct);
        return true;
    }

    /// <summary>Đăng nhập thành công: xóa bộ đếm của cặp này.</summary>
    public Task XoaDemAsync(string tenDangNhap, string? ip, CancellationToken ct = default) =>
        db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM DangNhapSai WHERE Khoa = {Key(tenDangNhap, ip)}", ct);

    private static string Key(string tenDangNhap, string? ip) =>
        $"{tenDangNhap.Trim().ToLowerInvariant()}:{ip ?? "?"}";
}
