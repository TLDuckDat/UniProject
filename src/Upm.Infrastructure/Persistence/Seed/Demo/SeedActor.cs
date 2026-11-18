using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Upm.Infrastructure.Identity;

namespace Upm.Infrastructure.Persistence.Seed.Demo;

/// <summary>Người thực hiện một bước của bộ dữ liệu demo: một tài khoản thật trong CSDL.</summary>
internal sealed record NguoiThucHien(long TaiKhoanId, string TenDangNhap, long? GiangVienId = null, long? SinhVienId = null);

/// <summary>
/// Đóng vai tài khoản thật để service kiểm quyền như khi người đó đăng nhập: gắn principal của tài khoản
/// vào <see cref="IHttpContextAccessor"/> trong thời gian một bước. Mỗi bước mở scope DI riêng, vì
/// <c>QuyenHienTai</c> cache quyền theo scope: đổi người trong cùng scope sẽ dùng quyền của người cũ.
/// Không tắt kiểm quyền và không ghi trạng thái tắt: mọi thay đổi đi qua service và workflow như API.
/// </summary>
internal sealed class SeedActor(IHttpContextAccessor accessor, IServiceScopeFactory scopes)
{
    public async Task<T> ChayAsync<T>(NguoiThucHien nguoi, long? coSoId, Func<IServiceProvider, Task<T>> viec)
    {
        var truoc = accessor.HttpContext;
        accessor.HttpContext = TaoNgu(nguoi, coSoId);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            return await viec(scope.ServiceProvider);
        }
        finally
        {
            accessor.HttpContext = truoc;
        }
    }

    /// <summary>Bước không trả kết quả (ví dụ xác nhận bản cuối).</summary>
    public Task ThucHienAsync(NguoiThucHien nguoi, long? coSoId, Func<IServiceProvider, Task> viec) =>
        ChayAsync<bool>(nguoi, coSoId, async sp =>
        {
            await viec(sp);
            return true;
        });

    private static DefaultHttpContext TaoNgu(NguoiThucHien nguoi, long? coSoId)
    {
        var claims = new List<Claim>
        {
            new(UpmClaims.Sub, nguoi.TaiKhoanId.ToString(CultureInfo.InvariantCulture)),
            new(UpmClaims.TenDangNhap, nguoi.TenDangNhap),
        };
        if (nguoi.GiangVienId is { } gv)
        {
            claims.Add(new Claim(UpmClaims.GiangVienId, gv.ToString(CultureInfo.InvariantCulture)));
        }

        if (nguoi.SinhVienId is { } sv)
        {
            claims.Add(new Claim(UpmClaims.SinhVienId, sv.ToString(CultureInfo.InvariantCulture)));
        }

        var ctx = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "UpmDemoSeed")),
        };
        if (coSoId is { } cs)
        {
            ctx.Request.Headers[HttpCurrentUser.CoSoHeader] = cs.ToString(CultureInfo.InvariantCulture);
        }

        return ctx;
    }
}
