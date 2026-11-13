using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Files;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// A1: tệp chỉ được gắn vào QĐ/đối tượng khi do CHÍNH người đang gắn tải lên, hoặc người gắn là PĐT của cơ sở.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class GanTepTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>PĐT cùng cơ sở gắn được tệp mình tải lên vào QĐ thay thành viên.</summary>
    [Fact]
    public async Task PDT_gan_tep_do_minh_tai_len_vao_QD_thanh_cong()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-GT-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var pdt = await lt.Login("pdt.hn");

        var tep = await pdt.PostAsync("/api/v1/tep", MultipartPdf(), Ct);
        Assert.Equal(HttpStatusCode.OK, tep.StatusCode);
        var tepId = (await tep.Content.ReadFromJsonAsync<TepTaiLenKetQua>(Json, Ct))!.TepId;

        var uv = hd.ThanhViens.First(x => x.ChucDanh == Upm.Domain.Enums.ChucDanhHoiDong.UyVien);
        var res = await pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/thay-thanh-vien", new
        {
            thanhVienId = uv.Id,
            giangVienMoiId = await GiangVienIdAsync("GV004"),
            lyDo = "Kiểm thử gắn tệp",
            soQuyetDinh = "QD-GT-" + Guid.NewGuid().ToString("N")[..8],
            ngayKy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)),
            fileScanId = tepId,
        }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    /// <summary>
    /// Tệp không do người gắn tải lên và người gắn không phải PĐT cơ sở → từ chối. Kiểm ở tầng dịch vụ với
    /// phiên không có người dùng (không có quyền nào), để không phụ thuộc phạm vi API.
    /// </summary>
    [Fact]
    public async Task Tep_khong_do_nguoi_gan_tai_len_bi_tu_choi()
    {
        await factory.SeedAsync(Ct);
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem { TenGoc = "qd.pdf", ContentType = "application/pdf", KichThuocByte = 8, DuongDan = "test/x.pdf", HashSHA256 = new string('b', 64) };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);

        var truyCap = scope.ServiceProvider.GetRequiredService<ITruyCapTepService>();
        var ex = await Assert.ThrowsAsync<DomainException>(() => truyCap.KiemTraGanTepAsync(tep.Id, coSoId: 1, Ct));
        Assert.Equal("UPM_TEP_KHONG_DUNG_NGUOI_TAO", ex.Code);

        // Không gắn tệp nào → không kiểm gì.
        await truyCap.KiemTraGanTepAsync(null, coSoId: 1, Ct);
    }

    private async Task<long> GiangVienIdAsync(string maGV)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.MaGV == maGV).Select(x => x.Id).SingleAsync(Ct);
    }

    private static MultipartFormDataContent MultipartPdf()
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("%PDF-1.4 qd"u8.ToArray()), "File", "qd.pdf");
        return form;
    }
}
