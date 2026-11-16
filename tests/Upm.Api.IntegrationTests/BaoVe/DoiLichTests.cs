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
/// Dời buổi đã lưu (Phần 11.6b · A4): server kiểm lại E05 (trùng GV, một HĐ hai phòng cùng ca) và E01,
/// chặn khi Hội đồng đã mở phiên. Kịch bản đợt, SV và Hội đồng dùng lại từ <see cref="LichBaoVeTests"/>.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class DoiLichTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static DateOnly Ngay(int offset) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(offset);

    [Fact]
    public async Task Doi_buoi_thanh_cong_roi_server_chan_trung_giang_vien_va_hoi_dong_hai_phong()
    {
        var lb = new LichBaoVeTests(factory);
        var c = await lb.ChuanBiAsync(soSV: 3);
        var hd1 = await lb.TaoHoiDongCoQuyetDinhAsync(c, "HD-DL-1", ["GV001", "GV002", "GV006"]);
        var hd2 = await lb.TaoHoiDongCoQuyetDinhAsync(c, "HD-DL-2", ["GV001", "GV003", "GV004"]);
        var p1 = await lb.TaoPhongAsync("DL-P1");
        var p2 = await lb.TaoPhongAsync("DL-P2");
        var p3 = await lb.TaoPhongAsync("DL-P3");
        var lich = await lb.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(
            [
                new SuatLichRequest(hd1.Id, c.SVIds[0], p1, Ngay(7), 1, 1),
                new SuatLichRequest(hd1.Id, c.SVIds[1], p1, Ngay(7), 2, 1),
                new SuatLichRequest(hd2.Id, c.SVIds[2], p2, Ngay(8), 2, 1),
            ]), Json, Ct));
        Assert.Equal(3, lich.Count);

        // 1) Dời sang ngày khác: không xung đột → thành công và trả buổi mới.
        var moi = await lb.Doc<LichBaoVeItem>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lich[0].Id}/doi-lich",
            new DoiLichRequest(Ngay(9), 1, p1), Json, Ct));
        Assert.Equal(Ngay(9), moi.NgayBaoVe);
        Assert.Equal(1, moi.Ca);

        // 2) Hội đồng 1 chuyển buổi ca 2 sang ngày 8 ca 2: GV001 đang ở HĐ 2 cùng slot → E05 chặn.
        var trungGv = await c.GiaoVu.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lich[1].Id}/doi-lich",
            new DoiLichRequest(Ngay(8), 2, p3), Json, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, trungGv.StatusCode);
        Assert.Equal("UPM_E05_TRUNG_LICH", MaLoi(await trungGv.Content.ReadAsStringAsync(Ct)));

        // 3) Hội đồng 1 đã có buổi ca 1 ngày 9 ở phòng p1 → không được có buổi ca 1 ngày 9 ở phòng khác.
        var haiPhong = await c.GiaoVu.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lich[1].Id}/doi-lich",
            new DoiLichRequest(Ngay(9), 1, p2), Json, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, haiPhong.StatusCode);
        Assert.Equal("UPM_E05_HOI_DONG_NHIEU_PHONG", MaLoi(await haiPhong.Content.ReadAsStringAsync(Ct)));
    }

    [Fact]
    public async Task Hoi_dong_da_mo_phien_thi_khong_doi_lich_va_phong_doi_lich_bi_tu_choi()
    {
        var lb = new LichBaoVeTests(factory);
        var c = await lb.ChuanBiAsync(soSV: 1);
        var hd = await lb.TaoHoiDongCoQuyetDinhAsync(c, "HD-DL-3", ["GV001", "GV002", "GV006"]);
        var p1 = await lb.TaoPhongAsync("DL-P4");
        var lich = await lb.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest([new SuatLichRequest(hd.Id, c.SVIds[0], p1, Ngay(7), 1, 1)]), Json, Ct));

        // PĐT không có quyền xếp/dời lịch.
        var pdt = await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lich[0].Id}/doi-lich", new DoiLichRequest(Ngay(9), 1, p1), Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, pdt.StatusCode);

        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            await db.HoiDong.Where(x => x.Id == hd.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, TrangThaiHoiDong.DaMoPhien), Ct);
        }

        var sauMoPhien = await c.GiaoVu.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lich[0].Id}/doi-lich",
            new DoiLichRequest(Ngay(9), 1, p1), Json, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sauMoPhien.StatusCode);
        Assert.Equal("UPM_LICH_DA_MO_PHIEN", MaLoi(await sauMoPhien.Content.ReadAsStringAsync(Ct)));
    }

    private static string? MaLoi(string body) =>
        JsonDocument.Parse(body).RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
}
