using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Files;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.IntegrationTests.Files;

/// <summary>
/// Giới hạn tải tệp (Phần 15.4): một tham số dẫn xuất ra nginx/IIS/Kestrel/FormOptions; giới hạn theo loại
/// (quyển, tệp khác) trả đúng mã nghiệp vụ; vượt giới hạn truyền tải trả 413 ProblemDetails tiếng Việt.
/// Factory test đặt trần 4 MB, quyển 3 MB, tệp khác 1 MB (xem <see cref="UpmApiFactory"/>).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class GioiHanTaiLenTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ================================================================= Dẫn xuất từ một tham số

    [Fact]
    public void P26_Mot_tham_so_cho_ra_truyen_tai_110_MB_va_lam_tron_len_cho_nginx()
    {
        Assert.Equal(115_343_360L, GioiHanTaiLen.TranByte(100)); // 100 MB + 10% dư multipart
        Assert.Equal(110, GioiHanTaiLen.TranMB(100));
        Assert.Equal(2, GioiHanTaiLen.TranMB(1)); // 1,1 MB làm tròn lên thành 2 MB cho nginx
        foreach (var mb in new[] { 1, 4, 9, 10, 11, 99, 100, 1024 })
        {
            // nginx (MB nguyên) luôn đủ cho giới hạn byte của Kestrel/IIS/FormOptions.
            Assert.True(GioiHanTaiLen.TranMB(mb) * GioiHanTaiLen.MotMB >= GioiHanTaiLen.TranByte(mb), $"mb={mb}");
        }
    }

    [Fact]
    public void P26_Mac_dinh_quyen_100_MB_va_tep_khac_20_MB_con_trần_100_MB()
    {
        var macDinh = new TepOptions();
        Assert.Equal(100, macDinh.GioiHanToiDaMB);
        Assert.Equal(100, macDinh.GioiHan(LoaiTepTaiLen.QuyenDATN).MB);
        Assert.Equal(GioiHanTaiLen.MaQuyenQuaGioiHan, macDinh.GioiHan(LoaiTepTaiLen.QuyenDATN).MaLoi);
        Assert.Equal(20, macDinh.GioiHan(LoaiTepTaiLen.TaiLieuKhac).MB);
        Assert.Equal(GioiHanTaiLen.MaTepQuaGioiHan, macDinh.GioiHan(LoaiTepTaiLen.TaiLieuKhac).MaLoi);
        Assert.Empty(macDinh.LoiCauHinhGioiHan());
    }

    [Fact]
    public void P26_Cau_hinh_gioi_han_theo_loai_vuot_tran_bi_loi_khi_khoi_dong()
    {
        var quaTran = new TepOptions { GioiHanToiDaMB = 50, GioiHanQuyenMB = 60, GioiHanTaiLieuKhacMB = 20 };
        Assert.Contains(quaTran.LoiCauHinhGioiHan(), x => x.Contains("GioiHanQuyenMB"));

        var khongHopLe = new TepOptions { GioiHanToiDaMB = 0, GioiHanQuyenMB = 0, GioiHanTaiLieuKhacMB = 0 };
        Assert.Contains(khongHopLe.LoiCauHinhGioiHan(), x => x.Contains("GioiHanToiDaMB"));

        var validator = new TepOptionsValidator();
        Assert.True(validator.Validate(null, new TepOptions()).Succeeded);
        Assert.True(validator.Validate(null, quaTran).Failed);
    }

    [Fact]
    public async Task P26_Gioi_han_tai_len_tra_ve_cau_hinh_hien_hanh_cho_FE()
    {
        var (sv, _, _) = await factory.DangNhapAsync("sv.65hn001", Ct);
        var item = await sv.GetFromJsonAsync<GioiHanTaiLenItem>("/api/v1/tep/gioi-han", Json, Ct);
        Assert.Equal(new GioiHanTaiLenItem(4, 3, 1), item);
    }

    // ================================================================= Từ chối theo loại, đúng mã lỗi

    [Fact]
    public async Task P26_Tep_khac_vuot_gioi_han_loai_bi_tu_choi_voi_ma_UPM_TEP_QUA_GIOI_HAN()
    {
        var (pdt, _, _) = await factory.DangNhapAsync("pdt.hn", Ct);

        using var vuot = new MultipartFormDataContent();
        vuot.Add(new ByteArrayContent(PdfCo(1_500_000)), "File", "scan-qd.pdf"); // 1,5 MB > 1 MB (tệp khác)
        await AssertLoiAsync(await pdt.PostAsync("/api/v1/tep", vuot, Ct), HttpStatusCode.UnprocessableEntity,
            GioiHanTaiLen.MaTepQuaGioiHan, "vượt giới hạn 1 MB");

        using var trongGioiHan = new MultipartFormDataContent();
        trongGioiHan.Add(new ByteArrayContent(PdfCo(500_000)), "File", "scan-qd.pdf"); // 0,5 MB
        Assert.Equal(HttpStatusCode.OK, (await pdt.PostAsync("/api/v1/tep", trongGioiHan, Ct)).StatusCode);
    }

    [Fact]
    public async Task P26_Tep_vuot_tran_truyen_tai_bi_chan_413_voi_ma_UPM_TEP_VUOT_TRAN_GIOI_HAN_va_JSON()
    {
        var (pdt, _, _) = await factory.DangNhapAsync("pdt.hn", Ct);
        using var lon = new MultipartFormDataContent();
        lon.Add(new ByteArrayContent(PdfCo(5_000_000)), "File", "lon.pdf"); // 5 MB > truyền tải ≈ 4,4 MB

        var res = await pdt.PostAsync("/api/v1/tep", lon, Ct);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, res.StatusCode);
        Assert.StartsWith("application/problem+json", res.Content.Headers.ContentType?.ToString() ?? string.Empty);
        var doc = await res.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);
        Assert.Equal(GioiHanTaiLen.MaVuotTranGioiHan, doc.GetProperty("code").GetString());
        Assert.Contains("tải lên 5 MB", doc.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task P26_Form_vuot_tran_khong_co_Content_Length_van_bi_413_voi_cung_ma()
    {
        // Không có Content-Length (gửi chunked): middleware không thấy, lỗi đi qua ModelState của MVC → vẫn 413 cùng mã.
        var (pdt, _, _) = await factory.DangNhapAsync("pdt.hn", Ct);
        const string ranh = "upm-ranh-gioi-han";
        var than = new MemoryStream();
        var dau = Encoding.ASCII.GetBytes($"--{ranh}\r\nContent-Disposition: form-data; name=\"File\"; filename=\"lon.pdf\"\r\nContent-Type: application/pdf\r\n\r\n");
        than.Write(dau);
        than.Write(PdfCo(5_000_000));
        than.Write(Encoding.ASCII.GetBytes($"\r\n--{ranh}--\r\n"));
        than.Position = 0;
        var content = new StreamContent(than); // độ dài không biết → không gắn Content-Length
        content.Headers.ContentType = new MediaTypeHeaderValue("multipart/form-data") { Parameters = { new NameValueHeaderValue("boundary", ranh) } };

        var res = await pdt.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/api/v1/tep") { Content = content }, Ct);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, res.StatusCode);
        var doc = await res.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);
        Assert.Equal(GioiHanTaiLen.MaVuotTranGioiHan, doc.GetProperty("code").GetString());
    }

    [Fact]
    public async Task P26_Tep_trong_gioi_han_van_qua_kiem_quyen_SV_bi_403()
    {
        // Giới hạn kích thước không thay đổi phân quyền: tệp dùng chung chỉ Phòng ĐT (QuyetDinh.GhiNhan) tải được.
        var (sv, _, _) = await factory.DangNhapAsync("sv.65hn001", Ct);
        using var nho = new MultipartFormDataContent();
        nho.Add(new ByteArrayContent(PdfCo(200_000)), "File", "nho.pdf");
        Assert.Equal(HttpStatusCode.Forbidden, (await sv.PostAsync("/api/v1/tep", nho, Ct)).StatusCode);
    }

    // ================================================================= Helpers

    /// <summary>Tệp PDF giả có đúng <paramref name="dungLuong"/> byte (đầu là chữ ký %PDF).</summary>
    private static byte[] PdfCo(int dungLuong)
    {
        var bytes = new byte[dungLuong];
        Encoding.ASCII.GetBytes("%PDF-1.4\n").CopyTo(bytes, 0);
        return bytes;
    }

    private static async Task AssertLoiAsync(HttpResponseMessage res, HttpStatusCode status, string code, string chuaTrongDetail)
    {
        Assert.Equal(status, res.StatusCode);
        var doc = await res.Content.ReadFromJsonAsync<JsonElement>(Json, Ct);
        Assert.Equal(code, doc.GetProperty("code").GetString());
        Assert.Contains(chuaTrongDetail, doc.GetProperty("detail").GetString());
    }
}
