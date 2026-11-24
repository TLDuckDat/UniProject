using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.Workflow;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// UC-4 · Hội đồng (Phần 11.3): đề xuất (Khoa) chặn E01 khi tạo, QĐ thành lập (Phòng ĐT) → DaDuyet,
/// thay thành viên phút chót (E04) cần QĐ thay thế, cấu hình bảo vệ trực tuyến (E08) lưu được nhưng báo chưa đạt.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class HoiDongTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task E01_chan_khi_tao_hoi_dong_chi_co_2_thanh_vien()
    {
        var c = await ChuanBiAsync();
        var res = await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            await YeuCauAsync(c.KhoaId, "HD-E01", "Hội đồng thiếu người", 2), Json, Ct);
        await AssertLoiAsync(res, "UPM_E01_THANH_PHAN_HOI_DONG");
    }

    [Fact]
    public async Task Tao_hoi_dong_hop_le_o_trang_thai_Nhap_va_dat_E01()
    {
        var c = await ChuanBiAsync();
        var hd = await Doc<HoiDongItem>(await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            await YeuCauAsync(c.KhoaId, "HD-NHAP", "Hội đồng nháp", 3), Json, Ct));

        Assert.Equal(TrangThaiHoiDong.Nhap, hd.TrangThai);
        Assert.Null(hd.QuyetDinhId);
        Assert.Equal(3, hd.ThanhViens.Count);
        Assert.All(hd.ThanhViens, x => Assert.True(x.DangHieuLuc));
        Assert.Contains(hd.KiemTra, x => x.MaLuat == MaLuat.SoThanhVien && x.Dat);
    }

    [Fact]
    public async Task Ghi_nhan_QD_thanh_lap_chuyen_DaDuyet_va_khong_ghi_lai()
    {
        var c = await ChuanBiAsync();
        var hd = await TaoHoiDongAsync(c, "HD-QD", 3);
        var soQd = $"QD-HD-{Guid.NewGuid():N}"[..20];

        var da = await Doc<HoiDongItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest(soQd, Today(0), null, "Hiệu trưởng"), Json, Ct));

        Assert.Equal(TrangThaiHoiDong.DaDuyet, da.TrangThai);
        Assert.NotNull(da.QuyetDinhId);
        Assert.Equal(soQd, da.SoQuyetDinh);

        var lanHai = await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest($"{soQd}-2", Today(0), null, null), Json, Ct);
        await AssertLoiAsync(lanHai, "UPM_HOI_DONG_DA_CO_QUYET_DINH");
    }

    [Fact]
    public async Task Thay_thanh_vien_sau_QD_bat_buoc_QD_thay_the_va_chi_mot_nguoi_hieu_luc()
    {
        var c = await ChuanBiAsync();
        var hd = await TaoHoiDongAsync(c, "HD-E04", 3);
        await Doc<HoiDongItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest($"QD-E04-{Guid.NewGuid():N}"[..20], Today(0), null, null), Json, Ct));
        var uyVien = hd.ThanhViens.Single(x => x.ChucDanh == ChucDanhHoiDong.UyVien);
        var gvMoi = await GiangVienIdAsync("GV003");

        // E04: đã có QĐ → thiếu QĐ thay thế thì chặn.
        var thieuQd = await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/thay-thanh-vien",
            new ThayThanhVienRequest(uyVien.Id, gvMoi, "Bận công tác đột xuất"), Json, Ct);
        await AssertLoiAsync(thieuQd, "UPM_E04_CAN_QUYET_DINH_THAY_THE");

        var soQdThayThe = $"QD-TT-{Guid.NewGuid():N}"[..20];
        var sau = await Doc<HoiDongItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/thay-thanh-vien",
            new ThayThanhVienRequest(uyVien.Id, gvMoi, "Bận công tác đột xuất", soQdThayThe, Today(0)), Json, Ct));

        Assert.Equal(soQdThayThe, sau.SoQuyetDinh);
        Assert.Equal(TrangThaiHoiDong.DaDuyet, sau.TrangThai);
        Assert.Equal(3, sau.ThanhViens.Count(x => x.DangHieuLuc));
        Assert.False(sau.ThanhViens.Single(x => x.Id == uyVien.Id).DangHieuLuc);
        var moi = sau.ThanhViens.Single(x => x.GiangVienId == gvMoi);
        Assert.True(moi.DangHieuLuc);
        Assert.Equal(uyVien.Id, moi.ThayTheChoId);
        Assert.Equal(ChucDanhHoiDong.UyVien, moi.ChucDanh);
    }

    [Fact]
    public async Task Truc_tuyen_thieu_link_van_luu_nhung_bao_E08_chua_dat()
    {
        var c = await ChuanBiAsync();
        var hd = await TaoHoiDongAsync(c, "HD-E08", 3);

        var dongY = hd.ThanhViens.Select(x => new TrucTuyenThanhVienRequest(x.Id, true)).ToList();
        var thieuLink = await Doc<HoiDongItem>(await c.Ldk.PutAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/truc-tuyen",
            new HoiDongTrucTuyenRequest(HinhThucBaoVe.TrucTuyen, null, dongY), Json, Ct));

        Assert.Equal(HinhThucBaoVe.TrucTuyen, thieuLink.HinhThuc);
        var e08 = Assert.Single(thieuLink.KiemTra, x => x.MaLuat == MaLuat.TrucTuyen);
        Assert.False(e08.Dat);
        Assert.Equal("E08", e08.MaNgoaiLe);

        var duLink = await Doc<HoiDongItem>(await c.Ldk.PutAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/truc-tuyen",
            new HoiDongTrucTuyenRequest(HinhThucBaoVe.TrucTuyen, "https://ghi.hinh.utc.edu.vn/hd1", dongY), Json, Ct));
        Assert.True(Assert.Single(duLink.KiemTra, x => x.MaLuat == MaLuat.TrucTuyen).Dat);
    }

    [Fact]
    public async Task GV_khac_co_so_canh_bao_nhung_khong_chan_va_HD_truc_tuyen_khong_canh_bao()
    {
        var c = await ChuanBiAsync();
        // GV của cơ sở phụ (chỉ có trong test); HĐ thuộc cơ sở chính.
        var tv = new List<ThanhVienHoiDongRequest>
        {
            new(await GiangVienIdAsync("GV001"), ChucDanhHoiDong.ChuTich),
            new(await GiangVienIdAsync("GV002"), ChucDanhHoiDong.ThuKy),
            new(await GiangVienIdAsync(CoSoPhuKiemThu.MaGV), ChucDanhHoiDong.UyVien),
        };
        var trucTiep = await Doc<HoiDongItem>(await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            new HoiDongTaoRequest(c.KhoaId, "HD-CB-1", "HD cảnh báo", HinhThucBaoVe.TrucTiep, null, tv), Json, Ct));
        Assert.Single(trucTiep.CanhBao);
        Assert.Contains("cơ sở khác", trucTiep.CanhBao[0]);

        var trucTuyen = await Doc<HoiDongItem>(await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            new HoiDongTaoRequest(c.KhoaId, "HD-CB-2", "HD trực tuyến", HinhThucBaoVe.TrucTuyen, "https://ghi.hinh/x", tv), Json, Ct));
        Assert.Empty(trucTuyen.CanhBao);
    }

    // ------------------------------------------------------------------ Chuẩn bị

    private sealed record Ngu(HttpClient Ldk, HttpClient Pdt, long DotId, long KhoaId);

    private async Task<Ngu> ChuanBiAsync()
    {
        await factory.SeedAsync(Ct);
        var pdt = await Login("pdt");
        var ldk = await Login("ldk.ct");
        var dot = await TaoDotAsync(pdt, Today(-1));
        long khoaId;
        await using (var scope = factory.CreateScope())
        {
            khoaId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().Khoa
                .Where(x => x.MaKhoa == "CT" && x.CoSoId == CS).Select(x => x.Id).SingleAsync(Ct);
        }
        return new Ngu(ldk, pdt, dot.Id, khoaId);
    }

    /// <summary>Hội đồng gồm GV001 (Chủ tịch), GV002 (Thư ký), GV006 (Ủy viên) – cùng khoa CT.</summary>
    private async Task<HoiDongItem> TaoHoiDongAsync(Ngu c, string maHD, int soTv)
    {
        var req = await YeuCauAsync(c.KhoaId, maHD, maHD, soTv);
        return await Doc<HoiDongItem>(await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong", req, Json, Ct));
    }

    private async Task<long> GiangVienIdAsync(string maGV)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.MaGV == maGV).Select(x => x.Id).SingleAsync(Ct);
    }

    /// <summary>Thành phần: GV001 Chủ tịch, GV002 Thư ký, rồi GV006/GV003 làm Ủy viên (đủ soTv).</summary>
    private async Task<HoiDongTaoRequest> YeuCauAsync(long khoaId, string maHD, string tenHD, int soTv)
    {
        var tv = new List<ThanhVienHoiDongRequest>
        {
            new(await GiangVienIdAsync("GV001"), ChucDanhHoiDong.ChuTich),
            new(await GiangVienIdAsync("GV002"), ChucDanhHoiDong.ThuKy),
        };
        foreach (var maGV in new[] { "GV006", "GV003" }.Take(Math.Max(0, soTv - 2)))
        {
            tv.Add(new(await GiangVienIdAsync(maGV), ChucDanhHoiDong.UyVien));
        }
        return new HoiDongTaoRequest(khoaId, maHD, tenHD, HinhThucBaoVe.TrucTiep, null, tv);
    }

    private async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private async Task<DotDATNItem> TaoDotAsync(HttpClient client, DateOnly batDau)
    {
        var req = new DotDATNRequest(CS, $"HD{Guid.NewGuid():N}"[..14], "Đợt hội đồng", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await client.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }

    private static DateOnly Today(int offset) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(offset);

    private async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return (await res.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    private static async Task AssertLoiAsync(HttpResponseMessage res, string code)
    {
        Assert.False(res.IsSuccessStatusCode, $"Kỳ vọng lỗi {code} nhưng HTTP {(int)res.StatusCode}.");
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.Contains(code, body);
    }
}
