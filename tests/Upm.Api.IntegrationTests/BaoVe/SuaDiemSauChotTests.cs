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
/// Phần 12.6 · Sửa điểm sau chốt (F06): chỉ PĐT; bắt buộc số QĐ và lý do; tạo QĐ sửa điểm; không được đổi đạt/không đạt.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class SuaDiemSauChotTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sua_diem_sau_chot_chi_PDT_co_so_quyet_dinh_va_ly_do()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        await DatDiemDaChotAsync(svId);
        var url = $"/api/v1/dot-datn/{c.DotId}/diem/{svId}/sua-sau-chot";
        var ctClient = await lt.Login(await MaGvChuTichAsync(c));

        // Không phải PĐT: 403.
        var voiCt = await ctClient.PostAsJsonAsync(url, new SuaDiemSauChotRequest("QĐ-1", DateOnly.FromDateTime(DateTime.UtcNow), "Sửa", 8m, null, 7.5m), Json, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, voiCt.StatusCode);

        // Thiếu lý do: 422.
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync(url,
            new SuaDiemSauChotRequest("QĐ-1", DateOnly.FromDateTime(DateTime.UtcNow), " ", 8m, null, 7.5m), Json, Ct), "UPM_F06_THIEU_LY_DO");

        // PĐT: có số QĐ và lý do → sửa điểm bảo vệ, tạo QĐ sửa điểm.
        var sua = await lt.Doc<DiemDATNItem>(await c.Pdt.PostAsJsonAsync(url,
            new SuaDiemSauChotRequest("QĐ-SD-001", DateOnly.FromDateTime(DateTime.UtcNow), "Nhập sai điểm bảo vệ", 8m, null, 7.5m), Json, Ct));
        Assert.Equal(7.5m, sua.DiemBaoVe);
        Assert.NotNull(sua.QuyetDinhSuaDiemId);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var qd = await db.QuyetDinh.AsNoTracking().SingleAsync(x => x.Id == sua.QuyetDinhSuaDiemId, Ct);
        Assert.Equal(LoaiQuyetDinh.SuaDiem, qd.LoaiQD);
        Assert.Equal("QĐ-SD-001", qd.SoQuyetDinh);
    }

    [Fact]
    public async Task Sua_diem_lam_doi_dat_khong_dat_bi_tu_choi()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        await DatDiemDaChotAsync(svId);
        var url = $"/api/v1/dot-datn/{c.DotId}/diem/{svId}/sua-sau-chot";

        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync(url,
            new SuaDiemSauChotRequest("QĐ-SD-002", DateOnly.FromDateTime(DateTime.UtcNow), "Thử đổi kết quả", 0m, 0m, 0m), Json, Ct),
            "UPM_SUA_DIEM_DOI_KET_QUA");
    }

    /// <summary>Gắn một bản ghi DiemDATN đã chốt (ĐẠT) cho SV, dùng RuleSet có sẵn trong dữ liệu mẫu.</summary>
    private async Task DatDiemDaChotAsync(long svTrongDotId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var rs = await db.RuleSet.AsNoTracking().OrderBy(x => x.Id).FirstAsync(Ct);
        var gv = await db.GiangVien.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).FirstAsync(Ct);
        db.DiemDATN.Add(new DiemDATN
        {
            SVTrongDotId = svTrongDotId, RuleSetId = rs.Id, RuleVersion = rs.MaRuleSet,
            DiemGVHD = 8m, DiemGVDD = 8m, DiemKhac = null, DiemQuaTrinh = 8m, DiemBaoVe = 8m,
            TrongSoQT = 0.3m, TrongSoHD = 0.7m, DiemTong = 8m, DiemChu = "B+", DiemHe4 = 3.5m, Dat = true,
            ChotLuc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(Ct);
    }

    private async Task<string> MaGvChuTichAsync(LichBaoVeTests.Ngu c)
    {
        await using var scope = factory.CreateScope();
        var ma = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien.AsNoTracking()
            .OrderBy(x => x.Id).Select(x => x.MaGV).FirstAsync(Ct);
        return ma.ToLowerInvariant();
    }
}
