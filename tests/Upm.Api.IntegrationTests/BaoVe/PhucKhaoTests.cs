using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// Phần 12.6 · Phúc khảo (F05): chỉ SV chính chủ, sau khi có điểm đã chốt; tạo đơn PhucKhao chờ xử lý; không tự sửa điểm.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class PhucKhaoTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Phuc_khao_chi_sv_chinh_chu_sau_chot_va_khong_tu_sua_diem()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svTrongDotId = c.SVIds[0];
        var url = $"/api/v1/diem/{svTrongDotId}/phuc-khao";
        var svClient = await lt.Login(await TenDangNhapSvAsync(svTrongDotId));

        // Chưa có điểm đã chốt: chưa phúc khảo được.
        await LichBaoVeTests.AssertLoiAsync(await svClient.PostAsJsonAsync(url, new { NoiDung = "Xin phúc khảo" }, Json, Ct), "UPM_DIEM_CHUA_CHOT");

        await DatDiemDaChotAsync(svTrongDotId);

        // Người không phải chính chủ (PĐT) không gửi được.
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync(url, new { NoiDung = "Thay SV" }, Json, Ct), "UPM_PERMISSION_DENIED");

        // SV chính chủ gửi đơn; lần hai khi còn đơn chờ bị chặn.
        var donId = await lt.Doc<long>(await svClient.PostAsJsonAsync(url, new { NoiDung = "Đề nghị phúc khảo điểm bảo vệ" }, Json, Ct));
        await LichBaoVeTests.AssertLoiAsync(await svClient.PostAsJsonAsync(url, new { NoiDung = "Gửi lại" }, Json, Ct), "UPM_PHUC_KHAO_DANG_CHO_XU_LY");

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var don = await db.DonTu.AsNoTracking().SingleAsync(x => x.Id == donId, Ct);
        Assert.Equal(LoaiDon.PhucKhao, don.LoaiDon);
        Assert.Equal(TrangThaiDonTu.ChoXuLy, don.TrangThai);

        // Điểm không đổi (phúc khảo chỉ tạo đơn).
        var diem = await db.DiemDATN.AsNoTracking().SingleAsync(x => x.SVTrongDotId == svTrongDotId, Ct);
        Assert.Equal(8m, diem.DiemBaoVe);
        Assert.Null(diem.QuyetDinhSuaDiemId);
    }

    private async Task<string> TenDangNhapSvAsync(long svTrongDotId)
    {
        await using var scope = factory.CreateScope();
        var svId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.Id == svTrongDotId).Select(x => x.SinhVienId).SingleAsync(Ct);
        return await SinhVienMau.TenDangNhapAsync(factory, svId, Ct);
    }

    private async Task DatDiemDaChotAsync(long svTrongDotId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var rs = await db.RuleSet.AsNoTracking().OrderBy(x => x.Id).FirstAsync(Ct);
        db.DiemDATN.Add(new DiemDATN
        {
            SVTrongDotId = svTrongDotId, RuleSetId = rs.Id, RuleVersion = rs.MaRuleSet,
            DiemGVHD = 8m, DiemGVDD = 8m, DiemKhac = null, DiemQuaTrinh = 8m, DiemBaoVe = 8m,
            TrongSoQT = 0.3m, TrongSoHD = 0.7m, DiemTong = 8m, DiemChu = "B+", DiemHe4 = 3.5m, Dat = true,
            ChotLuc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(Ct);
    }
}
