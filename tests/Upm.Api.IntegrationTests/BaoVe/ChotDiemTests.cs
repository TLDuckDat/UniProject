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
/// Phần 12.5 · Chốt điểm (PĐT): chặn khi thiếu phiếu (F04) hoặc chênh lệch chưa được Chủ tịch xác nhận (E10);
/// khi đủ điều kiện: lưu DiemDATN, lịch → DaBaoVe, Hội đồng → DaChot, SV → DAT (T17 → T18).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class ChotDiemTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Chot_bi_chan_khi_thieu_phieu_va_khi_lech_chua_xac_nhan_roi_dat_khi_du_dieu_kien()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        var svId = c.SVIds[0];
        var chuTich = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ChuTich);
        var thuKy = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ThuKy);
        var uv = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        var ctClient = await lt.Login(await MaGvAsync(chuTich.GiangVienId));
        var tkClient = await lt.Login(await MaGvAsync(thuKy.GiangVienId));
        var uvClient = await lt.Login(await MaGvAsync(uv.GiangVienId));
        var pdt = c.Pdt;

        await lt.Doc<MoPhienKetQua>(await pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), Json, Ct));
        await ChuanBiDiemQuaTrinhAsync(svId, uv.GiangVienId);
        var chotUrl = $"/api/v1/hoi-dong/{hd.Id}/chot-diem";

        // F04: thư ký chưa nộp phiếu → chưa chốt được.
        await NopPhieuAsync(lt, ctClient, lichId, 8.0m);
        await NopPhieuAsync(lt, uvClient, lichId, 5.5m);
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsync(chotUrl, null, Ct), "UPM_CHOT_KHONG_DU_DIEU_KIEN");

        // E10: thư ký nộp 8,0 → chênh lệch 2,5 ≥ 2,0 nhưng Chủ tịch chưa xác nhận biên bản → vẫn chưa chốt.
        await NopPhieuAsync(lt, tkClient, lichId, 8.0m);
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsync(chotUrl, null, Ct), "UPM_CHOT_KHONG_DU_DIEU_KIEN");

        // Thư ký lập biên bản; Chủ tịch xác nhận chênh lệch; khi đó chốt được.
        var bbUrl = $"/api/v1/lich-bao-ve/{lichId}/bien-ban";
        await lt.Doc<BienBanItem>(await tkClient.PutAsJsonAsync(bbUrl, new LapBienBanRequest("Biên bản buổi bảo vệ."), Json, Ct));
        await lt.Doc<BienBanItem>(await ctClient.PostAsync($"{bbUrl}/xac-nhan", null, Ct));

        var ketQua = await lt.Doc<ChotDiemKetQua>(await pdt.PostAsync(chotUrl, null, Ct));
        Assert.Single(ketQua.SinhVien);
        Assert.True(ketQua.SinhVien[0].Dat);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(TrangThaiHoiDong.DaChot, await db.HoiDong.Where(x => x.Id == hd.Id).Select(x => x.TrangThai).SingleAsync(Ct));
        Assert.Equal(TrangThaiLichBaoVe.DaBaoVe, await db.LichBaoVe.Where(x => x.Id == lichId).Select(x => x.TrangThai).SingleAsync(Ct));
        var diem = await db.DiemDATN.AsNoTracking().SingleAsync(x => x.SVTrongDotId == svId, Ct);
        Assert.True(diem.Dat);
        Assert.Equal(TrangThaiSVTrongDot.DAT, await db.SVTrongDot.Where(x => x.Id == svId).Select(x => x.TrangThai).SingleAsync(Ct));

        // Đã chốt: chốt lại bị chặn.
        await LichBaoVeTests.AssertLoiAsync(await pdt.PostAsync(chotUrl, null, Ct), "UPM_HOI_DONG_DA_CHOT");
    }

    private async Task ChuanBiDiemQuaTrinhAsync(long svTrongDotId, long giangVienId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem { TenGoc = "quyen.pdf", ContentType = "application/pdf", KichThuocByte = 10, DuongDan = "test/quyen-chot.pdf", HashSHA256 = new string('a', 64) };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        var pb = new PhienBanQuyen { SVTrongDotId = svTrongDotId, SoPhienBan = 99, LoaiBan = LoaiBanQuyen.NopQuyen, FileId = tep.Id,
            HashSHA256 = new string('a', 64), KichThuocByte = 10, NgayNop = DateTime.UtcNow, NopQuaHan = false, LaBanBaoVe = true };
        db.PhienBanQuyen.Add(pb);
        await db.SaveChangesAsync(Ct);
        db.KetQuaDocDuyet.Add(new KetQuaDocDuyet { SVTrongDotId = svTrongDotId, PhienBanQuyenId = pb.Id, GVDDId = giangVienId,
            VongDoc = 1, KetQua = KetQuaDocDuyetLoai.DongY, DiemGVDD = 7.0m, NgayQuyet = DateTime.UtcNow });
        db.YKienGVHD.Add(new YKienGVHD { SVTrongDotId = svTrongDotId, GiangVienId = giangVienId, DongY = true, DiemGVHD = 8.0m, NgayCho = DateTime.UtcNow });
        await db.SaveChangesAsync(Ct);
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
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-CH-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var phong = await lt.TaoPhongAsync("CH");
        var ngay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(7);
        var goiY = await lt.Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], ngay, 1, 2, 2), Json, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        return (lt, c, hd);
    }
}
