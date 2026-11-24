using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Testcontainers.MsSql;
using Upm.Application.Abstractions;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Persistence.Seed;
using Upm.Infrastructure.Persistence.Seed.Demo;
using Upm.Infrastructure.QuyenDocDuyet;

namespace Upm.Api.ConfigTests;

/// <summary>
/// API khởi động bằng appsettings.json THẬT (môi trường Production, không appsettings.Development.json), chỉ thêm
/// connection string tới container test. Mục tiêu: lỗi cấu hình (như thiếu lịch học kỳ trước đây – 6551019107/108) phải lộ
/// ra ở test, không bị factory test che. Bí mật Jwt:SigningKey không thể nằm trong appsettings.json: nguồn thật là biến
/// môi trường Jwt__SigningKey (docs/TRIEN-KHAI.md); test 1 chứng minh thiếu nó thì API dừng ngay với thông báo rõ ràng.
/// </summary>
public sealed class CauHinhThatTests : IAsyncLifetime
{
    private const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU17-ubuntu-22.04";

    /// <summary>Mã lỗi do THIẾU CẤU HÌNH/DỮ LIỆU NỀN (không phải dữ liệu của hồ sơ).</summary>
    private static readonly string[] MaLoiCauHinh = ["UPM_LICH_HOC_KY_THIEU", "UPM_DOT_THIEU_LICH_HOC_KY"];

    private readonly MsSqlContainer _sql = new MsSqlBuilder(SqlServerImage).Build();
    private string _cs = string.Empty;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _sql.StartAsync();
        _cs = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "UpmCauHinhThat",
            TrustServerCertificate = true,
        }.ConnectionString;
        // Bước triển khai (docs/TRIEN-KHAI.md mục 3): migration chạy TRƯỚC khi khởi động API – appsettings.json để
        // Database:MigrateOnStartup = false, còn Hangfire mở CSDL ngay khi API khởi động.
        await using var db = new UpmDbContext(new DbContextOptionsBuilder<UpmDbContext>().UseSqlServer(_cs).Options);
        await db.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync() => await _sql.DisposeAsync();

    [Fact]
    public async Task Chi_connection_string_thi_API_dung_ngay_va_bao_ro_thieu_Jwt_SigningKey()
    {
        await using var f = new CauHinhThatFactory(_cs, khoaKyBiMat: null);
        var ex = Assert.ThrowsAny<Exception>(() => f.Services);
        Assert.Contains("Jwt:SigningKey", ex.ToString());
    }

    /// <summary>Bí mật JWT và SMTP do production đặt bằng biến môi trường (docs/TRIEN-KHAI.md mục 2.1).</summary>
    private const string KhoaKy = "khoa-ky-bi-mat-cua-test-cau-hinh-that-0123456789";

    /// <summary>Smtp__Host/Port giả (cổng 1 bị từ chối ngay): thư nhắc việc của bộ demo vào hàng đợi với lỗi, không chậm.</summary>
    private static readonly Dictionary<string, string> SmtpThu = new() { ["Smtp:Host"] = "127.0.0.1", ["Smtp:Port"] = "1" };

    [Fact]
    public async Task Co_Jwt_nhung_thieu_Smtp_Host_thi_API_dung_ngay_va_bao_ro()
    {
        await using var f = new CauHinhThatFactory(_cs, khoaKyBiMat: KhoaKy);
        var ex = Assert.ThrowsAny<Exception>(() => f.Services);
        Assert.Contains("Smtp:Host", ex.ToString());
    }

    [Fact]
    public async Task Cau_hinh_that_chay_lo_xet_giao_va_xet_bao_ve_khong_co_loi_cau_hinh()
    {
        await using var f = new CauHinhThatFactory(_cs, khoaKyBiMat: KhoaKy, smtp: SmtpThu);
        var sp = f.Services;

        // Giá trị production lấy đúng từ appsettings.json / triển khai thật (không bị thay ở test).
        await using (var scope = sp.CreateAsyncScope())
        {
            var s = scope.ServiceProvider;
            Assert.False(s.GetRequiredService<IOptions<QuyenOptions>>().Value.DaoVanTuDong); // không chạy bộ giả lập đạo văn ở production
            Assert.Equal("SmtpEmailSender", s.GetRequiredService<IEmailSender>().GetType().Name);
            Assert.Equal("SystemClock", s.GetRequiredService<IClock>().GetType().Name);
        }

        // Dữ liệu: danh mục + tài khoản + lịch học kỳ mẫu, rồi bộ demo – bộ demo chạy lô xét giao và xét bảo vệ qua service
        // thật và DỪNG nếu lô có hồ sơ không được xét ngoài ca thiết kế (nguyên tắc «không bỏ qua im lặng»).
        await using (var scope = sp.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DevDataSeeder>().SeedAsync(Ct);
        }
        await using (var scope = sp.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(Ct);
        }

        // Chạy lại hai lô trực tiếp trên đợt demo HN: không có lỗi cấu hình; HOAN_BAO_VE (cần lịch học kỳ) có mặt.
        long dotId;
        await using (var scope = sp.CreateAsyncScope())
        {
            dotId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DotDATN
                .Where(x => x.MaDot == "DEMO-HK1-26-27-HCM").Select(x => x.Id).SingleAsync(Ct);
        }
        await using (var scope = sp.CreateAsyncScope())
        {
            var giao = await scope.ServiceProvider.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotId, null, ct: Ct);
            Assert.DoesNotContain(giao.Loi, l => MaLoiCauHinh.Contains(l.Code) || l.Message.Contains("cấu hình", StringComparison.OrdinalIgnoreCase));
        }
        await using (var scope = sp.CreateAsyncScope())
        {
            var baoVe = await scope.ServiceProvider.GetRequiredService<IXetBaoVeBatchRunner>().ChayAsync(dotId, null, ct: Ct);
            Assert.DoesNotContain(baoVe.Loi, l => MaLoiCauHinh.Contains(l.Code) || l.Message.Contains("cấu hình", StringComparison.OrdinalIgnoreCase));
            Assert.Equal(baoVe.TongSo, baoVe.KetQua.Count + baoVe.Loi.Count);
        }
        await using (var scope = sp.CreateAsyncScope())
        {
            var soHoan = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
                .CountAsync(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.HOAN_BAO_VE, Ct);
            Assert.Equal(2, soHoan);
        }
    }

    /// <summary>Chỉ đổi môi trường thành Production và thêm connection string (+ bí mật JWT nếu truyền).</summary>
    private sealed class CauHinhThatFactory(string connectionString, string? khoaKyBiMat, Dictionary<string, string>? smtp = null)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Upm", connectionString);
            // Bí mật: nguồn thật ở production là biến môi trường Jwt__SigningKey (docker-compose.prod.yml, TRIEN-KHAI.md).
            if (khoaKyBiMat is not null) builder.UseSetting("Jwt:SigningKey", khoaKyBiMat);
            // SMTP của trường: nguồn thật là biến môi trường Smtp__Host/… (bắt buộc ở production từ v1.0.1).
            foreach (var (k, v) in smtp ?? []) builder.UseSetting(k, v);
        }
    }
}
