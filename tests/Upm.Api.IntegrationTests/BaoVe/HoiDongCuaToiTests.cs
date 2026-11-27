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
/// «Hội đồng &amp; bảo vệ» của giảng viên: <c>GET hoi-dong/cua-toi</c> trả Hội đồng mình là thành viên CÒN HIỆU LỰC kèm chức danh.
/// Phạm vi theo tư cách thành viên (không theo quyền vai trò): người ngoài không thấy, thành viên bị thay (E04) mất quyền xem.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class HoiDongCuaToiTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Url = "/api/v1/hoi-dong/cua-toi";

    [Fact]
    public async Task Thanh_vien_thay_hoi_dong_cua_minh_kem_chuc_danh_va_ten_dot()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-CT-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var thuKy = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ThuKy);

        var gvThuKy = await lt.Login(await MaGvAsync(thuKy.GiangVienId));
        var ds = await lt.Doc<List<HoiDongCuaToiItem>>(await gvThuKy.GetAsync(Url, Ct));
        var cuaToi = Assert.Single(ds, x => x.HoiDong.Id == hd.Id);

        Assert.Equal(ChucDanhHoiDong.ThuKy, cuaToi.ChucDanhCuaToi);
        Assert.Equal(thuKy.Id, cuaToi.ThanhVienIdCuaToi);
        Assert.Equal(TrangThaiHoiDong.DaDuyet, cuaToi.HoiDong.TrangThai);
        Assert.Equal(3, cuaToi.HoiDong.ThanhViens.Count(t => t.DangHieuLuc));
        Assert.False(string.IsNullOrEmpty(cuaToi.TenDot));
    }

    [Fact]
    public async Task Nguoi_ngoai_hoi_dong_khong_thay_tai_khoan_khong_gan_giang_vien_nhan_rong()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-NG-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);

        // GV004 không thuộc Hội đồng này.
        var gvNgoai = await lt.Login("gv004");
        var dsNgoai = await lt.Doc<List<HoiDongCuaToiItem>>(await gvNgoai.GetAsync(Url, Ct));
        Assert.DoesNotContain(dsNgoai, x => x.HoiDong.Id == hd.Id);

        // PĐT (có quyền quản lý đợt nhưng không gắn giảng viên): rỗng – trang này không phải lối vào quản lý.
        Assert.Empty(await lt.Doc<List<HoiDongCuaToiItem>>(await c.Pdt.GetAsync(Url, Ct)));
    }

    [Fact]
    public async Task E04_thanh_vien_bi_thay_khong_con_thay_nguoi_thay_the_thay_ngay()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-TT-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var uyVien = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        var maCu = await MaGvAsync(uyVien.GiangVienId);
        var gvMoiId = await GiangVienIdAsync("GV004");

        await lt.Doc<HoiDongItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/thay-thanh-vien",
            new ThayThanhVienRequest(uyVien.Id, gvMoiId, "Bận công tác đột xuất", $"QD-TT-{Guid.NewGuid():N}"[..20],
                DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))), Json, Ct));

        var cu = await lt.Doc<List<HoiDongCuaToiItem>>(await (await lt.Login(maCu)).GetAsync(Url, Ct));
        Assert.DoesNotContain(cu, x => x.HoiDong.Id == hd.Id);

        var moi = await lt.Doc<List<HoiDongCuaToiItem>>(await (await lt.Login("gv004")).GetAsync(Url, Ct));
        var cuaToi = Assert.Single(moi, x => x.HoiDong.Id == hd.Id);
        Assert.Equal(ChucDanhHoiDong.UyVien, cuaToi.ChucDanhCuaToi);
        Assert.NotEqual(uyVien.Id, cuaToi.ThanhVienIdCuaToi);
    }

    private async Task<string> MaGvAsync(long giangVienId)
    {
        await using var scope = factory.CreateScope();
        var ma = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.Id == giangVienId).Select(x => x.MaGV).SingleAsync(Ct);
        return ma.ToLowerInvariant();
    }

    private async Task<long> GiangVienIdAsync(string maGv)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.MaGV == maGv).Select(x => x.Id).SingleAsync(Ct);
    }
}
