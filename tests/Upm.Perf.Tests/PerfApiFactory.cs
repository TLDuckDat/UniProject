using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.MsSql;
using Upm.Application.TienDo;
using Upm.Application.XacThuc;
using Upm.Infrastructure.Persistence.Seed;

namespace Upm.Perf.Tests;

/// <summary>API thật trên SQL Server trong container, DB riêng cho đo hiệu năng (không dùng chung với test tích hợp).</summary>
public sealed class PerfApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU17-ubuntu-22.04";
    public const string JwtSigningKey = "upm-perf-test-signing-key-0123456789-abcdef-xyz";

    private readonly MsSqlContainer _sql = new MsSqlBuilder(SqlServerImage).Build();
    private string _connectionString = string.Empty;

    public string TepThuMuc { get; } = Path.Combine(Path.GetTempPath(), "upm-perf-tep-" + Guid.NewGuid().ToString("N"));

    public async ValueTask InitializeAsync()
    {
        await _sql.StartAsync();
        _connectionString = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "UpmPerf",
            TrustServerCertificate = true,
        }.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Upm", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Swagger:Enabled", "false");
        builder.UseSetting("Jwt:SigningKey", JwtSigningKey);
        builder.UseSetting("Jwt:RefreshCookieSecure", "false");
        builder.UseSetting("Files:Root", TepThuMuc);
        builder.UseSetting("Quyen:DaoVanTuDong", "false");
        builder.UseSetting("LichHocKy:NgayKetThuc:2026.2", "2027-02-15");
        // Đếm truy vấn SQL theo hồ sơ (chẩn đoán): ghi mỗi lệnh vào logs/ khi UPM_PERF_SQL_LOG=1.
        if (Environment.GetEnvironmentVariable("UPM_PERF_SQL_LOG") == "1")
            builder.UseSetting("Serilog:MinimumLevel:Override:Microsoft.EntityFrameworkCore.Database.Command", "Information");
        builder.ConfigureTestServices(services =>
        {
            // Không gửi thư thật khi đo; thư không ảnh hưởng số đo.
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(new NoOpEmailSender()));
        });
    }

    /// <summary>Nạp dữ liệu mẫu (đơn vị, CTDT, học phần, tài khoản dev).</summary>
    public async Task SeedDevAsync(CancellationToken ct)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DevDataSeeder>().SeedAsync(ct);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }

    private sealed class NoOpEmailSender : IEmailSender
    {
        public Task GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken ct = default) => Task.CompletedTask;
    }
}

/// <summary>
/// Đăng nhập tự động lại khi access token sắp hết hạn (15 phút). Một lượt import điểm + xác nhận kéo dài hơn
/// thời gian sống của token, nên không thể dùng một token cho cả kịch bản đo.
/// </summary>
public sealed class TuDongDangNhapHandler(PerfApiFactory factory, string tenDangNhap) : DelegatingHandler
{
    private string? _token;
    private DateTimeOffset _hetHan = DateTimeOffset.MinValue;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (_token is null || DateTimeOffset.UtcNow > _hetHan.AddMinutes(-2))
        {
            await DangNhapLaiAsync(ct);
        }
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
        return await base.SendAsync(request, ct);
    }

    private async Task DangNhapLaiAsync(CancellationToken ct)
    {
        // Client riêng, không đi qua handler này (tránh vòng lặp).
        using var client = factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/v1/auth/login", new DangNhapRequest(tenDangNhap, DevDataSeeder.MatKhauDev), ct);
        res.EnsureSuccessStatusCode();
        var token = (await res.Content.ReadFromJsonAsync<TokenResponse>(ct))!;
        _token = token.AccessToken;
        _hetHan = token.HetHanLuc;
    }
}

/// <summary>Client đã đăng nhập (Bearer tự làm mới). Timeout dài: import 65.000 dòng điểm mất nhiều phút.</summary>
public static class PerfClient
{
    public static Task<HttpClient> DangNhapAsync(PerfApiFactory factory, string tenDangNhap, CancellationToken ct)
    {
        var client = factory.CreateDefaultClient(new TuDongDangNhapHandler(factory, tenDangNhap));
        client.Timeout = TimeSpan.FromMinutes(30);
        return Task.FromResult(client);
    }
}
