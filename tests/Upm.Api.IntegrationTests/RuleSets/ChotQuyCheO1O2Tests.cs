using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.RuleSets;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.RuleSets;

/// <summary>
/// O1, O2 đã chốt (23/11/2026, QĐ 2006/QĐ-ĐHGTVT): trọng số 0,4/0,6 cố định ở RuleSet UTC-2021, Bộ môn không đổi được;
/// mọi khóa áp UTC-2021, RuleSet UTC-2026 bị vô hiệu (không gán được cho khóa nào).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class ChotQuyCheO1O2Tests(UpmApiFactory factory)
{
    private const long Utc2021Id = 1; // = ReferenceData.RuleSetUtc2021Id (internal)
    private const long Utc2026Id = 2; // = ReferenceData.RuleSetUtc2026Id

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task O1_Bo_mon_khong_the_doi_trong_so_qua_API()
    {
        var (client, _, _) = await factory.DangNhapAsync("admin", Ct);
        long boMonId;
        await using (var scope = factory.CreateScope())
        {
            boMonId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().BoMon.Select(x => x.Id).FirstAsync(Ct);
        }

        // Gửi kèm trọng số (30/70) → 400, không lặng lẽ bỏ qua.
        var res = await client.PutAsJsonAsync("/api/v1/rule-set/tham-so-bo-mon", new
        {
            boMonId,
            ruleSetId = Utc2021Id,
            trongSoQT = 0.30m,
            trongSoHD = 0.70m,
            tachDiemKhac = false,
            soNgaySuaGapToiDa = 3,
            dungHanKhiNghiTamThoi = true,
        }, Ct);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        // Tham số Bộ môn không còn trường trọng số; trọng số toàn trường ở RuleSet UTC-2021 = 0,40 (HĐ = 0,60).
        var bm = await client.GetStringAsync($"/api/v1/rule-set/{Utc2021Id}/tham-so-bo-mon", Ct);
        Assert.DoesNotContain("trongSo", bm, StringComparison.OrdinalIgnoreCase);
        var rs = await client.GetFromJsonAsync<RuleSetItem>($"/api/v1/rule-set/{Utc2021Id}", Ct);
        Assert.Equal(0.40m, rs!.TrongSoQT);
    }

    [Fact]
    public async Task O2_RuleSet_UTC_2026_da_vo_hieu_khong_gan_duoc_khoa_hoc()
    {
        var (client, _, _) = await factory.DangNhapAsync("admin", Ct);

        var rs = await client.GetFromJsonAsync<RuleSetItem>($"/api/v1/rule-set/{Utc2026Id}", Ct);
        Assert.True(rs!.DaVoHieu);
        Assert.Empty((await client.GetFromJsonAsync<List<RuleSetKhoaHocRequest>>(
            $"/api/v1/rule-set/{Utc2026Id}/khoa-hoc", Ct))!);

        var res = await client.PutAsJsonAsync($"/api/v1/rule-set/{Utc2026Id}/khoa-hoc",
            new[] { new RuleSetKhoaHocRequest(Utc2026Id, 90, null) }, Ct);
        Assert.False(res.IsSuccessStatusCode);
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(Ct));
        Assert.Equal("UPM_RULESET_DA_VO_HIEU", doc.RootElement.GetProperty("code").GetString());
    }
}
