using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.IntegrationTests.TienDo;

/// <summary>
/// Gửi lại email lỗi (P4): thông báo T14 gửi lỗi → thư chờ; job 15 phút gửi lại khi SMTP khôi phục;
/// SMTP lỗi liên tục → dừng sau 5 lần thử, ghi lỗi cuối.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class EmailChoRetryTests(UpmApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Email_loi_duoc_gui_lai_khi_SMTP_khoi_phuc()
    {
        var hoSo = await DuaT14Async();
        factory.Email.ThatBai = true;
        try
        {
            await ChuyenQuaHanAsync();
            var lich = await LichT14Async(hoSo);
            Assert.False(lich.DaGui);
            Assert.Equal(1, lich.SoLanThu);
            Assert.False(string.IsNullOrWhiteSpace(lich.LoiCuoi));

            factory.Email.ThatBai = false;
            await ChayJobGuiLaiAsync();
        }
        finally
        {
            factory.Email.ThatBai = false;
        }

        var sau = await LichT14Async(hoSo);
        await using (var chan = factory.CreateScope())
        {
            var cho = await chan.ServiceProvider.GetRequiredService<UpmDbContext>().EmailCho.AsNoTracking().Where(x => x.LichNhacViecId == sau.Id).Select(x => new { x.DiaChi, x.DaGui, x.SoLanThu, x.LoiCuoi }).ToListAsync(Ct);
            Assert.True(sau.DaGui, $"lich {sau.Id} sol={sau.SoLanThu} loi={sau.LoiCuoi}; thu: {string.Join(" / ", cho.Select(c => $"{c.DiaChi}:{c.DaGui}:{c.SoLanThu}:{c.LoiCuoi}"))}");
        }
        Assert.Contains(factory.Email.DaGui, x => x.Subject.Contains("Quá hạn hoãn"));
    }

    [Fact]
    public async Task Email_loi_thu_toi_da_5_lan_roi_dung_va_giu_loi_cuoi()
    {
        var hoSo = await DuaT14Async();
        factory.Email.ThatBai = true;
        try
        {
            await ChuyenQuaHanAsync();
            for (var i = 0; i < 8; i++) await ChayJobGuiLaiAsync();

            var lich = await LichT14Async(hoSo);
            Assert.Equal(EmailChoService.SoLanGuiToiDa, lich.SoLanThu);
            Assert.False(lich.DaGui);
            Assert.Contains("SMTP giả lập", lich.LoiCuoi);
        }
        finally
        {
            factory.Email.ThatBai = false;
        }
    }

    /// <summary>Hồ sơ HOAN_BAO_VE đã quá hạn hoãn, SV có email (để có thư chờ).</summary>
    private async Task<long> DuaT14Async()
    {
        var kb = new XetBaoVeTests(factory);
        var (dotId, hoSo) = await kb.DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await kb.ChayXetBaoVeAsync(dotId);
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var hs = await db.SVTrongDot.SingleAsync(x => x.Id == hoSo, Ct);
        hs.NgayHanHoanBaoVe = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-1);
        var sv = await db.SinhVien.SingleAsync(x => x.Id == hs.SinhVienId, Ct);
        sv.Email = $"sv-{hoSo}@utc.test";
        await db.SaveChangesAsync(Ct);
        return hoSo;
    }

    private async Task ChuyenQuaHanAsync()
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IXetBaoVeBatchRunner>().ChuyenQuaHanHoanAsync(factory.Clock.Today, Ct);
    }

    private async Task ChayJobGuiLaiAsync()
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<GuiLaiEmailHangfireJob>().ChayAsync(Ct);
    }

    private async Task<LichNhacViec> LichT14Async(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().LichNhacViec.AsNoTracking()
            .SingleAsync(x => x.SVTrongDotId == hoSoId && x.LoaiNhac == LoaiNhac.QuaHanHoanBaoVe, Ct);
    }
}
