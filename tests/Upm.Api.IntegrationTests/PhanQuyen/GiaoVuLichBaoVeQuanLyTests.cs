using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Common;
using Upm.Application.Workflow;

namespace Upm.Api.IntegrationTests.PhanQuyen;

/// <summary>
/// Quyền hẹp <c>LichBaoVe.QuanLy</c> của Giáo vụ (docs/PHAN-QUYEN.md): vào đợt trong phạm vi (danh sách, chi tiết) để làm
/// lịch bảo vệ – xem hội đồng – quản lý phòng của cơ sở. KHÔNG có Dot.QuanLy: mọi thao tác khác của đợt trả 403;
/// đợt và phòng của cơ sở khác không truy cập được.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class GiaoVuLichBaoVeQuanLyTests(UpmApiFactory factory)
{

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Giao_vu_vao_duoc_dot_trong_pham_vi_va_lich_hoi_dong_phong()
    {
        var HCM = await CoSoPhuKiemThu.IdAsync(factory, Ct); // cơ sở KHÁC = cơ sở phụ chỉ có trong test
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var gv = c.GiaoVu;

        // Tìm theo mã đợt: CSDL test dùng chung có hơn 100 đợt, một trang không chắc chứa đợt của test này.
        var maDot = (await lt.Doc<DotDATNItem>(await gv.GetAsync($"/api/v1/dot-datn/{c.DotId}", Ct))).MaDot;
        var ds = await lt.Doc<PagedResult<DotDATNItem>>(await gv.GetAsync($"/api/v1/dot-datn?q={Uri.EscapeDataString(maDot)}&pageSize=100", Ct));
        Assert.Contains(ds.Items, x => x.Id == c.DotId);
        var trang = await lt.Doc<PagedResult<DotDATNItem>>(await gv.GetAsync("/api/v1/dot-datn?pageSize=100", Ct));
        Assert.All(trang.Items, x => Assert.NotEqual(HCM, x.CoSoId));
        Assert.Equal(c.DotId, (await lt.Doc<DotDATNItem>(await gv.GetAsync($"/api/v1/dot-datn/{c.DotId}", Ct))).Id);

        Assert.Equal(HttpStatusCode.OK, (await gv.GetAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gv.GetAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gv.GetAsync($"/api/v1/dot-datn/{c.DotId}/ca-bao-ve", Ct)).StatusCode);
        // Đầu vào xếp lịch: SV DUOC_BAO_VE (chỉ mã, họ tên) – thay cho danh sách hồ sơ đầy đủ của đợt (vẫn 403).
        var choXep = await lt.Doc<List<Upm.Application.HoiDongBaoVe.SVChoXepLichItem>>(
            await gv.GetAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/sinh-vien-cho-xep", Ct));
        Assert.Equal(c.SVIds.Order(), choXep.Select(x => x.Id).Order());
        var tenPhong = $"GV-{Guid.NewGuid():N}"[..12];
        var tao = await gv.PostAsJsonAsync("/api/v1/phong-bao-ve",
            new { coSoId = 2L, tenPhong, sucChua = 40, conSuDung = true }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, tao.StatusCode);
        // Phạm vi KHOA thấy phòng của cơ sở chứa khoa (trước đây danh sách rỗng → màn xếp lịch không có phòng).
        var phongs = await lt.Doc<List<Upm.Application.DanhMucPhong.PhongBaoVeItem>>(await gv.GetAsync("/api/v1/phong-bao-ve?coSoId=2", Ct));
        Assert.Contains(phongs, p => p.TenPhong == tenPhong);
        Assert.All(phongs, p => Assert.Equal(2L, p.CoSoId));
    }

    public static TheoryData<string, string> ThaoTacKhacCuaDot => new()
    {
        { "GET", "/api/v1/dot-datn/{id}/sinh-vien" },
        { "GET", "/api/v1/dot-datn/{id}/sinh-vien-ung-vien" },
        { "POST", "/api/v1/dot-datn/{id}/sinh-vien" },
        { "PUT", "/api/v1/dot-datn/{id}" },
        { "POST", "/api/v1/dot-datn/{id}/dong" },
        { "POST", "/api/v1/dot-datn" },
        { "GET", "/api/v1/dot-datn/{id}/quyet-dinh-giao" },
        { "POST", "/api/v1/dot-datn/{id}/quyet-dinh-giao" },
        { "POST", "/api/v1/dot-datn/{id}/xet-giao/chay" },
        { "POST", "/api/v1/dot-datn/{id}/xet-bao-ve" },
        { "GET", "/api/v1/dot-datn/{id}/khieu-nai" },
        { "POST", "/api/v1/dot-datn/{id}/hoi-dong" },
        { "GET", "/api/v1/dot-datn/{id}/ho-so-lam-lai" },
        { "GET", "/api/v1/dot-datn/{id}/xet-tot-nghiep" },
    };

    [Theory]
    [MemberData(nameof(ThaoTacKhacCuaDot))]
    public async Task Giao_vu_bi_chan_403_moi_thao_tac_khac_cua_dot(string method, string duongDan)
    {
        var lt = new LichBaoVeTests(factory);
        var gv = await lt.Login("giaovu.ct");
        var dotId = await DotHnAsync(lt);
        using var req = new HttpRequestMessage(new HttpMethod(method), duongDan.Replace("{id}", dotId.ToString(System.Globalization.CultureInfo.InvariantCulture)))
        {
            Content = method == "GET" ? null : JsonContent.Create(new { }),
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await gv.SendAsync(req, Ct)).StatusCode);
    }

    [Fact]
    public async Task Giao_vu_khong_thay_dot_va_phong_cua_co_so_khac()
    {
        var HCM = await CoSoPhuKiemThu.IdAsync(factory, Ct); // cơ sở KHÁC = cơ sở phụ chỉ có trong test
        var lt = new LichBaoVeTests(factory);
        var gv = await lt.Login("giaovu.ct");
        var pdtHcm = await lt.Login("pdt.phu");
        var batDau = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var dotHcm = await lt.Doc<DotDATNItem>(await pdtHcm.PostAsJsonAsync("/api/v1/dot-datn",
            new DotDATNRequest(HCM, $"GVH{Guid.NewGuid():N}"[..14], "Đợt HCM", "2026-2027", 1, batDau, 12, batDau.AddDays(84)), Json, Ct));

        var ds = await lt.Doc<PagedResult<DotDATNItem>>(await gv.GetAsync($"/api/v1/dot-datn?q={Uri.EscapeDataString(dotHcm.MaDot)}", Ct));
        Assert.DoesNotContain(ds.Items, x => x.Id == dotHcm.Id);
        Assert.False((await gv.GetAsync($"/api/v1/dot-datn/{dotHcm.Id}", Ct)).IsSuccessStatusCode);
        // Danh sách HĐ của đợt ngoài phạm vi: lỗi, hoặc rỗng (lọc phạm vi cơ sở) – không lộ HĐ của cơ sở khác.
        var hd = await gv.GetAsync($"/api/v1/dot-datn/{dotHcm.Id}/hoi-dong", Ct);
        if (hd.IsSuccessStatusCode) Assert.Equal("[]", (await hd.Content.ReadAsStringAsync(Ct)).Trim());
        var phong = await gv.PostAsJsonAsync("/api/v1/phong-bao-ve",
            new { coSoId = HCM, tenPhong = $"X-{Guid.NewGuid():N}"[..10], sucChua = 40, conSuDung = true }, Json, Ct);
        Assert.False(phong.IsSuccessStatusCode);
    }

    [Theory]
    [InlineData("tbm.cau")]
    [InlineData("gv001")]
    [InlineData("sv.6551019005")]
    public async Task Vai_tro_khong_co_quyen_van_bi_chan_danh_sach_dot_va_phong(string tk)
    {
        var lt = new LichBaoVeTests(factory);
        var client = await lt.Login(tk);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/dot-datn", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/phong-bao-ve?coSoId=2", Ct)).StatusCode);
    }

    private async Task<long> DotHnAsync(LichBaoVeTests lt)
    {
        var pdt = await lt.Login("pdt");
        var batDau = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        return (await lt.Doc<DotDATNItem>(await pdt.PostAsJsonAsync("/api/v1/dot-datn",
            new DotDATNRequest(2, $"GVN{Guid.NewGuid():N}"[..14], "Đợt CS", "2026-2027", 1, batDau, 12, batDau.AddDays(84)), Json, Ct))).Id;
    }
}
