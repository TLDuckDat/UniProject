using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.DanhMucPhong;

namespace Upm.Api.IntegrationTests.DanhMuc;

/// <summary>Danh mục phòng bảo vệ (P5): CRUD theo cơ sở, tên duy nhất trong cơ sở, ngừng sử dụng thay vì xóa.</summary>
[Collection(SharedApiFixture.Name)]
public sealed class PhongBaoVeTests(UpmApiFactory factory)
{
    private const long HN = 1;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Quan_tri_tao_loc_theo_co_so_va_chan_trung_ten()
    {
        await factory.SeedAsync(Ct);
        var admin = (await factory.DangNhapAsync("admin", Ct)).Client;
        var ten = $"P-{Guid.NewGuid():N}"[..12];

        var tao = await admin.PostAsJsonAsync("/api/v1/phong-bao-ve", new PhongBaoVeRequest(HN, ten, 30), Json, Ct);
        Assert.Equal(HttpStatusCode.OK, tao.StatusCode);
        var item = (await tao.Content.ReadFromJsonAsync<PhongBaoVeItem>(Json, Ct))!;

        var ds = (await admin.GetFromJsonAsync<List<PhongBaoVeItem>>($"/api/v1/phong-bao-ve?coSoId={HN}", Json, Ct))!;
        Assert.Contains(ds, x => x.Id == item.Id);
        Assert.All(ds, x => Assert.Equal(HN, x.CoSoId));

        var trung = await admin.PostAsJsonAsync("/api/v1/phong-bao-ve", new PhongBaoVeRequest(HN, ten, 10), Json, Ct);
        Assert.Contains("UPM_PHONG_TRUNG_TEN", await trung.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Ngung_su_dung_thay_vi_xoa_va_vai_tro_khac_bi_chan()
    {
        await factory.SeedAsync(Ct);
        var admin = (await factory.DangNhapAsync("admin", Ct)).Client;
        var tao = (await (await admin.PostAsJsonAsync("/api/v1/phong-bao-ve", new PhongBaoVeRequest(HN, $"Q-{Guid.NewGuid():N}"[..12], 20), Json, Ct))
            .Content.ReadFromJsonAsync<PhongBaoVeItem>(Json, Ct))!;

        var sua = await admin.PutAsJsonAsync($"/api/v1/phong-bao-ve/{tao.Id}",
            new PhongBaoVeRequest(HN, tao.TenPhong, 25, ConSuDung: false), Json, Ct);
        var da = (await sua.Content.ReadFromJsonAsync<PhongBaoVeItem>(Json, Ct))!;
        Assert.False(da.ConSuDung);
        Assert.Equal(25, da.SucChua);

        var pdt = (await factory.DangNhapAsync("pdt.hn", Ct)).Client;
        var cam = await pdt.GetAsync($"/api/v1/phong-bao-ve?coSoId={HN}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, cam.StatusCode);
    }
}
