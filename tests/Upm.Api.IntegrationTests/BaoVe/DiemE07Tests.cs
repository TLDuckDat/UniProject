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
/// Phần 12.2 · E07: SV vắng không lý do có DiemDATN điểm bảo vệ 0 (KHÔNG ĐẠT); tạo bù cho hồ sơ cũ thiếu bản ghi, idempotent.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class DiemE07Tests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task E07_vang_khong_ly_do_tao_DiemDATN_bao_ve_0_va_KHONG_DAT()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var svId = c.SVIds[0];
        await VangKhongLyDoAsync(lt, c, hd);

        await using var scope = factory.CreateScope();
        var diem = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DiemDATN.AsNoTracking()
            .SingleAsync(x => x.SVTrongDotId == svId, Ct);
        Assert.Equal(0m, diem.DiemBaoVe);
        Assert.False(diem.Dat);
    }

    [Fact]
    public async Task Tao_bu_DiemDATN_cho_ho_so_E07_thieu_diem_va_chay_lai_khong_tao_them()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var svId = c.SVIds[0];
        await VangKhongLyDoAsync(lt, c, hd);

        // Giả lập hồ sơ cũ: đã KHONG_DAT do E07 nhưng chưa có bản ghi điểm.
        await using (var scope = factory.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DiemDATN
                .Where(x => x.SVTrongDotId == svId).ExecuteDeleteAsync(Ct);
        }

        var lan1 = await lt.Doc<TaoBuDiemE07Ket>(await c.Pdt.PostAsync($"/api/v1/dot-datn/{c.DotId}/diem/tao-bu-e07", null, Ct));
        Assert.Equal(1, lan1.SoTaoMoi);
        Assert.Single(lan1.MaSV);

        var lan2 = await lt.Doc<TaoBuDiemE07Ket>(await c.Pdt.PostAsync($"/api/v1/dot-datn/{c.DotId}/diem/tao-bu-e07", null, Ct));
        Assert.Equal(0, lan2.SoTaoMoi);

        await using var check = factory.CreateScope();
        Assert.Equal(1, await check.ServiceProvider.GetRequiredService<UpmDbContext>().DiemDATN.CountAsync(x => x.SVTrongDotId == svId, Ct));
    }

    [Fact]
    public async Task Tao_bu_diem_can_quyen_chot_diem()
    {
        var (lt, c, _) = await ChuanBiAsync();
        var sv = await lt.Login("sv.6551019004");
        var res = await sv.PostAsync($"/api/v1/dot-datn/{c.DotId}/diem/tao-bu-e07", null, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    /// <summary>Mở phiên rồi PĐT ghi vắng không lý do (E07) cho SV đầu tiên của Hội đồng.</summary>
    private async Task VangKhongLyDoAsync(LichBaoVeTests lt, LichBaoVeTests.Ngu c, HoiDongItem hd)
    {
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), Json, Ct));
        var lichId = await LichCuaHdAsync(hd.Id);
        await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/vang",
            new GhiVangRequest(CoLyDo: false), Json, Ct));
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
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-E7-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var phong = await lt.TaoPhongAsync("E7");
        var ngay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(7);
        var goiY = await lt.Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], ngay, 1, 2, 2), Json, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        return (lt, c, hd);
    }
}
