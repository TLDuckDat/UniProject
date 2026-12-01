using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Upm.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// Chạy migration EF khi cấu hình <c>Database:MigrateOnStartup = true</c> (dev/test).
    /// Phải chạy TRƯỚC khi Hangfire khởi động vì Hangfire cần database đã tồn tại để tạo schema.
    /// </summary>
    public static async Task MigrateDatabaseIfConfiguredAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();

        logger.LogInformation("Đang áp dụng migration cho cơ sở dữ liệu...");
        await db.Database.MigrateAsync(ct);
        logger.LogInformation("Đã áp dụng migration.");

        // Dữ liệu mẫu chỉ bật ở Development (appsettings.Development.json).
        if (configuration.GetValue<bool>("Database:SeedSampleData"))
        {
            await scope.ServiceProvider.GetRequiredService<Seed.DevDataSeeder>().SeedAsync(ct);
        }

        // Dữ liệu thực tế Bộ môn CNTT UTC2 (giảng viên + 264 sinh viên K63-K64-K65 + bảng điểm + tài khoản 123@UTC2).
        if (configuration.GetValue<bool>("Database:SeedUtc2CnttData"))
        {
            await scope.ServiceProvider.GetRequiredService<Seed.Utc2CnttDataSeeder>().SeedAsync(ct);
        }

        // Bộ dữ liệu demo (docs/DEMO.md): chỉ Development và chỉ khi Seed:Demo = true.
        if (configuration.GetValue<bool>("Seed:Demo"))
        {
            if (scope.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            {
                await scope.ServiceProvider.GetRequiredService<Seed.Demo.DemoDataSeeder>().SeedAsync(ct);
            }
            else
            {
                logger.LogWarning("Seed:Demo chỉ áp dụng ở môi trường Development; bỏ qua.");
            }
        }

        // Bộ demo trên dữ liệu thật UTC2 CNTT (docs/DEMO-CNTT.md): chỉ Development và chỉ khi Seed:DemoCntt = true.
        if (configuration.GetValue<bool>("Seed:DemoCntt"))
        {
            if (scope.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            {
                await scope.ServiceProvider.GetRequiredService<Seed.Demo.DemoCnttSeeder>().SeedAsync(ct);
                await scope.ServiceProvider.GetRequiredService<Seed.Demo.DemoCnttBoSungSeeder>().SeedAsync(ct);
            }
            else
            {
                logger.LogWarning("Seed:DemoCntt chỉ áp dụng ở môi trường Development; bỏ qua.");
            }
        }
    }
}