using System.Net;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;

namespace Upm.Api.IntegrationTests.PhanQuyen;

/// <summary>
/// Phần 13.7 · Ma trận quyền các endpoint của phần 13 (PĐT, Trưởng BM, GVHD, SV). Theo PHAN-QUYEN.md: các thao tác
/// quản lý đợt, quyết định, hộp đơn và hồ sơ liêm chính chỉ dành cho Phòng ĐT (Dot.QuanLy); ngoài quyền trả 403.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class MaTranQuyenPhan13Tests(UpmApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("pdt.hn", HttpStatusCode.OK)]
    [InlineData("tbm.cau.hn", HttpStatusCode.Forbidden)]
    [InlineData("gv001", HttpStatusCode.Forbidden)]
    [InlineData("sv.65hn005", HttpStatusCode.Forbidden)]
    public async Task Quyet_dinh_danh_sach_chi_PDT_xem(string tk, HttpStatusCode mong)
    {
        var lt = new LichBaoVeTests(factory);
        Assert.Equal(mong, (await (await lt.Login(tk)).GetAsync("/api/v1/quyet-dinh", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("pdt.hn", HttpStatusCode.OK)]
    [InlineData("tbm.cau.hn", HttpStatusCode.Forbidden)]
    [InlineData("gv001", HttpStatusCode.Forbidden)]
    [InlineData("sv.65hn005", HttpStatusCode.Forbidden)]
    public async Task Hop_lien_chinh_danh_sach_chi_PDT_xem(string tk, HttpStatusCode mong)
    {
        var lt = new LichBaoVeTests(factory);
        Assert.Equal(mong, (await (await lt.Login(tk)).GetAsync("/api/v1/liem-chinh", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("pdt.hn", HttpStatusCode.OK)]
    [InlineData("tbm.cau.hn", HttpStatusCode.OK)]
    [InlineData("gv001", HttpStatusCode.OK)]
    [InlineData("sv.65hn005", HttpStatusCode.Forbidden)]
    public async Task Hop_don_cho_xu_ly_theo_buoc_PDT_BM_GV_xem_duoc_SV_khong(string tk, HttpStatusCode mong)
    {
        var lt = new LichBaoVeTests(factory);
        Assert.Equal(mong, (await (await lt.Login(tk)).GetAsync("/api/v1/don-tu/cho-xu-ly", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("pdt.hn", HttpStatusCode.OK)]
    [InlineData("tbm.cau.hn", HttpStatusCode.Forbidden)]
    [InlineData("gv001", HttpStatusCode.Forbidden)]
    [InlineData("sv.65hn005", HttpStatusCode.Forbidden)]
    public async Task Xet_tot_nghiep_va_bang_xlsx_chi_PDT(string tk, HttpStatusCode mong)
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var client = await lt.Login(tk);
        Assert.Equal(mong, (await client.GetAsync($"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep", Ct)).StatusCode);
        Assert.Equal(mong, (await client.GetAsync($"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep/xlsx", Ct)).StatusCode);
    }

    [Theory]
    [InlineData("tbm.cau.hn")]
    [InlineData("gv001")]
    public async Task Mo_hau_kiem_va_ghi_nhan_liem_chinh_khong_dung_cho_BM_va_GV(string tk)
    {
        var lt = new LichBaoVeTests(factory);
        var client = await lt.Login(tk);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsync("/api/v1/svtrongdot/1/mo-hau-kiem", new StringContent("{\"lyDo\":\"x\"}", System.Text.Encoding.UTF8, "application/json"), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await client.PostAsync("/api/v1/liem-chinh/1/ghi-nhan", new StringContent("{\"noiDung\":\"x\"}", System.Text.Encoding.UTF8, "application/json"), Ct)).StatusCode);
    }
}
