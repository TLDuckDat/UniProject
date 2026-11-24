using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Common;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.Workflow;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.PhanQuyen;

/// <summary>
/// Lãnh đạo Khoa đề xuất Hội đồng bằng quyền hẹp <c>HoiDong.DeXuat</c> (không có Dot.QuanLy, LichBaoVe.QuanLy):
/// vào đợt trong phạm vi khoa, chỉ thao tác Hội đồng – tạo / sửa / thay thành viên khi còn NHÁP; không ghi nhận QĐ;
/// mọi thao tác khác của đợt 403 (docs/PHAN-QUYEN.md mục 1c).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class LanhDaoKhoaHoiDongTests(UpmApiFactory factory)
{

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LDK_vao_dot_trong_pham_vi_de_xuat_va_sua_hoi_dong_nhap_nhung_khong_duyet()
    {
        var HCM = await CoSoPhuKiemThu.IdAsync(factory, Ct); // cơ sở KHÁC = cơ sở phụ chỉ có trong test
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var ldk = c.Ldk;

        // Tìm theo mã đợt: CSDL test dùng chung có hơn 100 đợt, một trang không chắc chứa đợt của test này.
        var maDot = (await lt.Doc<DotDATNItem>(await ldk.GetAsync($"/api/v1/dot-datn/{c.DotId}", Ct))).MaDot;
        var ds = await lt.Doc<PagedResult<DotDATNItem>>(await ldk.GetAsync($"/api/v1/dot-datn?q={Uri.EscapeDataString(maDot)}&pageSize=100", Ct));
        Assert.Contains(ds.Items, x => x.Id == c.DotId);
        var trang = await lt.Doc<PagedResult<DotDATNItem>>(await ldk.GetAsync("/api/v1/dot-datn?pageSize=100", Ct));
        Assert.All(trang.Items, x => Assert.NotEqual(HCM, x.CoSoId));
        Assert.Equal(HttpStatusCode.OK, (await ldk.GetAsync($"/api/v1/dot-datn/{c.DotId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ldk.GetAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong", Ct)).StatusCode);

        // Danh mục để lập đề xuất: chỉ khoa và giảng viên; loại khác 403.
        Assert.Equal(HttpStatusCode.OK, (await ldk.GetAsync("/api/v1/danh-muc/khoa?pageSize=50", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ldk.GetAsync("/api/v1/danh-muc/giang-vien?pageSize=50", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ldk.GetAsync("/api/v1/danh-muc/coso", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ldk.GetAsync("/api/v1/danh-muc/phong-bao-ve", Ct)).StatusCode);

        // Tạo đề xuất (nháp), sửa mã/tên.
        var tv = await ThanhVienAsync(["GV001", "GV002", "GV003"]);
        var ma = $"LDK-{Guid.NewGuid():N}"[..12];
        var hd = await lt.Doc<HoiDongItem>(await ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            new HoiDongTaoRequest(c.KhoaId, ma, "Đề xuất của LĐK", HinhThucBaoVe.TrucTiep, null, tv), Json, Ct));
        Assert.Equal(TrangThaiHoiDong.Nhap, hd.TrangThai);
        var maMoi = $"LDK2-{Guid.NewGuid():N}"[..12];
        var sua = await lt.Doc<HoiDongItem>(await ldk.PutAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}",
            new HoiDongSuaRequest(maMoi, "Đề xuất đã sửa"), Json, Ct));
        Assert.Equal((maMoi, "Đề xuất đã sửa", TrangThaiHoiDong.Nhap), (sua.MaHD, sua.TenHD, sua.TrangThai));

        // Không duyệt: ghi nhận QĐ thành lập là của PĐT.
        var qdLdk = await ldk.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest($"QD-L-{Guid.NewGuid():N}"[..16], DateOnly.FromDateTime(DateTime.UtcNow), null, "HT"), Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, qdLdk.StatusCode);

        // Sau khi PĐT ghi nhận QĐ: đề xuất không còn sửa được.
        await lt.Doc<HoiDongItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest($"QD-P-{Guid.NewGuid():N}"[..16], DateOnly.FromDateTime(DateTime.UtcNow), null, "HT"), Json, Ct));
        var suaSauQd = await ldk.PutAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}", new HoiDongSuaRequest(maMoi, "Sửa sau QĐ"), Json, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, suaSauQd.StatusCode);
        Assert.Equal("UPM_HOI_DONG_DA_CO_QUYET_DINH",
            JsonDocument.Parse(await suaSauQd.Content.ReadAsStringAsync(Ct)).RootElement.GetProperty("code").GetString());
    }

    public static TheoryData<string, string> ThaoTacKhac => new()
    {
        { "GET", "/api/v1/dot-datn/{id}/sinh-vien" },
        { "POST", "/api/v1/dot-datn/{id}/sinh-vien" },
        { "PUT", "/api/v1/dot-datn/{id}" },
        { "POST", "/api/v1/dot-datn/{id}/dong" },
        { "POST", "/api/v1/dot-datn" },
        { "GET", "/api/v1/dot-datn/{id}/quyet-dinh-giao" },
        { "POST", "/api/v1/dot-datn/{id}/xet-giao/chay" },
        { "POST", "/api/v1/dot-datn/{id}/xet-bao-ve" },
        { "GET", "/api/v1/dot-datn/{id}/ho-so-lam-lai" },
        { "GET", "/api/v1/dot-datn/{id}/xet-tot-nghiep" },
        // Lịch bảo vệ – phòng là của Giáo vụ (LichBaoVe.Xep / LichBaoVe.QuanLy).
        { "POST", "/api/v1/dot-datn/{id}/lich-bao-ve" },
        { "GET", "/api/v1/dot-datn/{id}/lich-bao-ve/sinh-vien-cho-xep" },
        { "PUT", "/api/v1/dot-datn/{id}/ca-bao-ve" },
        { "GET", "/api/v1/phong-bao-ve?coSoId=2" },
        { "GET", "/api/v1/lich-hoc-ky" },
    };

    [Theory]
    [MemberData(nameof(ThaoTacKhac))]
    public async Task LDK_bi_chan_403_moi_thao_tac_khac_cua_dot(string method, string duongDan)
    {
        var lt = new LichBaoVeTests(factory);
        var ldk = await lt.Login("ldk.ct");
        var dotId = await DotHnAsync(lt);
        using var req = new HttpRequestMessage(new HttpMethod(method), duongDan.Replace("{id}", dotId.ToString(CultureInfo.InvariantCulture)))
        {
            Content = method == "GET" ? null : JsonContent.Create(new { }),
        };
        Assert.Equal(HttpStatusCode.Forbidden, (await ldk.SendAsync(req, Ct)).StatusCode);
    }

    [Fact]
    public async Task LDK_HN_khong_thay_dot_cua_co_so_HCM()
    {
        var HCM = await CoSoPhuKiemThu.IdAsync(factory, Ct); // cơ sở KHÁC = cơ sở phụ chỉ có trong test
        var lt = new LichBaoVeTests(factory);
        var ldk = await lt.Login("ldk.ct");
        var pdtHcm = await lt.Login("pdt.phu");
        var batDau = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        var dotHcm = await lt.Doc<DotDATNItem>(await pdtHcm.PostAsJsonAsync("/api/v1/dot-datn",
            new DotDATNRequest(HCM, $"LDH{Guid.NewGuid():N}"[..14], "Đợt HCM", "2026-2027", 1, batDau, 12, batDau.AddDays(84)), Json, Ct));
        var ds = await lt.Doc<PagedResult<DotDATNItem>>(await ldk.GetAsync($"/api/v1/dot-datn?q={Uri.EscapeDataString(dotHcm.MaDot)}", Ct));
        Assert.DoesNotContain(ds.Items, x => x.Id == dotHcm.Id);
        Assert.False((await ldk.GetAsync($"/api/v1/dot-datn/{dotHcm.Id}", Ct)).IsSuccessStatusCode);
    }

    private async Task<List<ThanhVienHoiDongRequest>> ThanhVienAsync(string[] maGV)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var ids = await db.GiangVien.Where(x => maGV.Contains(x.MaGV)).ToDictionaryAsync(x => x.MaGV, x => x.Id, Ct);
        return maGV.Select((m, i) => new ThanhVienHoiDongRequest(ids[m],
            i == 0 ? ChucDanhHoiDong.ChuTich : i == 1 ? ChucDanhHoiDong.ThuKy : ChucDanhHoiDong.UyVien)).ToList();
    }

    private async Task<long> DotHnAsync(LichBaoVeTests lt)
    {
        var pdt = await lt.Login("pdt");
        var batDau = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        return (await lt.Doc<DotDATNItem>(await pdt.PostAsJsonAsync("/api/v1/dot-datn",
            new DotDATNRequest(2, $"LDN{Guid.NewGuid():N}"[..14], "Đợt CS", "2026-2027", 1, batDau, 12, batDau.AddDays(84)), Json, Ct))).Id;
    }
}
