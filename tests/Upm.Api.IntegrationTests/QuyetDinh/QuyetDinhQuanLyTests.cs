using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Common;
using Upm.Application.QuyetDinhQuanLy;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.QuyetDinh;

/// <summary>
/// Phần 13.5 · P2.1c: quyết định là NHÁP (sửa tự do) cho đến khi BAN HÀNH (có số và bản scan; khi đó khóa dữ liệu).
/// Sau ban hành chỉ đổi qua quyết định điều chỉnh. Phạm vi theo cơ sở; giảng viên không truy cập.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class QuyetDinhQuanLyTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string SoMoi() => "QD-T" + Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task P21c_nhap_sua_duoc_roi_ban_hanh_can_so_va_scan_roi_khoa_va_chi_dieu_chinh_sau_do()
    {
        var lt = new LichBaoVeTests(factory);
        var pdt = await lt.Login("pdt.hn");
        var so = SoMoi();

        // Tạo nháp: chưa khóa dữ liệu.
        var nhap = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, so, new DateOnly(2026, 11, 18), LoaiQuyetDinh.GiaoDATN, "Hiệu trưởng", null, null), Json, Ct));
        Assert.Equal(TrangThaiQuyetDinh.Nhap, nhap.TrangThai);
        Assert.False(nhap.DaKhoaDuLieu);

        // Nháp sửa tự do.
        var suaSo = SoMoi();
        var sua = await lt.Doc<QuyetDinhItem>(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}",
            new QuyetDinhCapNhatRequest(suaSo, new DateOnly(2026, 11, 19), LoaiQuyetDinh.ThanhLapHD, "Phó Hiệu trưởng", "Đã sửa."), Json, Ct));
        Assert.Equal(suaSo, sua.SoQuyetDinh);
        Assert.Equal(LoaiQuyetDinh.ThanhLapHD, sua.LoaiQD);

        // Ban hành khi thiếu bản scan: bị chặn, vẫn là nháp.
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsync($"/api/v1/quyet-dinh/{nhap.Id}/ban-hanh", null, Ct), "UPM_QD_CHUA_DU_DE_BAN_HANH");

        // Gắn bản scan (tệp đã tải lên): khi còn là nháp thì được thay thế.
        var fileA = await TaoTepAsync("qd-a.pdf");
        var fileB = await TaoTepAsync("qd-b.pdf");
        await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/file-scan", new QuyetDinhGanFileRequest(fileA), Json, Ct);
        var thayScan = await lt.Doc<QuyetDinhItem>(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/file-scan", new QuyetDinhGanFileRequest(fileB), Json, Ct));
        Assert.Equal(fileB, thayScan.FileScanId);

        // Ban hành: khóa dữ liệu liên quan.
        var banHanh = await lt.Doc<QuyetDinhItem>(await pdt.PostAsync($"/api/v1/quyet-dinh/{nhap.Id}/ban-hanh", null, Ct));
        Assert.Equal(TrangThaiQuyetDinh.BanHanh, banHanh.TrangThai);
        Assert.True(banHanh.DaKhoaDuLieu);

        // Đã ban hành: không sửa, không gắn scan lại; chỉ điều chỉnh.
        await LichBaoVeTests.AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}",
            new QuyetDinhCapNhatRequest(SoMoi(), new DateOnly(2026, 11, 20), LoaiQuyetDinh.Khac, null, null), Json, Ct), "UPM_QD_DA_BAN_HANH");
        await LichBaoVeTests.AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/file-scan",
            new QuyetDinhGanFileRequest(fileA), Json, Ct), "UPM_QD_DA_BAN_HANH");
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsync($"/api/v1/quyet-dinh/{nhap.Id}/ban-hanh", null, Ct), "UPM_QD_DA_BAN_HANH");

        var dieuChinh = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/dieu-chinh",
            new QuyetDinhDieuChinhRequest(SoMoi(), new DateOnly(2026, 11, 21), "Hiệu trưởng", "Điều chỉnh ngày."), Json, Ct));
        Assert.Equal(LoaiQuyetDinh.DieuChinh, dieuChinh.LoaiQD);
        Assert.Equal(TrangThaiQuyetDinh.Nhap, dieuChinh.TrangThai);
        Assert.Equal(nhap.Id, dieuChinh.QuyetDinhGocId);
    }

    [Fact]
    public async Task Dieu_chinh_chi_lap_cho_quyet_dinh_da_ban_hanh()
    {
        var lt = new LichBaoVeTests(factory);
        var pdt = await lt.Login("pdt.hn");
        var nhap = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, SoMoi(), new DateOnly(2026, 11, 18), LoaiQuyetDinh.Khac, null, null, null), Json, Ct));
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/dieu-chinh",
            new QuyetDinhDieuChinhRequest(SoMoi(), new DateOnly(2026, 11, 21), null, null), Json, Ct), "UPM_QD_GOC_CHUA_BAN_HANH");
    }

    [Fact]
    public async Task So_quyet_dinh_trung_trong_co_so_bi_chan_va_PDT_co_so_khac_khong_tao_duoc()
    {
        var lt = new LichBaoVeTests(factory);
        var pdt = await lt.Login("pdt.hn");
        var so = SoMoi();
        Assert.Equal(HttpStatusCode.OK, (await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, so, new DateOnly(2026, 11, 18), LoaiQuyetDinh.Khac, null, null, null), Json, Ct)).StatusCode);

        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, so, new DateOnly(2026, 11, 18), LoaiQuyetDinh.Khac, null, null, null), Json, Ct), "UPM_QD_TRUNG_SO");

        var pdtHcm = await lt.Login("pdt.hcm");
        await LichBaoVeTests.AssertLoiAsync(await pdtHcm.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, SoMoi(), new DateOnly(2026, 11, 18), LoaiQuyetDinh.Khac, null, null, null), Json, Ct), "UPM_PERMISSION_DENIED");
    }

    [Fact]
    public async Task Giang_vien_khong_xem_duoc_quyet_dinh_va_file_khong_ton_tai_bi_chan()
    {
        var lt = new LichBaoVeTests(factory);
        var gv = await lt.Login("gv001");
        Assert.Equal(HttpStatusCode.Forbidden, (await gv.GetAsync("/api/v1/quyet-dinh", Ct)).StatusCode);

        var pdt = await lt.Login("pdt.hn");
        var qd = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, SoMoi(), new DateOnly(2026, 11, 18), LoaiQuyetDinh.ThanhLapHD, null, null, null), Json, Ct));
        Assert.Null(qd.FileScanId);
        await LichBaoVeTests.AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{qd.Id}/file-scan",
            new QuyetDinhGanFileRequest(987_654_321L), Json, Ct), "UPM_QD_FILE_KHONG_TON_TAI");
    }

    /// <summary>P2.4: gắn đúng một đối tượng vào nháp (chặn trùng, hai đối tượng, khác cơ sở, không tồn tại); bỏ được; khóa sau ban hành; xem điều chỉnh.</summary>
    [Fact]
    public async Task P24_gan_doi_tuong_vao_nhap_va_khoa_sau_ban_hanh_xem_dieu_chinh()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        var pdt = c.Pdt;
        var nhap = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, SoMoi(), new DateOnly(2026, 11, 18), LoaiQuyetDinh.GiaoDATN, null, null, null), Json, Ct));
        var url = $"/api/v1/quyet-dinh/{nhap.Id}/doi-tuong";

        // Gắn một SV trong đợt cơ sở HN.
        var chiTiet = await lt.Doc<QuyetDinhChiTietItem>(await pdt.PostAsJsonAsync(url, new QuyetDinhGanDoiTuongRequest(svId, null, null, null), Json, Ct));
        var dt = Assert.Single(chiTiet.DoiTuong);
        Assert.Equal(svId, dt.SVTrongDotId);
        Assert.False(string.IsNullOrEmpty(dt.MaSV));

        // Trùng, hai đối tượng cùng lúc, SV không tồn tại, PĐT cơ sở khác: bị chặn.
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsJsonAsync(url, new QuyetDinhGanDoiTuongRequest(svId, null, null, null), Json, Ct), "UPM_QD_DOI_TUONG_DA_GAN");
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsJsonAsync(url, new QuyetDinhGanDoiTuongRequest(svId, 999_999L, null, null), Json, Ct), "UPM_QD_DOI_TUONG_KHONG_HOP_LE");
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsJsonAsync(url, new QuyetDinhGanDoiTuongRequest(987_654_321L, null, null, null), Json, Ct), "UPM_QD_DOI_TUONG_NOT_FOUND");
        await LichBaoVeTests.AssertLoiAsync(await (await lt.Login("pdt.hcm")).PostAsJsonAsync(url, new QuyetDinhGanDoiTuongRequest(svId, null, null, null), Json, Ct), "UPM_QD_NOT_FOUND");

        // Bỏ đối tượng khi còn là nháp.
        var saBo = await lt.Doc<QuyetDinhChiTietItem>(await pdt.DeleteAsync($"{url}/{dt.Id}", Ct));
        Assert.Empty(saBo.DoiTuong);

        // Ban hành (cần số và bản scan), rồi không gắn/bỏ được nữa; điều chỉnh thì hiện trong chi tiết gốc.
        var file = await TaoTepAsync("qd-p24.pdf");
        await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/file-scan", new QuyetDinhGanFileRequest(file), Json, Ct);
        await lt.Doc<QuyetDinhItem>(await pdt.PostAsync($"/api/v1/quyet-dinh/{nhap.Id}/ban-hanh", null, Ct));
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsJsonAsync(url, new QuyetDinhGanDoiTuongRequest(svId, null, null, null), Json, Ct), "UPM_QD_DA_BAN_HANH");
        var dieuChinh = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync($"/api/v1/quyet-dinh/{nhap.Id}/dieu-chinh",
            new QuyetDinhDieuChinhRequest(SoMoi(), new DateOnly(2026, 11, 22), null, "Điều chỉnh."), Json, Ct));
        var goc = await lt.Doc<QuyetDinhChiTietItem>(await pdt.GetAsync($"/api/v1/quyet-dinh/{nhap.Id}", Ct));
        Assert.Contains(goc.DieuChinh, x => x.Id == dieuChinh.Id);
    }

    /// <summary>Tạo một tệp đính kèm (bản ghi TepDinhKem) để gắn làm bản scan; trả về mã tệp.</summary>
    private async Task<long> TaoTepAsync(string tenFile)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem { TenGoc = tenFile, ContentType = "application/pdf", KichThuocByte = 8, DuongDan = "test/" + tenFile, HashSHA256 = new string('c', 64) };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        return tep.Id;
    }
}
