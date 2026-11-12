using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Files;
using Upm.Application.Workflow;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>11.6a: màn hình Phòng ĐT đọc K1–K6 từng SV, và tải tệp scan QĐ (chỉ người có QuyetDinh.GhiNhan).</summary>
[Collection(SharedApiFixture.Name)]
public sealed class XetBaoVeHoSoTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ho_so_xet_bao_ve_tra_K1_K6_va_GPA_snapshot_moi_nhat()
    {
        var kb = new XetBaoVeTests(factory);
        var (dotId, hoSo) = await kb.DuaDenDaNopQuyenAsync(gvhdDongY: true);
        await kb.ChayXetBaoVeAsync(dotId);

        var pdt = await kb.Login("pdt.hn");
        var res = await pdt.GetAsync($"/api/v1/dot-datn/{dotId}/xet-bao-ve/ho-so", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var ds = await res.Content.ReadFromJsonAsync<List<XetBaoVeHoSoItem>>(Json, Ct);
        var item = Assert.Single(ds!, x => x.SVTrongDotId == hoSo);

        Assert.Equal("DUOC_BAO_VE", item.KetLuan);
        Assert.Equal("DUOC_BAO_VE", item.TrangThai);
        Assert.Equal(true, item.K1);
        Assert.Equal(true, item.K5);
        Assert.Equal(true, item.K6);
        Assert.NotNull(item.GpaTichLuy);
    }

    [Fact]
    public async Task Tai_len_tep_scan_chi_nguoi_co_quyen_ghi_nhan_QD()
    {
        var kb = new XetBaoVeTests(factory);
        var pdt = await kb.Login("pdt.hn");
        var sv = await kb.Login("sv.65hn001");

        var res = await pdt.PostAsync("/api/v1/tep", MultipartPdf(), Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var ketQua = await res.Content.ReadFromJsonAsync<TepTaiLenKetQua>(Json, Ct);
        Assert.True(ketQua!.TepId > 0);

        Assert.Equal(HttpStatusCode.Forbidden, (await sv.PostAsync("/api/v1/tep", MultipartPdf(), Ct)).StatusCode);

        // Nội dung không khớp đuôi PDF → từ chối (magic bytes).
        using var gia = new MultipartFormDataContent();
        gia.Add(new ByteArrayContent("không phải pdf"u8.ToArray()), "File", "gia.pdf");
        Assert.False((await pdt.PostAsync("/api/v1/tep", gia, Ct)).IsSuccessStatusCode);
    }

    private static MultipartFormDataContent MultipartPdf()
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("%PDF-1.4 quyet dinh"u8.ToArray()), "File", "qd-thanh-lap.pdf");
        return form;
    }
}
