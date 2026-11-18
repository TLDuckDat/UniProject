using System.Net;
using System.Net.Http.Json;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Common;
using Upm.Application.TraCuuSinhVien;
using Upm.Application.XacThuc;

namespace Upm.Api.IntegrationTests.XacThuc;

/// <summary>
/// Lọc dữ liệu theo phạm vi cơ sở → khoa (CLAUDE.md §5.7) qua GET /api/v1/sinh-vien.
/// Dữ liệu mẫu: HN-Công trình 12 SV, HN-Kinh tế 2, HCM-Công trình 2, HCM-Kinh tế 4 (tổng 20).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class PhamViTests(UpmApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GV_khoa_Cong_trinh_HN_khong_thay_SV_khoa_khac()
    {
        var ds = await DanhSachAsync("gv001");

        Assert.Equal(12, SoSVSeed(ds));
        Assert.All(ds.Items, sv =>
        {
            Assert.Equal("HN", sv.MaCoSo);
            Assert.Equal("Khoa Công trình (Hà Nội)", sv.TenKhoa);
        });
    }

    [Fact]
    public async Task GV_khoa_Kinh_te_HN_chi_thay_SV_khoa_minh()
    {
        var ds = await DanhSachAsync("gv003");

        Assert.Equal(2, SoSVSeed(ds));
        Assert.All(ds.Items, sv => Assert.Equal("Khoa Kinh tế vận tải (Hà Nội)", sv.TenKhoa));
    }

    [Fact]
    public async Task Phong_DT_co_so_HN_thay_moi_khoa_HN_khong_thay_HCM()
    {
        var ds = await DanhSachAsync("pdt.hn");

        Assert.Equal(14, SoSVSeed(ds));
        Assert.All(ds.Items, sv => Assert.Equal("HN", sv.MaCoSo));
    }

    [Fact]
    public async Task Quan_tri_toan_he_thong_thay_tat_ca()
    {
        Assert.Equal(20, SoSVSeed(await DanhSachAsync("admin")));
    }

    [Fact]
    public async Task Tai_khoan_2_co_so_chon_co_so_dang_lam_viec_qua_header()
    {
        var hcmId = await CoSoIdAsync("pdt.2coso", "HCM");

        Assert.Equal(20, SoSVSeed(await DanhSachAsync("pdt.2coso")));
        var ds = await DanhSachAsync("pdt.2coso", coSoId: hcmId);
        Assert.Equal(6, SoSVSeed(ds));
        Assert.All(ds.Items, sv => Assert.Equal("HCM", sv.MaCoSo));
    }

    [Fact]
    public async Task Header_co_so_ngoai_quyen_bi_bo_qua_khong_mo_rong_pham_vi()
    {
        var hcmId = await CoSoIdAsync("admin", "HCM");

        var ds = await DanhSachAsync("pdt.hn", coSoId: hcmId);

        Assert.Equal(14, SoSVSeed(ds));
        Assert.All(ds.Items, sv => Assert.Equal("HN", sv.MaCoSo));
    }

    [Theory]
    [InlineData("sv.65hn001")]
    [InlineData("thuvien.hn")]
    public async Task Vai_tro_khong_co_quyen_SinhVien_Xem_bi_403(string tenDangNhap)
    {
        var (client, _, _) = await factory.DangNhapAsync(tenDangNhap, Ct);

        var res = await client.GetAsync("/api/v1/sinh-vien", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>
    /// Số SV seed: không tính SV kiểm thử có mã T7… (tạo bởi test khác trong cùng database dùng chung, xem SinhVienMau),
    /// để kết quả không phụ thuộc thứ tự chạy các lớp test.
    /// </summary>
    // Chỉ đếm SV seed mẫu: bỏ SV kiểm thử (T7…) và SV của bộ demo (65HN1xx, 65HCM1xx; Seed:Demo).
    private static int SoSVSeed(PagedResult<SinhVienListItem> ds) => ds.Items.Count(x =>
        !x.MaSV.StartsWith("T7", StringComparison.Ordinal)
        && !x.MaSV.StartsWith("65HN1", StringComparison.Ordinal)
        && !x.MaSV.StartsWith("65HCM1", StringComparison.Ordinal));

    private async Task<PagedResult<SinhVienListItem>> DanhSachAsync(string tenDangNhap, long? coSoId = null)
    {
        var (client, _, _) = await factory.DangNhapAsync(tenDangNhap, Ct);
        if (coSoId is not null)
        {
            client.DefaultRequestHeaders.Add("X-CoSo-Id", coSoId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        return (await client.GetFromJsonAsync<PagedResult<SinhVienListItem>>("/api/v1/sinh-vien?pageSize=100", Ct))!;
    }

    private async Task<long> CoSoIdAsync(string tenDangNhap, string maCoSo)
    {
        var (_, token, _) = await factory.DangNhapAsync(tenDangNhap, Ct);
        return token.NguoiDung.CoSoDuocPhep.Single(c => c.MaCoSo == maCoSo).Id;
    }
}
