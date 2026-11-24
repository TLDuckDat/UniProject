using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// UC-4 · Lịch bảo vệ (Phần 11.4): gợi ý không lưu, lưu lịch, E05 chặn trùng phòng, PDF lịch theo Hội đồng.
/// Kịch bản SV đã DUOC_BAO_VE dùng lại từ <see cref="XetBaoVeTests"/>.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class LichBaoVeTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Goi_y_xep_suat_chua_luu_va_khong_xep_SV_da_co_lich()
    {
        var c = await ChuanBiAsync(soSV: 2);
        var hd = await TaoHoiDongCoQuyetDinhAsync(c, "HD-LICH-1", ["GV001", "GV002", "GV006"]);
        var phong = await TaoPhongAsync("LB-P1");

        var goiY = await Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], Today(7), 1, 2, 2), Json, Ct));

        Assert.Equal(2, goiY.Suats.Count);
        Assert.All(goiY.Suats, s => Assert.Equal(hd.Id, s.HoiDongId));
        Assert.Empty(goiY.ChuaXep);

        // Gợi ý chưa lưu: danh sách lịch vẫn trống.
        var danhSach = await Doc<List<LichBaoVeItem>>(await c.GiaoVu.GetAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve", Ct));
        Assert.Empty(danhSach);
    }

    [Fact]
    public async Task Luu_lich_thanh_cong_va_E05_chan_hoi_dong_khac_trung_phong_cung_ca()
    {
        var c = await ChuanBiAsync(soSV: 3);
        var hd1 = await TaoHoiDongCoQuyetDinhAsync(c, "HD-LICH-2", ["GV001", "GV002", "GV006"]);
        var phong = await TaoPhongAsync("LB-P2");
        // 1 ngày × 1 ca × 2 SV/ca: 2 SV được xếp, SV thứ 3 còn lại chưa xếp.
        var goiY = await Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd1.Id], [phong], Today(7), 1, 1, 2), Json, Ct));
        Assert.Equal(2, goiY.Suats.Count);
        Assert.Single(goiY.ChuaXep);

        var luu = await Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        Assert.Equal(2, luu.Count);
        Assert.All(luu, x => Assert.Equal(TrangThaiLichBaoVe.DuKien, x.TrangThai));

        // Hội đồng khác (GV khác) xếp vào CÙNG phòng, CÙNG ngày, CÙNG ca với SV còn lại → E05 trùng phòng.
        var hd2 = await TaoHoiDongCoQuyetDinhAsync(c, "HD-LICH-3", ["GV003", "GV004", "GV005"]);
        var svConLai = c.SVIds.Single(id => luu.All(x => x.SVTrongDotId != id));
        var trung = await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve", new LuuLichBaoVeRequest(
            [new SuatLichRequest(hd2.Id, svConLai, phong, Today(7), 1, 1)]), Json, Ct);
        await AssertLoiAsync(trung, "UPM_E05_TRUNG_LICH");
    }

    [Fact]
    public async Task PDF_lich_theo_hoi_dong_la_tep_pdf()
    {
        var c = await ChuanBiAsync(soSV: 2);
        var hd = await TaoHoiDongCoQuyetDinhAsync(c, "HD-LICH-4", ["GV001", "GV002", "GV006"]);
        var phong = await TaoPhongAsync("LB-P4");
        var goiY = await Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], Today(7), 1, 2, 2), Json, Ct));
        await Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));

        var res = await c.GiaoVu.GetAsync($"/api/v1/hoi-dong/{hd.Id}/lich-bao-ve/pdf", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("application/pdf", res.Content.Headers.ContentType?.MediaType);
        var bytes = await res.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public async Task Luu_lich_kiem_quy_che_theo_khoa_cua_tung_SV()
    {
        // SV mẫu 6551019001 thuộc khóa 65 → RuleSet UTC-2021. HĐ 4 thành viên hợp lệ với RuleSet khóa mới nhất (3–5).
        var c = await ChuanBiAsync(soSV: 1);
        var hd = await TaoHoiDongCoQuyetDinhAsync(c, "HD-LICH-QC", ["GV001", "GV002", "GV006", "GV003"]);
        var phong = await TaoPhongAsync("LB-QC");
        var goiY = await Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], Today(7), 1, 1, 2), Json, Ct));
        var yeuCau = new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId,
            s.PhongBaoVeId, s.NgayBaoVe, s.Ca, s.ThuTu)).ToList());

        // Quy chế khóa 65 chỉ cho tối đa 3 thành viên → lưu bị chặn theo quy chế của SV.
        var maxGoc = await DatMaxTvAsync("UTC-2021", 3);
        try
        {
            await AssertLoiAsync(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve", yeuCau, Json, Ct),
                "UPM_E01_RULESET_SV");
        }
        finally
        {
            await DatMaxTvAsync("UTC-2021", maxGoc);
        }

        // Sau khi khôi phục quy chế, lưu thành công.
        var luu = await Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve", yeuCau, Json, Ct));
        Assert.Single(luu);
    }

    private async Task<int> DatMaxTvAsync(string maRuleSet, int max)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var rs = await db.RuleSet.SingleAsync(x => x.MaRuleSet == maRuleSet, Ct);
        var cu = rs.MaxTVHoiDong;
        rs.MaxTVHoiDong = max;
        await db.SaveChangesAsync(Ct);
        return cu;
    }

    // ------------------------------------------------------------------ Chuẩn bị

    internal sealed record Ngu(HttpClient GiaoVu, HttpClient Pdt, HttpClient Ldk, long DotId, long KhoaId, long[] SVIds);

    /// <summary>Đợt có soSV sinh viên đã DUOC_BAO_VE (qua đúng luồng nộp quyển → xét bảo vệ của XetBaoVeTests).</summary>
    internal async Task<Ngu> ChuanBiAsync(int soSV)
    {
        await factory.SeedAsync(Ct);
        var kb = new XetBaoVeTests(factory);
        var (dotId, hoSo1) = await kb.DuaDenDaNopQuyenAsync(gvhdDongY: true);
        var svIds = new List<long> { hoSo1 };
        for (var i = 1; i < soSV; i++)
        {
            var (_, hoSo) = await kb.DuaDenDaNopQuyenAsync(gvhdDongY: true, dotIdDaCo: dotId);
            svIds.Add(hoSo);
        }
        await kb.ChayXetBaoVeAsync(dotId);

        var giaoVu = await Login("giaovu.ct");
        var pdt = await Login("pdt");
        var ldk = await Login("ldk.ct");
        long khoaId;
        await using (var scope = factory.CreateScope())
        {
            khoaId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().Khoa
                .Where(x => x.MaKhoa == "CT" && x.CoSoId == CS).Select(x => x.Id).SingleAsync(Ct);
        }
        return new Ngu(giaoVu, pdt, ldk, dotId, khoaId, svIds.ToArray());
    }

    /// <summary>Lãnh đạo Khoa đề xuất; PĐT ghi nhận QĐ thành lập → HĐ có thể xếp lịch.</summary>
    internal async Task<HoiDongItem> TaoHoiDongCoQuyetDinhAsync(Ngu c, string maHD, string[] maGV)
    {
        var tv = new List<ThanhVienHoiDongRequest>();
        for (var i = 0; i < maGV.Length; i++)
        {
            var chucDanh = i == 0 ? ChucDanhHoiDong.ChuTich : i == 1 ? ChucDanhHoiDong.ThuKy : ChucDanhHoiDong.UyVien;
            tv.Add(new ThanhVienHoiDongRequest(await GiangVienIdAsync(maGV[i]), chucDanh));
        }
        var hd = await Doc<HoiDongItem>(await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            new HoiDongTaoRequest(c.KhoaId, maHD, maHD, HinhThucBaoVe.TrucTiep, null, tv), Json, Ct));
        return await Doc<HoiDongItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest($"QD-{maHD}-{Guid.NewGuid():N}"[..20], Today(0), null, "Hiệu trưởng"), Json, Ct));
    }

    internal async Task<long> TaoPhongAsync(string ten)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var phong = new PhongBaoVe { CoSoId = CS, TenPhong = $"{ten}-{Guid.NewGuid():N}"[..20], SucChua = 30, ConSuDung = true };
        db.PhongBaoVe.Add(phong);
        await db.SaveChangesAsync(Ct);
        return phong.Id;
    }

    private async Task<long> GiangVienIdAsync(string maGV)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.MaGV == maGV).Select(x => x.Id).SingleAsync(Ct);
    }

    internal async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private static DateOnly Today(int offset) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(offset);

    internal async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return (await res.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    internal static async Task AssertLoiAsync(HttpResponseMessage res, string code)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.False(res.IsSuccessStatusCode, $"Kỳ vọng lỗi {code} nhưng HTTP {(int)res.StatusCode}.");
        Assert.Contains(code, body);
    }
}
