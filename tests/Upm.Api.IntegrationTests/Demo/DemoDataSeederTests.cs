using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Persistence.Seed.Demo;

namespace Upm.Api.IntegrationTests.Demo;

/// <summary>
/// Bộ dữ liệu demo (docs/DEMO.md): mỗi cơ sở một đợt, 20 SV, trạng thái đầu đợt đúng kịch bản, quyết định giao đã ban hành,
/// và chạy lại không nhân đôi dữ liệu.
/// <para>
/// Chạy trong fixture dùng chung (một factory, một CSDL): hai <c>UpmApiFactory</c> cùng tiến trình làm lẫn job Hangfire
/// (job của host này được host kia xử lý, «Không tìm thấy đợt để xét bảo vệ»).
/// </para>
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class DemoDataSeederTests(UpmApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Moi_co_so_co_mot_dot_demo_voi_trang_thai_dau_dot_dung_kich_ban()
    {
        await factory.SeedAsync(Ct);
        await SeedDemoAsync();

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();

        foreach (var ma in new[] { "HCM" }) // chỉ còn một cơ sở
        {
            var maDot = $"{DemoDataSeeder.MaDotGoc}-{ma}";
            var dot = await db.DotDATN.AsNoTracking().SingleAsync(x => x.MaDot == maDot, Ct);
            Assert.Equal(TrangThaiDot.Mo, dot.TrangThai);

            // Đợt HK2 mở để làm lại, cùng cơ sở, chưa có hồ sơ.
            var dotLamLai = await db.DotDATN.AsNoTracking().SingleAsync(x => x.MaDot == $"{DemoDataSeeder.MaDotLamLai}-{ma}", Ct);
            Assert.Equal(TrangThaiDot.Mo, dotLamLai.TrangThai);
            Assert.Equal(dot.CoSoId, dotLamLai.CoSoId);
            Assert.False(await db.SVTrongDot.AnyAsync(x => x.DotId == dotLamLai.Id, Ct));

            var trangThai = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dot.Id)
                .GroupBy(x => x.TrangThai).Select(g => new { g.Key, So = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.So, Ct);
            // Đầy đủ sau phase 2d (bản cuối, GVHD và Thư viện). Lý do từng nhánh: xem docs/DEMO.md.
            // K6 ✘ và K5 ✘ → HOAN_BAO_VE; K3 ✘ → PHAI_LAM_LAI; KHONG_DAT → PHAI_LAM_LAI (T20);
            // HĐ-A chốt: DAT (i11, i12, i14, i15, i17); i14 nộp bản cuối → CHO_BAN_CUOI; i15 đủ bản cuối → HOAN_TAT (T22);
            // HĐ-B chưa chốt → DUOC_BAO_VE; GVĐD chưa đọc → DA_NOP_QUYEN.
            var kyVong = new Dictionary<TrangThaiSVTrongDot, int>
            {
                [TrangThaiSVTrongDot.KHONG_DU_DK] = 2,
                [TrangThaiSVTrongDot.CHO_XET] = 1,
                [TrangThaiSVTrongDot.DA_GIAO] = 1,
                [TrangThaiSVTrongDot.DANG_THUC_HIEN] = 2,
                [TrangThaiSVTrongDot.YEU_CAU_CHINH_SUA] = 1,
                [TrangThaiSVTrongDot.HOAN_BAO_VE] = 2,
                [TrangThaiSVTrongDot.PHAI_LAM_LAI] = 2,
                [TrangThaiSVTrongDot.DUOC_BAO_VE] = 3,
                [TrangThaiSVTrongDot.DAT] = 3,
                [TrangThaiSVTrongDot.CHO_BAN_CUOI] = 1,
                [TrangThaiSVTrongDot.HOAN_TAT] = 1,
                [TrangThaiSVTrongDot.DA_NOP_QUYEN] = 1,
            };
            // Thông báo lỗi liệt kê đủ phân bố thực tế (không bị rút gọn như Assert.Equal trên dictionary).
            var thucTe = string.Join(", ", trangThai.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}"));
            Assert.True(kyVong.Count == trangThai.Count && kyVong.All(x => trangThai.GetValueOrDefault(x.Key) == x.Value),
                $"[{ma}] phân bố thực tế: {thucTe}");

            var qd = await db.QuyetDinh.AsNoTracking().SingleAsync(x => x.SoQuyetDinh == $"DEMO-QD-GIAO-{ma}-01", Ct);
            Assert.Equal(TrangThaiQuyetDinh.BanHanh, qd.TrangThai);
            Assert.True(qd.DaKhoaDuLieu);

            // Liêm chính (1 hồ sơ đang xử lý), hai đơn từ chờ xử lý, và một quyết định nháp.
            var svIds = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dot.Id).Select(x => x.Id).ToListAsync(Ct);
            Assert.Equal(1, await db.HoSoLiemChinh.AsNoTracking().CountAsync(x => svIds.Contains(x.SVTrongDotId)
                && x.TrangThai == TrangThaiLiemChinh.DangXuLy, Ct));
            Assert.Equal(2, await db.DonTu.AsNoTracking().CountAsync(x => svIds.Contains(x.SVTrongDotId)
                && x.TrangThai == TrangThaiDonTu.ChoXuLy, Ct));
            Assert.True(await db.QuyetDinh.AsNoTracking().AnyAsync(x => x.SoQuyetDinh == $"DEMO-NHAP-{ma}-01"
                && x.TrangThai == TrangThaiQuyetDinh.Nhap, Ct));
        }
    }

    [Fact]
    public async Task Chay_lai_khong_nhan_doi_du_lieu()
    {
        await factory.SeedAsync(Ct);
        await SeedDemoAsync();
        await SeedDemoAsync();

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(1, await db.DotDATN.CountAsync(x => x.MaDot.StartsWith(DemoDataSeeder.MaDotGoc), Ct)); // một cơ sở
        Assert.Equal(20, await db.SVTrongDot.CountAsync(x => x.Dot.MaDot.StartsWith(DemoDataSeeder.MaDotGoc), Ct));
    }

    private async Task SeedDemoAsync()
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync(Ct);
    }
}
