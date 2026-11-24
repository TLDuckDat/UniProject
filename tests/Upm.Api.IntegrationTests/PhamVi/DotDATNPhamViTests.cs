using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.Workflow;

namespace Upm.Api.IntegrationTests.PhamVi;

/// <summary>
/// Ma trận phạm vi cho DotDATN (cấp cơ sở): người có phạm vi CƠ SỞ hoặc KHOA của cơ sở HN thấy đợt HN;
/// người chỉ thuộc cơ sở HCM không thấy đợt HN.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class DotDATNPhamViTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Phong_dao_tao_cung_co_so_thay_dot_va_co_so_khac_khong_thay()
    {
        var pdtHn = await Login("pdt");
        var pdtHcm = await Login("pdt.phu");
        var dot = await TaoDotAsync(pdtHn);

        var thay = await pdtHn.GetAsync($"/api/v1/dot-datn/{dot.Id}", Ct);
        Assert.Equal(HttpStatusCode.OK, thay.StatusCode);

        var khong = await pdtHcm.GetAsync($"/api/v1/dot-datn/{dot.Id}", Ct);
        Assert.False(khong.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Lanh_dao_khoa_cung_co_so_thay_dot_qua_pham_vi_khoa()
    {
        var pdtHn = await Login("pdt");
        var ldk = await Login("ldk.ct"); // phạm vi KHOA CT thuộc cơ sở HN
        var dot = await TaoDotAsync(pdtHn);

        // Đường đi qua DotDATN scope: lãnh đạo khoa xem được HĐ của đợt thuộc cơ sở của khoa mình.
        var res = await ldk.GetAsync($"/api/v1/dot-datn/{dot.Id}/hoi-dong", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Dot_khong_ton_tai_hoac_ngoai_pham_vi_bi_chan()
    {
        var pdtHn = await Login("pdt");
        var ldk = await Login("ldk.ct");
        var dot = await TaoDotAsync(pdtHn);

        // Đợt không tồn tại (hoặc ngoài phạm vi) → không thấy, dù người gọi có phạm vi khoa.
        var res = await ldk.GetAsync($"/api/v1/dot-datn/{dot.Id + 999_999}/hoi-dong", Ct);
        Assert.False(res.IsSuccessStatusCode);
    }

    private async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private async Task<DotDATNItem> TaoDotAsync(HttpClient client)
    {
        var batDau = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-1);
        var req = new DotDATNRequest(CS, $"PV{Guid.NewGuid():N}"[..14], "Đợt phạm vi", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await client.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }
}
