// Phần 13.8 · P2.5 — hàng đợi tiếp nhận bản cuối của Thư viện.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.QuyenDocDuyet;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.ThuVien;

/// <summary>
/// P2.5 · Hàng đợi tiếp nhận bản cuối: Thư viện trong cơ sở thấy bản cuối đã có GVHD đồng ý nhưng chưa tiếp nhận;
/// tiếp nhận xong thì rời hàng đợi; vai trò khác không xem được.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class ThuVienHangDoiTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ban_cuoi_GVHD_dong_y_vao_hang_doi_va_roi_khi_tiep_nhan()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        var phienBanId = await TaoBanCuoiAsync(svId, gvhdDongY: true);
        await DatTrangThaiAsync(svId, TrangThaiSVTrongDot.CHO_BAN_CUOI);

        var thuVien = await lt.Login("thuvien.hn");
        var hangDoi = await lt.Doc<List<BanCuoiChoTiepNhanItem>>(await thuVien.GetAsync("/api/v1/svtrongdot/ban-cuoi/cho-tiep-nhan", Ct));
        var muc = Assert.Single(hangDoi, x => x.PhienBanId == phienBanId);
        Assert.True(muc.GvhdDongY);
        Assert.Equal(svId, muc.SVTrongDotId);

        // Tiếp nhận: rời hàng đợi.
        Assert.Equal(HttpStatusCode.OK, (await thuVien.PostAsync($"/api/v1/svtrongdot/phien-ban/{phienBanId}/ban-cuoi/tiep-nhan", null, Ct)).StatusCode);
        var sau = await lt.Doc<List<BanCuoiChoTiepNhanItem>>(await thuVien.GetAsync("/api/v1/svtrongdot/ban-cuoi/cho-tiep-nhan", Ct));
        Assert.DoesNotContain(sau, x => x.PhienBanId == phienBanId);
    }

    [Fact]
    public async Task Giang_vien_va_PDT_khong_xem_duoc_hang_doi_tiep_nhan()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        const string url = "/api/v1/svtrongdot/ban-cuoi/cho-tiep-nhan";
        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv001")).GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.Pdt.GetAsync(url, Ct)).StatusCode);
    }

    /// <summary>Tạo bản cuối (PhienBanQuyen, LoaiBan = BanCuoi) cho hồ sơ; trả về mã phiên bản.</summary>
    private async Task<long> TaoBanCuoiAsync(long svId, bool gvhdDongY)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem { TenGoc = "ban-cuoi-hq.pdf", ContentType = "application/pdf", KichThuocByte = 10, DuongDan = "test/ban-cuoi-hq.pdf", HashSHA256 = new string('d', 64) };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        var pb = new PhienBanQuyen
        {
            SVTrongDotId = svId, SoPhienBan = 98, LoaiBan = LoaiBanQuyen.BanCuoi, FileId = tep.Id, HashSHA256 = new string('d', 64),
            KichThuocByte = 10, NgayNop = DateTime.UtcNow, NopQuaHan = false, LaBanBaoVe = false,
            GVHDDongYBanCuoi = gvhdDongY, NgayGVHDBanCuoi = gvhdDongY ? DateTime.UtcNow : null,
        };
        db.PhienBanQuyen.Add(pb);
        await db.SaveChangesAsync(Ct);
        return pb.Id;
    }

    private async Task DatTrangThaiAsync(long svId, TrangThaiSVTrongDot trangThai)
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == svId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, trangThai), Ct);
    }
}
