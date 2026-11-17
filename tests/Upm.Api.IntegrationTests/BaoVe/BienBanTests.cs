using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// Phần 12.4 · Biên bản: Thư ký lập (chênh lệch điểm từ phiếu có mặt), Chủ tịch xác nhận khi chênh lệch ≥ ngưỡng (E10).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class BienBanTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Thu_ky_lap_bien_ban_tinh_chenh_lech_va_chu_tich_xac_nhan_khi_lech_tu_2_diem()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), Json, Ct));

        var thuKy = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ThuKy);
        var chuTich = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ChuTich);
        var uv = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        var thuKyClient = await lt.Login(await MaGvAsync(thuKy.GiangVienId));
        var chuTichClient = await lt.Login(await MaGvAsync(chuTich.GiangVienId));
        var uvClient = await lt.Login(await MaGvAsync(uv.GiangVienId));
        var bbUrl = $"/api/v1/lich-bao-ve/{lichId}/bien-ban";

        // Chủ tịch 8,0; Ủy viên 5,5 → chênh lệch 2,5 ≥ 2,0.
        await NopPhieuAsync(lt, chuTichClient, lichId, 8.0m);
        await NopPhieuAsync(lt, uvClient, lichId, 5.5m);

        var lap = await lt.Doc<BienBanItem>(await thuKyClient.PutAsJsonAsync(bbUrl, new LapBienBanRequest("Buổi bảo vệ diễn ra đúng quy chế."), Json, Ct));
        Assert.Equal(2.5m, lap.ChenhLechMax);
        Assert.True(lap.CanChuTichXacNhan);
        Assert.False(lap.ChuTichXacNhan);

        // Thư ký không xác nhận được (chỉ Chủ tịch).
        await LichBaoVeTests.AssertLoiAsync(await thuKyClient.PostAsync($"{bbUrl}/xac-nhan", null, Ct), "UPM_CHI_CHU_TICH_XAC_NHAN");

        var xacNhan = await lt.Doc<BienBanItem>(await chuTichClient.PostAsync($"{bbUrl}/xac-nhan", null, Ct));
        Assert.True(xacNhan.ChuTichXacNhan);

        // Lập lại với cùng chênh lệch: giữ nguyên xác nhận.
        var lapLai = await lt.Doc<BienBanItem>(await thuKyClient.PutAsJsonAsync(bbUrl, new LapBienBanRequest("Cập nhật nội dung."), Json, Ct));
        Assert.True(lapLai.ChuTichXacNhan);
        Assert.Equal("Cập nhật nội dung.", (await lt.Doc<BienBanItem>(await thuKyClient.GetAsync(bbUrl, Ct))).NoiDung);

        // PDF biên bản (12.8): thành viên HĐ của buổi tải được; người ngoài Hội đồng (PĐT) thì không.
        var pdfRes = await uvClient.GetAsync($"{bbUrl}/pdf", Ct);
        Assert.Equal(System.Net.HttpStatusCode.OK, pdfRes.StatusCode);
        Assert.Equal("application/pdf", pdfRes.Content.Headers.ContentType?.MediaType);
        var pdfBytes = await pdfRes.Content.ReadAsByteArrayAsync(Ct);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 4));
        Assert.False((await c.Pdt.GetAsync($"{bbUrl}/pdf", Ct)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task Uy_vien_khong_lap_duoc_bien_ban()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        var uv = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        var uvClient = await lt.Login(await MaGvAsync(uv.GiangVienId));

        await LichBaoVeTests.AssertLoiAsync(await uvClient.PutAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/bien-ban",
            new LapBienBanRequest("Không phải thư ký"), Json, Ct), "UPM_CHI_THU_KY_LAP_BIEN_BAN");
    }

    private static async Task NopPhieuAsync(LichBaoVeTests lt, HttpClient client, long lichId, decimal diem)
    {
        var url = $"/api/v1/lich-bao-ve/{lichId}/phieu/cua-toi";
        await lt.Doc<PhieuDiemItem>(await client.PutAsJsonAsync(url, new LuuPhieuDiemRequest(diem, "Nhận xét đầy đủ"), Json, Ct));
        await lt.Doc<PhieuDiemItem>(await client.PostAsync($"{url}/nop", null, Ct));
    }

    private async Task<string> MaGvAsync(long giangVienId)
    {
        await using var scope = factory.CreateScope();
        var ma = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.Id == giangVienId).Select(x => x.MaGV).SingleAsync(Ct);
        return ma.ToLowerInvariant();
    }

    private async Task<long> LichCuaHdAsync(long hoiDongId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().LichBaoVe
            .Where(x => x.HoiDongId == hoiDongId).Select(x => x.Id).FirstAsync(Ct);
    }

    private async Task<(LichBaoVeTests Lt, LichBaoVeTests.Ngu C, HoiDongItem Hd)> ChuanBiAsync()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-BB-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var phong = await lt.TaoPhongAsync("BB");
        var ngay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(7);
        var goiY = await lt.Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], ngay, 1, 2, 2), Json, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        return (lt, c, hd);
    }
}
