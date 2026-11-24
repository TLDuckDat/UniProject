using System.Net;
using ClosedXML.Excel;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;

namespace Upm.Api.IntegrationTests.Excel;

/// <summary>
/// Phần 12.8 · Xuất Excel bảng điểm đợt: PĐT xuất được trong phạm vi cơ sở của đợt; giảng viên không xuất được;
/// PĐT cơ sở khác không thấy đợt (422 UPM_DOT_NOT_FOUND).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class BangDiemExcelTests(UpmApiFactory factory)
{
    private const string KieuXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PDT_xuat_bang_diem_dot_thanh_xlsx_co_tieu_de_va_dong_ho_so()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);

        var res = await c.Pdt.GetAsync($"/api/v1/dot-datn/{c.DotId}/bang-diem/xlsx", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(KieuXlsx, res.Content.Headers.ContentType?.MediaType);

        var bytes = await res.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal((byte)'P', bytes[0]); // .xlsx là gói zip (PK)
        Assert.Equal((byte)'K', bytes[1]);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        var ws = wb.Worksheet("Bảng điểm");
        Assert.Equal("MSSV", ws.Cell(1, 2).GetString());
        Assert.False(string.IsNullOrWhiteSpace(ws.Cell(2, 2).GetString()));
        Assert.True(ws.Cell(3, 2).IsEmpty(), "Chỉ có một hồ sơ trong đợt.");
    }

    [Fact]
    public async Task Giang_vien_khong_xuat_duoc_va_PDT_co_so_khac_khong_thay_dot()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var url = $"/api/v1/dot-datn/{c.DotId}/bang-diem/xlsx";

        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv001")).GetAsync(url, Ct)).StatusCode);
        await LichBaoVeTests.AssertLoiAsync(await (await lt.Login("pdt.phu")).GetAsync(url, Ct), "UPM_DOT_NOT_FOUND");
    }
}
