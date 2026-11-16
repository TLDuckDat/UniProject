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
/// Phần 12.7 · Quy tắc chốt qua API: T15/E08 (trực tuyến: thành viên chưa đồng ý thì không chốt được),
/// và thành viên vắng mặt (điểm danh lúc mở phiên) không cần nộp phiếu, chốt vẫn được.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class ChotDiemRuleTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Hoi_dong_truc_tuyen_co_thanh_vien_chua_dong_y_thi_khong_chot_duoc()
    {
        var (lt, c, hd) = await ChuanBiAsync(["GV001", "GV002", "GV003"]);
        var lichId = await LichCuaHdAsync(hd.Id);
        var svId = c.SVIds[0];
        await DatHinhThucTrucTuyenAsync(hd.Id, "https://ghi-hinh.example/hd");
        foreach (var tv in hd.ThanhViens)
        {
            await DatDongYTrucTuyenAsync(tv.Id, true);
        }
        await MoPhienVaNopPhieuAsync(lt, c, hd, lichId, vangId: null);
        await ChuanBiDiemQuaTrinhAsync(svId, hd.ThanhViens[0].GiangVienId);

        // Sau khi mở phiên, một thành viên rút đồng ý: không chốt được (E08, T15).
        var rutDongY = hd.ThanhViens[0];
        await DatDongYTrucTuyenAsync(rutDongY.Id, false);
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsync($"/api/v1/hoi-dong/{hd.Id}/chot-diem", null, Ct), "UPM_CHOT_KHONG_DU_DIEU_KIEN");

        // Thành viên đồng ý lại: chốt được.
        await DatDongYTrucTuyenAsync(rutDongY.Id, true);
        var kq = await lt.Doc<ChotDiemKetQua>(await c.Pdt.PostAsync($"/api/v1/hoi-dong/{hd.Id}/chot-diem", null, Ct));
        Assert.Single(kq.SinhVien);
    }

    [Fact]
    public async Task Thanh_vien_vang_mat_khong_can_nop_phieu_va_van_chot_duoc()
    {
        var (lt, c, hd) = await ChuanBiAsync(["GV001", "GV002", "GV003", "GV004"]);
        var lichId = await LichCuaHdAsync(hd.Id);
        var svId = c.SVIds[0];
        var vang = hd.ThanhViens.Last(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        await MoPhienVaNopPhieuAsync(lt, c, hd, lichId, vangId: vang.Id);
        await ChuanBiDiemQuaTrinhAsync(svId, hd.ThanhViens[0].GiangVienId);

        var kq = await lt.Doc<ChotDiemKetQua>(await c.Pdt.PostAsync($"/api/v1/hoi-dong/{hd.Id}/chot-diem", null, Ct));
        Assert.Single(kq.SinhVien);
        await using var scope = factory.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DiemDATN.CountAsync(x => x.SVTrongDotId == svId, Ct));
    }

    /// <summary>Mở phiên (điểm danh: người có vangId vắng) rồi các thành viên có mặt nhập và nộp phiếu.</summary>
    private async Task MoPhienVaNopPhieuAsync(LichBaoVeTests lt, LichBaoVeTests.Ngu c, HoiDongItem hd, long lichId, long? vangId)
    {
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, tv.Id != vangId)).ToList()), Json, Ct));
        foreach (var tv in hd.ThanhViens.Where(t => t.Id != vangId))
        {
            var client = await lt.Login(await MaGvAsync(tv.GiangVienId));
            var url = $"/api/v1/lich-bao-ve/{lichId}/phieu/cua-toi";
            await lt.Doc<PhieuDiemItem>(await client.PutAsJsonAsync(url, new LuuPhieuDiemRequest(8m, "Nhận xét đầy đủ"), Json, Ct));
            await lt.Doc<PhieuDiemItem>(await client.PostAsync($"{url}/nop", null, Ct));
        }
    }

    private async Task DatHinhThucTrucTuyenAsync(long hoiDongId, string link)
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UpmDbContext>().HoiDong.Where(x => x.Id == hoiDongId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.HinhThuc, HinhThucBaoVe.TrucTuyen).SetProperty(x => x.LinkGhiHinh, link), Ct);
    }

    private async Task DatDongYTrucTuyenAsync(long thanhVienId, bool dongY)
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UpmDbContext>().ThanhVienHoiDong.Where(x => x.Id == thanhVienId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DongYTrucTuyen, (bool?)dongY), Ct);
    }

    private async Task ChuanBiDiemQuaTrinhAsync(long svTrongDotId, long giangVienId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem { TenGoc = "quyen-rule.pdf", ContentType = "application/pdf", KichThuocByte = 10, DuongDan = "test/quyen-rule.pdf", HashSHA256 = new string('c', 64) };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        var pb = new PhienBanQuyen { SVTrongDotId = svTrongDotId, SoPhienBan = 96, LoaiBan = LoaiBanQuyen.NopQuyen, FileId = tep.Id,
            HashSHA256 = new string('c', 64), KichThuocByte = 10, NgayNop = DateTime.UtcNow, NopQuaHan = false, LaBanBaoVe = true };
        db.PhienBanQuyen.Add(pb);
        await db.SaveChangesAsync(Ct);
        db.KetQuaDocDuyet.Add(new KetQuaDocDuyet { SVTrongDotId = svTrongDotId, PhienBanQuyenId = pb.Id, GVDDId = giangVienId,
            VongDoc = 1, KetQua = KetQuaDocDuyetLoai.DongY, DiemGVDD = 7.0m, NgayQuyet = DateTime.UtcNow });
        db.YKienGVHD.Add(new YKienGVHD { SVTrongDotId = svTrongDotId, GiangVienId = giangVienId, DongY = true, DiemGVHD = 8.0m, NgayCho = DateTime.UtcNow });
        await db.SaveChangesAsync(Ct);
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

    private async Task<(LichBaoVeTests Lt, LichBaoVeTests.Ngu C, HoiDongItem Hd)> ChuanBiAsync(string[] maGv)
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-CR-{Guid.NewGuid():N}"[..12], maGv);
        var phong = await lt.TaoPhongAsync("CR");
        var ngay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(7);
        var goiY = await lt.Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], ngay, 1, 2, 2), Json, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        return (lt, c, hd);
    }
}
