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

    /// <summary>Đợt mới đang mở ở cơ sở HN (để SV đăng ký làm lại).</summary>
    private async Task<long> TaoDotMoAsync()
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var dot = new DotDATN
        {
            CoSoId = 1, MaDot = $"LL-{Guid.NewGuid():N}"[..15], TenDot = "Đợt làm lại test", NamHoc = "2027-2028",
            HocKy = 1, NgayBatDau = DateOnly.FromDateTime(DateTime.UtcNow), SoTuan = 12,
            NgayNopQuyenHan = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(90), TrangThai = TrangThaiDot.Mo,
        };
        db.DotDATN.Add(dot);
        await db.SaveChangesAsync(Ct);
        return dot.Id;
    }
}
