using System.Net;
using ClosedXML.Excel;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;

namespace Upm.Api.IntegrationTests.Excel;

/// <summary>
/// Phần 13.2 · Xuất .xlsx danh sách đẩy xét tốt nghiệp: PĐT xuất được trong phạm vi đợt; giảng viên không xuất được;
/// PĐT cơ sở khác không thấy đợt (422 UPM_DOT_NOT_FOUND). Chỉ xuất, không đổi trạng thái hồ sơ.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class XetTotNghiepExcelTests(UpmApiFactory factory)
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PDT_xuat_danh_sach_day_xet_thanh_xlsx_co_tieu_de_cot_dieu_kien()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);

        var res = await c.Pdt.GetAsync($"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep/xlsx", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(KieuXlsx, res.Content.Headers.ContentType?.MediaType);
        Assert.Contains($"xet-tot-nghiep-", res.Content.Headers.ContentDisposition?.FileName ?? string.Empty);

        var bytes = await res.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal((byte)'P', bytes[0]); // .xlsx là gói zip (PK)
        Assert.Equal((byte)'K', bytes[1]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheet("Đẩy xét tốt nghiệp");
        Assert.Equal("MSSV", ws.Cell(1, 2).GetString());
        Assert.Equal("Đủ điều kiện đẩy xét", ws.Cell(1, 7).GetString());
        Assert.Equal("Cảnh báo (G03)", ws.Cell(1, 12).GetString());
    }

    [Fact]
    public async Task Giang_vien_khong_xuat_duoc_va_PDT_co_so_khac_khong_thay_dot()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var url = $"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep/xlsx";

        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv001")).GetAsync(url, Ct)).StatusCode);
        await LichBaoVeTests.AssertLoiAsync(await (await lt.Login("pdt.phu")).GetAsync(url, Ct), "UPM_DOT_NOT_FOUND");
    }
}
