using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// Giờ các ca của đợt (Phần 11.6b · A3): mặc định rỗng, lưu và đọc lại, luật thời gian ở API, quyền sửa,
/// không bỏ ca đang có lịch. Đợt và lịch tạo trực tiếp trong DB từ SV sẵn có, KHÔNG thêm SV mới:
/// các test đếm SV toàn hệ thống (XacThuc.PhamViTests) dùng chung database.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class CaBaoVeTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ca_mac_dinh_rong_roi_luu_gio_va_doc_lai()
    {
        var (giaoVu, _, dotId) = await TaoDotAsync();
        var url = $"/api/v1/dot-datn/{dotId}/ca-bao-ve";

        var banDau = await Doc<List<CaBaoVeItem>>(await giaoVu.GetAsync(url, Ct));
        Assert.Empty(banDau);

        var luu = await Doc<List<CaBaoVeItem>>(await giaoVu.PutAsJsonAsync(url, new LuuCaBaoVeRequest(
            [
                new CaBaoVeItem(1, new TimeOnly(7, 30), new TimeOnly(9, 30)),
                new CaBaoVeItem(2, new TimeOnly(9, 45), new TimeOnly(11, 45)),
            ]), Json, Ct));
        Assert.Equal(2, luu.Count);
        Assert.Equal(new TimeOnly(9, 45), luu[1].GioBatDau);

        var doc = await Doc<List<CaBaoVeItem>>(await giaoVu.GetAsync(url, Ct));
        Assert.Equal(luu, doc);
    }

    [Fact]
    public async Task Ca_chong_gio_bi_tu_choi_voi_ma_nghiep_vu()
    {
        var (giaoVu, _, dotId) = await TaoDotAsync();
        var res = await giaoVu.PutAsJsonAsync($"/api/v1/dot-datn/{dotId}/ca-bao-ve", new LuuCaBaoVeRequest(
            [
                new CaBaoVeItem(1, new TimeOnly(7, 30), new TimeOnly(9, 30)),
                new CaBaoVeItem(2, new TimeOnly(9, 0), new TimeOnly(11, 0)),
            ]), Json, Ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        Assert.Equal("UPM_CA_CHONG_GIO", MaLoi(await res.Content.ReadAsStringAsync(Ct)));
    }

    [Fact]
    public async Task Phong_dao_tao_xem_duoc_nhung_khong_sua_duoc_ca()
    {
        var (_, pdt, dotId) = await TaoDotAsync();
        var url = $"/api/v1/dot-datn/{dotId}/ca-bao-ve";

        var sua = await pdt.PutAsJsonAsync(url, new LuuCaBaoVeRequest(
            [new CaBaoVeItem(1, new TimeOnly(7, 30), new TimeOnly(9, 30))]), Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, sua.StatusCode);

        var xem = await pdt.GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.OK, xem.StatusCode);
    }

    [Fact]
    public async Task Khong_bo_ca_dang_co_lich_bao_ve()
    {
        var (giaoVu, _, dotId) = await TaoDotAsync();
        var url = $"/api/v1/dot-datn/{dotId}/ca-bao-ve";
        await Doc<List<CaBaoVeItem>>(await giaoVu.PutAsJsonAsync(url, new LuuCaBaoVeRequest(
            [
                new CaBaoVeItem(1, new TimeOnly(7, 30), new TimeOnly(9, 30)),
                new CaBaoVeItem(2, new TimeOnly(9, 45), new TimeOnly(11, 45)),
            ]), Json, Ct));
        await CoLichTaiCaAsync(dotId, ca: 2);

        // Ca 2 đang có lịch: bỏ ca 2 phải bị chặn.
        var boCa2 = await giaoVu.PutAsJsonAsync(url, new LuuCaBaoVeRequest(
            [new CaBaoVeItem(1, new TimeOnly(7, 30), new TimeOnly(9, 30))]), Json, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, boCa2.StatusCode);
        Assert.Equal("UPM_CA_DANG_DUNG", MaLoi(await boCa2.Content.ReadAsStringAsync(Ct)));
    }

    /// <summary>Đợt mới ở cơ sở HN (không có SV nào). Trả về client Giáo vụ và PĐT cùng cơ sở.</summary>
    private async Task<(HttpClient GiaoVu, HttpClient Pdt, long DotId)> TaoDotAsync()
    {
        await factory.SeedAsync(Ct);
        long dotId;
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            var dot = new DotDATN
            {
                CoSoId = CS, MaDot = $"CA-{Guid.NewGuid():N}"[..15], TenDot = "Đợt test giờ ca", NamHoc = "2026-2027", HocKy = 1,
                NgayBatDau = factory.Clock.Today, SoTuan = 12, NgayNopQuyenHan = factory.Clock.Today.AddDays(90), TrangThai = TrangThaiDot.Mo,
            };
            db.DotDATN.Add(dot);
            await db.SaveChangesAsync(Ct);
            dotId = dot.Id;
        }
        var (giaoVu, _, _) = await factory.DangNhapAsync("giaovu.ct", Ct);
        var (pdt, _, _) = await factory.DangNhapAsync("pdt", Ct);
        return (giaoVu, pdt, dotId);
    }

    /// <summary>Gắn một lịch vào ca cho đợt: dùng một SV có sẵn, một HĐ và một phòng mới (không thêm SV).</summary>
    private async Task CoLichTaiCaAsync(long dotId, byte ca)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var khoaId = await db.Khoa.Where(x => x.MaKhoa == "CT" && x.CoSoId == CS).Select(x => x.Id).SingleAsync(Ct);
        var sv = await db.SinhVien.Where(x => x.CoSoId == CS).Select(x => new { x.Id, x.CTDTId }).FirstAsync(Ct);
        var svTrongDot = new SVTrongDot { DotId = dotId, SinhVienId = sv.Id, CTDTId = sv.CTDTId, CoSoId = CS };
        var hoiDong = new HoiDong
        {
            DotId = dotId, CoSoId = CS, KhoaId = khoaId, MaHD = $"HD-CA-{Guid.NewGuid():N}"[..20], TenHD = "Hội đồng test giờ ca",
            HinhThuc = HinhThucBaoVe.TrucTiep, TrangThai = TrangThaiHoiDong.Nhap,
        };
        var phong = new PhongBaoVe { CoSoId = CS, TenPhong = $"CA-P-{Guid.NewGuid():N}"[..20], SucChua = 30, ConSuDung = true };
        db.AddRange(svTrongDot, hoiDong, phong);
        await db.SaveChangesAsync(Ct);

        db.LichBaoVe.Add(new LichBaoVe
        {
            HoiDongId = hoiDong.Id, SVTrongDotId = svTrongDot.Id, PhongBaoVeId = phong.Id,
            NgayBaoVe = factory.Clock.Today.AddDays(7), Ca = ca, ThuTu = 1, TrangThai = TrangThaiLichBaoVe.DuKien,
        });
        await db.SaveChangesAsync(Ct);
    }

    private async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return (await res.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    private static string? MaLoi(string body) =>
        JsonDocument.Parse(body).RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
}
