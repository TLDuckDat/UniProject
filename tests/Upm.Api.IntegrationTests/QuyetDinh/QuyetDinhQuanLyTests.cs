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
/// Phần 13.5 · Quản lý tập trung quyết định: PĐT tạo quyết định đã gắn số (khóa dữ liệu), số không trùng trong cơ sở,
/// chỉ thao tác trong phạm vi cơ sở, gắn bản scan đúng một lần.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class QuyetDinhQuanLyTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string SoMoi() => "QD-T" + Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task PDT_tao_quyet_dinh_da_gan_so_khoa_du_lieu_va_tra_trong_danh_sach_va_chi_tiet()
    {
        var lt = new LichBaoVeTests(factory);
        var pdt = await lt.Login("pdt.hn");
        var so = SoMoi();

        var tao = await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, so, new DateOnly(2026, 11, 18), LoaiQuyetDinh.GiaoDATN, "Hiệu trưởng", null, "Thử nghiệm"), Json, Ct);
        Assert.Equal(HttpStatusCode.OK, tao.StatusCode);
        var item = await lt.Doc<QuyetDinhItem>(tao);
        Assert.True(item.DaKhoaDuLieu);
        Assert.Equal(so, item.SoQuyetDinh);

        var ds = await lt.Doc<PagedResult<QuyetDinhItem>>(await pdt.GetAsync("/api/v1/quyet-dinh?loai=GiaoDATN&pageSize=100", Ct));
        Assert.Contains(ds.Items, x => x.Id == item.Id);

        var chiTiet = await lt.Doc<QuyetDinhChiTietItem>(await pdt.GetAsync($"/api/v1/quyet-dinh/{item.Id}", Ct));
        Assert.Equal(so, chiTiet.QuyetDinh.SoQuyetDinh);
        Assert.Empty(chiTiet.DoiTuong);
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
    public async Task Giang_vien_khong_xem_duoc_quyet_dinh_va_gan_scan_chi_mot_lan()
    {
        var lt = new LichBaoVeTests(factory);
        var gv = await lt.Login("gv001");
        Assert.Equal(HttpStatusCode.Forbidden, (await gv.GetAsync("/api/v1/quyet-dinh", Ct)).StatusCode);

        var pdt = await lt.Login("pdt.hn");
        var qd = await lt.Doc<QuyetDinhItem>(await pdt.PostAsJsonAsync("/api/v1/quyet-dinh",
            new QuyetDinhTaoRequest(1, SoMoi(), new DateOnly(2026, 11, 18), LoaiQuyetDinh.ThanhLapHD, null, null, null), Json, Ct));
        Assert.Null(qd.FileScanId);

        long fileId;
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            var tep = new TepDinhKem { TenGoc = "qd-scan.pdf", ContentType = "application/pdf", KichThuocByte = 8, DuongDan = "test/qd-scan.pdf", HashSHA256 = new string('c', 64) };
            db.TepDinhKem.Add(tep);
            await db.SaveChangesAsync(Ct);
            fileId = tep.Id;
        }

        await LichBaoVeTests.AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{qd.Id}/file-scan",
            new QuyetDinhGanFileRequest(fileId + 999_999), Json, Ct), "UPM_QD_FILE_KHONG_TON_TAI");

        var gan = await lt.Doc<QuyetDinhItem>(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{qd.Id}/file-scan",
            new QuyetDinhGanFileRequest(fileId), Json, Ct));
        Assert.Equal(fileId, gan.FileScanId);

        await LichBaoVeTests.AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/quyet-dinh/{qd.Id}/file-scan",
            new QuyetDinhGanFileRequest(fileId), Json, Ct), "UPM_QD_DA_CO_SCAN");
    }
}
