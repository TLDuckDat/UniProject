using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.LichHocKyDaoTao;
using Upm.Application.Workflow;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.DanhMuc;

/// <summary>
/// Lịch học kỳ là DỮ LIỆU (bảng LichHocKy theo cơ sở, D01) thay cấu hình appsettings: CRUD của PĐT (quyền hẹp
/// LichHocKy.QuanLy, phạm vi cơ sở, AuditLog), và mở đợt bị chặn khi thiếu ngày kết thúc học kỳ liền kề.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class LichHocKyTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Năm học ngoài khoảng seed mẫu (2024–2028), mỗi lần chạy một năm riêng để không đụng test khác.</summary>
    private static int NamRieng() => 2100 + Random.Shared.Next(0, 800);

    [Fact]
    public async Task PDT_them_sua_xoa_lich_hoc_ky_co_audit_log()
    {
        var pdt = await Login("pdt");
        var nam = NamRieng();
        var namHoc = $"{nam}-{nam + 1}";

        var tao = await Doc<LichHocKyItem>(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, namHoc, 1, new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 1, 31)), Json, Ct));
        var ds = await Doc<List<LichHocKyItem>>(await pdt.GetAsync($"/api/v1/lich-hoc-ky?coSoId={CS}", Ct));
        Assert.Contains(ds, x => x.Id == tao.Id && x.NamHoc == namHoc && x.HocKy == 1);

        var sua = await Doc<LichHocKyItem>(await pdt.PutAsJsonAsync($"/api/v1/lich-hoc-ky/{tao.Id}",
            new LichHocKyRequest(CS, namHoc, 1, new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 2, 15)), Json, Ct));
        Assert.Equal(new DateOnly(nam + 1, 2, 15), sua.NgayKetThuc);

        Assert.Equal(HttpStatusCode.NoContent, (await pdt.DeleteAsync($"/api/v1/lich-hoc-ky/{tao.Id}", Ct)).StatusCode);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var audit = await db.AuditLog.AsNoTracking().Where(x => x.LoaiDoiTuong == "LichHocKy" && x.DoiTuongId == tao.Id)
            .Select(x => x.HanhDong.ToString()).ToListAsync(Ct);
        Assert.Equal(3, audit.Count); // thêm, sửa, xóa
    }

    [Fact]
    public async Task Lich_hoc_ky_kiem_tra_du_lieu_va_trung()
    {
        var pdt = await Login("pdt");
        var nam = NamRieng();
        await AssertLoiAsync(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, $"{nam}-{nam + 2}", 1, new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 1, 31)), Json, Ct),
            "UPM_LICH_HOC_KY_NAM_HOC_KHONG_HOP_LE");
        await AssertLoiAsync(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, $"{nam}-{nam + 1}", 4, new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 1, 31)), Json, Ct),
            "UPM_LICH_HOC_KY_HOC_KY_KHONG_HOP_LE");
        await AssertLoiAsync(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, $"{nam}-{nam + 1}", 1, new DateOnly(nam + 1, 1, 31), new DateOnly(nam, 9, 1)), Json, Ct),
            "UPM_LICH_HOC_KY_NGAY_KHONG_HOP_LE");
        // Seed mẫu đã có 2026-2027 HK1 cho HN.
        await AssertLoiAsync(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, "2026-2027", 1, new DateOnly(2026, 9, 1), new DateOnly(2027, 1, 31)), Json, Ct),
            "UPM_LICH_HOC_KY_TRUNG");
    }

    [Theory]
    [InlineData("gv001")]
    [InlineData("giaovu.ct")]
    [InlineData("ldk.ct")]
    [InlineData("sv.6551019005")]
    public async Task Ngoai_PDT_bi_chan_403(string tk)
    {
        var client = await Login(tk);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/lich-hoc-ky", Ct)).StatusCode);
        var nam = NamRieng();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, $"{nam}-{nam + 1}", 1, new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 1, 31)), Json, Ct)).StatusCode);
    }

    [Fact]
    public async Task PDT_HN_khong_them_duoc_lich_cua_co_so_HCM_va_khong_thay_lich_HCM()
    {
        var HCM = await CoSoPhuKiemThu.IdAsync(factory, Ct); // cơ sở KHÁC = cơ sở phụ chỉ có trong test
        var pdt = await Login("pdt");
        var nam = NamRieng();
        await AssertLoiAsync(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(HCM, $"{nam}-{nam + 1}", 1, new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 1, 31)), Json, Ct),
            "UPM_PERMISSION_DENIED");
        var ds = await Doc<List<LichHocKyItem>>(await pdt.GetAsync("/api/v1/lich-hoc-ky", Ct));
        Assert.NotEmpty(ds);
        Assert.All(ds, x => Assert.Equal(CS, x.CoSoId));
    }

    [Fact]
    public async Task Mo_dot_bi_chan_khi_thieu_ngay_ket_thuc_hoc_ky_lien_ke_roi_mo_duoc_sau_khi_nhap()
    {
        var pdt = await Login("pdt");
        var nam = NamRieng();
        var namHoc = $"{nam}-{nam + 1}";
        var batDau = new DateOnly(2026, 9, 7);
        DotDATNRequest Dot() => new(CS, $"LH{Guid.NewGuid():N}"[..14], "Đợt thử lịch HK", namHoc, 1, batDau, 12, batDau.AddDays(84));

        // HK1 của năm học → học kỳ liền kề là HK2 cùng năm học (D01): chưa có → chặn với mã rõ ràng.
        var res = await pdt.PostAsJsonAsync("/api/v1/dot-datn", Dot(), Json, Ct);
        await AssertLoiAsync(res, "UPM_DOT_THIEU_LICH_HOC_KY");
        Assert.Contains($"{nam}.2", JsonDocument.Parse(await res.Content.ReadAsStringAsync(Ct)).RootElement.GetProperty("detail").GetString());

        var hk2 = await Doc<LichHocKyItem>(await pdt.PostAsJsonAsync("/api/v1/lich-hoc-ky",
            new LichHocKyRequest(CS, namHoc, 2, new DateOnly(nam + 1, 2, 1), new DateOnly(nam + 1, 6, 30)), Json, Ct));
        var dot = await pdt.PostAsJsonAsync("/api/v1/dot-datn", Dot(), Json, Ct);
        Assert.Equal(HttpStatusCode.Created, dot.StatusCode);

        // Lịch đang là học kỳ liền kề của đợt mở → không xóa được.
        await AssertLoiAsync(await pdt.DeleteAsync($"/api/v1/lich-hoc-ky/{hk2.Id}", Ct), "UPM_LICH_HOC_KY_DANG_DUNG");
    }

    private async Task<HttpClient> Login(string tk) => (await factory.DangNhapAsync(tk, Ct)).Client;

    private static async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }

    private static async Task AssertLoiAsync(HttpResponseMessage res, string code)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        var mongDoi = Upm.Domain.Common.DomainException.LaLoiTuChoiQuyen(code) ? HttpStatusCode.Forbidden : HttpStatusCode.UnprocessableEntity;
        Assert.True(res.StatusCode == mongDoi, $"Mong đợi {(int)mongDoi} {code}, nhận {(int)res.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }
}
