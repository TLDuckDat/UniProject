using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.TotNghiep;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>Phần 13.3 · Làm lại ĐATN (G04): chỉ từ PHAI_LAM_LAI/KHONG_DU_DK, sang đợt đang mở, trong thời gian học tối đa.</summary>
[Collection(SharedApiFixture.Name)]
public sealed class LamLaiTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Lam_lai_tu_PHAI_LAM_LAI_sang_dot_moi_va_chan_cac_truong_hop_sai()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svCuId = c.SVIds[0];
        var sinhVienId = await SinhVienIdAsync(svCuId);
        var sv = await lt.Login(await SinhVienMau.TenDangNhapAsync(factory, sinhVienId, Ct));
        var dotMoiId = await TaoDotMoAsync();
        var url = $"/api/v1/svtrongdot/{svCuId}/dang-ky-lam-lai";
        await DatHanToiDaAsync(sinhVienId, DateOnly.FromDateTime(DateTime.UtcNow).AddYears(2));

        // Hồ sơ đang CHO_XET: chưa được làm lại.
        await LichBaoVeTests.AssertLoiAsync(await sv.PostAsJsonAsync(url, new DangKyLamLaiRequest(dotMoiId), Json, Ct),
            "UPM_LAM_LAI_TRANG_THAI_KHONG_HOP_LE");

        await DatTrangThaiAsync(svCuId, TrangThaiSVTrongDot.PHAI_LAM_LAI);

        // Không phải chính chủ (PĐT) → không đăng ký được.
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync(url, new DangKyLamLaiRequest(dotMoiId), Json, Ct), "UPM_PERMISSION_DENIED");

        // Chính chủ, đúng điều kiện: tạo hồ sơ mới LanLamLai + 1, HoSoTruocId trỏ về hồ sơ cũ.
        var moiId = await lt.Doc<long>(await sv.PostAsJsonAsync(url, new DangKyLamLaiRequest(dotMoiId), Json, Ct));
        await using (var scope = factory.CreateScope())
        {
            var hs = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.AsNoTracking().SingleAsync(x => x.Id == moiId, Ct);
            Assert.Equal(dotMoiId, hs.DotId);
            Assert.Equal(svCuId, hs.HoSoTruocId);
            Assert.Equal(1, hs.LanLamLai);
        }

        // Đăng ký lại trong cùng đợt → chặn.
        await LichBaoVeTests.AssertLoiAsync(await sv.PostAsJsonAsync(url, new DangKyLamLaiRequest(dotMoiId), Json, Ct), "UPM_LAM_LAI_DA_DANG_KY");
    }

    [Fact]
    public async Task Lam_lai_bi_chan_khi_qua_thoi_gian_hoc_toi_da_G04()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svCuId = c.SVIds[0];
        var sinhVienId = await SinhVienIdAsync(svCuId);
        var sv = await lt.Login(await SinhVienMau.TenDangNhapAsync(factory, sinhVienId, Ct));
        var dotMoiId = await TaoDotMoAsync();
        await DatTrangThaiAsync(svCuId, TrangThaiSVTrongDot.KHONG_DU_DK);
        await DatHanToiDaAsync(sinhVienId, new DateOnly(2001, 1, 1));

        await LichBaoVeTests.AssertLoiAsync(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{svCuId}/dang-ky-lam-lai",
            new DangKyLamLaiRequest(dotMoiId), Json, Ct), "UPM_LAM_LAI_QUA_THOI_GIAN_TOI_DA");
    }

    [Fact]
    public async Task Lam_lai_chan_dot_khac_co_so_voi_ho_so_cu()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svCuId = c.SVIds[0];
        var sinhVienId = await SinhVienIdAsync(svCuId);
        var sv = await lt.Login(await SinhVienMau.TenDangNhapAsync(factory, sinhVienId, Ct));
        await DatTrangThaiAsync(svCuId, TrangThaiSVTrongDot.PHAI_LAM_LAI);
        await DatHanToiDaAsync(sinhVienId, DateOnly.FromDateTime(DateTime.UtcNow).AddYears(2));
        var dotHcmId = await TaoDotMoAsync(coSoId: await CoSoPhuKiemThu.IdAsync(factory, Ct), maDot: $"HC-{Guid.NewGuid():N}"[..15]);

        await LichBaoVeTests.AssertLoiAsync(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{svCuId}/dang-ky-lam-lai",
            new DangKyLamLaiRequest(dotHcmId), Json, Ct), "UPM_LAM_LAI_KHAC_CO_SO");
    }

    [Fact]
    public async Task Kiem_tra_lam_lai_neu_ly_do_va_liet_ke_dot_mo_cung_co_so()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svCuId = c.SVIds[0];
        var sinhVienId = await SinhVienIdAsync(svCuId);
        var sv = await lt.Login(await SinhVienMau.TenDangNhapAsync(factory, sinhVienId, Ct));
        await DatHanToiDaAsync(sinhVienId, DateOnly.FromDateTime(DateTime.UtcNow).AddYears(2));
        var dotMoiId = await TaoDotMoAsync();
        var url = $"/api/v1/svtrongdot/{svCuId}/dang-ky-lam-lai/kiem-tra";

        // Hồ sơ chưa ở PHAI_LAM_LAI/KHONG_DU_DK: không đăng ký được, nêu lý do và vẫn liệt kê đợt mở.
        var chuaDat = await lt.Doc<LamLaiKiemTraItem>(await sv.GetAsync(url, Ct));
        Assert.False(chuaDat.CoTheDangKy);
        Assert.Contains("PHAI_LAM_LAI", chuaDat.LyDo);
        Assert.Contains(chuaDat.DotMo, d => d.Id == dotMoiId);

        // Đủ điều kiện: có thể đăng ký, đợt mở cùng cơ sở xuất hiện.
        await DatTrangThaiAsync(svCuId, TrangThaiSVTrongDot.PHAI_LAM_LAI);
        var duocPhep = await lt.Doc<LamLaiKiemTraItem>(await sv.GetAsync(url, Ct));
        Assert.True(duocPhep.CoTheDangKy);
        Assert.Null(duocPhep.LyDo);
        Assert.Contains(duocPhep.DotMo, d => d.Id == dotMoiId);

        // Người khác (PĐT) không xem được điều kiện của SV này.
        Assert.False((await c.Pdt.GetAsync(url, Ct)).IsSuccessStatusCode);
    }

    [Fact]
    public async Task PĐT_thay_ho_so_lam_lai_trong_dot_kem_lien_ket_ho_so_cu()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svCuId = c.SVIds[0];
        var sinhVienId = await SinhVienIdAsync(svCuId);
        var sv = await lt.Login(await SinhVienMau.TenDangNhapAsync(factory, sinhVienId, Ct));
        await DatTrangThaiAsync(svCuId, TrangThaiSVTrongDot.PHAI_LAM_LAI);
        await DatHanToiDaAsync(sinhVienId, DateOnly.FromDateTime(DateTime.UtcNow).AddYears(2));
        var dotMoiId = await TaoDotMoAsync();
        var moiId = await lt.Doc<long>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{svCuId}/dang-ky-lam-lai",
            new DangKyLamLaiRequest(dotMoiId), Json, Ct));

        var ds = await lt.Doc<List<HoSoLamLaiItem>>(await c.Pdt.GetAsync($"/api/v1/dot-datn/{dotMoiId}/ho-so-lam-lai", Ct));
        var dong = Assert.Single(ds);
        Assert.Equal(moiId, dong.Id);
        Assert.Equal(svCuId, dong.HoSoTruocId);
        Assert.Equal(1, dong.LanLamLai);
        Assert.Equal(TrangThaiSVTrongDot.CHO_XET, dong.TrangThai);
        Assert.NotEqual(dotMoiId, dong.DotCuId);

        // Sinh viên không xem danh sách của PĐT.
        Assert.False((await sv.GetAsync($"/api/v1/dot-datn/{dotMoiId}/ho-so-lam-lai", Ct)).IsSuccessStatusCode);
    }

    private async Task<long> SinhVienIdAsync(long svTrongDotId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.AsNoTracking()
            .Where(x => x.Id == svTrongDotId).Select(x => x.SinhVienId).SingleAsync(Ct);
    }

    private async Task DatTrangThaiAsync(long svTrongDotId, TrangThaiSVTrongDot trangThai)
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == svTrongDotId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, trangThai), Ct);
    }

    private async Task DatHanToiDaAsync(long sinhVienId, DateOnly hanToiDa)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tt = await db.ThongTinTienDoSV.SingleOrDefaultAsync(x => x.SinhVienId == sinhVienId, Ct);
        if (tt is null)
        {
            db.ThongTinTienDoSV.Add(new ThongTinTienDoSV { SinhVienId = sinhVienId, KyCuoiKeHoach = "2027.1", HanToiDa = hanToiDa,
                DungTienDo = true, DongBoLuc = DateTime.UtcNow, NguonDongBo = "test" });
        }
        else
        {
            tt.HanToiDa = hanToiDa;
        }
        await db.SaveChangesAsync(Ct);
    }

    /// <summary>Đợt mới đang mở (mặc định cơ sở chính – TP.HCM) để SV đăng ký làm lại.</summary>
    private async Task<long> TaoDotMoAsync(long coSoId = 2, string? maDot = null)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var dot = new DotDATN
        {
            CoSoId = coSoId, MaDot = maDot ?? $"LL-{Guid.NewGuid():N}"[..15], TenDot = "Đợt làm lại test", NamHoc = "2027-2028",
            HocKy = 1, NgayBatDau = DateOnly.FromDateTime(DateTime.UtcNow), SoTuan = 12,
            NgayNopQuyenHan = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(90), TrangThai = TrangThaiDot.Mo,
        };
        db.DotDATN.Add(dot);
        await db.SaveChangesAsync(Ct);
        return dot.Id;
    }
}
