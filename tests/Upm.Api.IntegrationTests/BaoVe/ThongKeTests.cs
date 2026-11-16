using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.ThongKe;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>Phần 14.4 · Số liệu đợt khớp truy vấn đếm trực tiếp trên DB (14.1 dùng GROUP BY phía SQL).</summary>
[Collection(SharedApiFixture.Name)]
public sealed class ThongKeTests(UpmApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Thong_ke_dot_khop_truy_van_dem_truc_tiep_va_chi_PDT_xem()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 2);
        var url = $"/api/v1/dot-datn/{c.DotId}/thong-ke";

        var tk = await lt.Doc<ThongKeDotItem>(await c.Pdt.GetAsync(url, Ct));

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tong = await db.SVTrongDot.CountAsync(x => x.DotId == c.DotId, Ct);
        Assert.Equal(tong, tk.TongSinhVien);
        Assert.Equal(tong, tk.TheoTrangThai.Sum(x => x.SoLuong));
        Assert.Equal(tong, tk.TheoCoSo.Sum(x => x.SoLuong));
        Assert.Equal(await db.SVTrongDot.CountAsync(x => x.DotId == c.DotId && x.TrangThai == Upm.Domain.Enums.TrangThaiSVTrongDot.DUOC_BAO_VE, Ct),
            tk.TheoTrangThai.Single(x => x.Nhom == "DUOC_BAO_VE").SoLuong);
        Assert.Equal(await db.DiemDATN.CountAsync(x => x.SVTrongDot.DotId == c.DotId, Ct), tk.PhanBoDiemChu.Sum(x => x.SoLuong));

        // Giảng viên thường không có quyền xem số liệu đợt.
        var gv = await lt.Login("gv001");
        Assert.Equal(HttpStatusCode.Forbidden, (await gv.GetAsync(url, Ct)).StatusCode);
    }
}
