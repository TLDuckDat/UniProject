using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.DanhMuc;
using Upm.Application.Common;

namespace Upm.Api.IntegrationTests.DanhMuc;

/// <summary>
/// Tạo học phần mới rồi gắn vào CTĐT. Lỗi cũ: học phần chưa gắn CTĐT bị phạm vi lọc mất, nên POST lưu được nhưng trả 422
/// UPM_DANH_MUC_NOT_FOUND và không thấy trong danh sách để gắn.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class HocPhanTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Tao_hoc_phan_moi_chua_gan_CTDT_tra_201_hien_trong_danh_sach_va_gan_duoc()
    {
        var (client, _, _) = await factory.DangNhapAsync("admin", Ct);
        var ma = $"HPT{Random.Shared.Next(100000, 999999)}";

        var res = await client.PostAsJsonAsync("/api/v1/danh-muc/hoc-phan",
            new DanhMucRequest(ma, "Học phần kiểm thử", Loai: "Thuong", SoTinChi: 3, TinhDiem: true), Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var hp = (await res.Content.ReadFromJsonAsync<DanhMucItem>(Json, Ct))!;
        Assert.Equal(ma, hp.Ma);

        var ds = await client.GetFromJsonAsync<PagedResult<DanhMucItem>>($"/api/v1/danh-muc/hoc-phan?q={ma}", Json, Ct);
        Assert.Contains(ds!.Items, x => x.Id == hp.Id);

        // CTĐT RIÊNG của test: gắn vào CTĐT có sẵn sẽ làm mọi SV của CTĐT đó «nợ» học phần mới (ảnh hưởng test khác).
        var khoa = (await client.GetFromJsonAsync<PagedResult<DanhMucItem>>("/api/v1/danh-muc/khoa", Json, Ct))!.Items[0];
        var taoCtdt = await client.PostAsJsonAsync("/api/v1/danh-muc/chuong-trinh-dao-tao",
            new DanhMucRequest($"CT{ma}", "CTĐT kiểm thử học phần", ParentId: khoa.Id, Nganh: "Kiểm thử", He: "CuNhan",
                ChuongTrinh: "DaiTra", TongTCYeuCau: 120, TCDATN: 8, TCTTTN: 4), Json, Ct);
        Assert.Equal(HttpStatusCode.Created, taoCtdt.StatusCode);
        var ctdt = (await taoCtdt.Content.ReadFromJsonAsync<DanhMucItem>(Json, Ct))!;
        var gan = await client.PostAsJsonAsync("/api/v1/danh-muc/ctdt-hoc-phan",
            new DanhMucRequest(ma, "Học phần kiểm thử", ParentId: ctdt.Id, HocPhanId: hp.Id, HocKyKeHoach: 5), Json, Ct);
        Assert.Equal(HttpStatusCode.Created, gan.StatusCode);
    }

    [Fact]
    public async Task Hoc_phan_chi_dung_quyen_danh_muc_pdt_khong_tao_duoc()
    {
        var (client, _, _) = await factory.DangNhapAsync("pdt", Ct);
        var res = await client.PostAsJsonAsync("/api/v1/danh-muc/hoc-phan",
            new DanhMucRequest("HPX", "X", Loai: "Thuong", SoTinChi: 1), Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}
