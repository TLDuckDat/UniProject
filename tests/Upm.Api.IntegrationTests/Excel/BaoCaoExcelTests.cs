using System.Net;
using ClosedXML.Excel;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;

namespace Upm.Api.IntegrationTests.Excel;

/// <summary>
/// Phần 14.3 · Báo cáo Excel theo đợt (xét giao, phân công, lịch bảo vệ, hoãn/làm lại): PĐT xuất được trong phạm vi;
/// giảng viên không xuất được; PĐT cơ sở khác không thấy đợt (422 UPM_DOT_NOT_FOUND).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class BaoCaoExcelTests(UpmApiFactory factory)
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("xet-giao")]
    [InlineData("phan-cong")]
    [InlineData("lich-bao-ve")]
    [InlineData("hoan-lam-lai")]
    public async Task PDT_xuat_bao_cao_thanh_xlsx_co_tieu_de_MSSV(string loai)
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);

        var res = await c.Pdt.GetAsync($"/api/v1/dot-datn/{c.DotId}/bao-cao/{loai}/xlsx", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(KieuXlsx, res.Content.Headers.ContentType?.MediaType);

        var bytes = await res.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal((byte)'P', bytes[0]); // .xlsx là gói zip (PK)
        Assert.Equal((byte)'K', bytes[1]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheets.First();
        Assert.Contains(ws.Row(1).CellsUsed(), x => x.GetString() == "MSSV" || x.GetString() == "Mã HĐ");
    }

    [Fact]
    public async Task Giang_vien_khong_xuat_bao_cao_va_PDT_co_so_khac_khong_thay_dot()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var url = $"/api/v1/dot-datn/{c.DotId}/bao-cao/phan-cong/xlsx";

        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv001")).GetAsync(url, Ct)).StatusCode);
        await LichBaoVeTests.AssertLoiAsync(await (await lt.Login("pdt.phu")).GetAsync(url, Ct), "UPM_DOT_NOT_FOUND");
    }
}
