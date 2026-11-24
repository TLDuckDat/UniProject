using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Common;
using Upm.Application.TotNghiep;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>Phần 13.2 · Đẩy xét tốt nghiệp: G02 (GPA cuối ≥ 2,00, ưu tiên GPA chính thức) và G01 (bản cuối trong Thư viện).</summary>
[Collection(SharedApiFixture.Name)]
public sealed class XetTotNghiepTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task G02_va_G01_quyet_dinh_du_dieu_kien_day_xet_tot_nghiep()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        var url = $"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep";
        await DatTrangThaiDatAsync(svId);

        // G02: GPA chính thức dưới 2,00 → không đạt.
        await DatGpaChinhThucAsync(svId, 1.5m);
        var sv1 = (await lt.Doc<List<DuKienTotNghiepItem>>(await c.Pdt.GetAsync(url, Ct))).Single(x => x.SVTrongDotId == svId);
        Assert.False(sv1.GpaDat);
        Assert.False(sv1.DuDieuKienDayXet);

        // G02 đạt nhưng G01: chưa có bản cuối → chưa đủ điều kiện.
        await DatGpaChinhThucAsync(svId, 2.5m);
        var sv2 = (await lt.Doc<List<DuKienTotNghiepItem>>(await c.Pdt.GetAsync(url, Ct))).Single(x => x.SVTrongDotId == svId);
        Assert.True(sv2.GpaDat);
        Assert.False(sv2.BanCuoiDaNop);
        Assert.False(sv2.DuDieuKienDayXet);

        // Bản cuối đã được Thư viện tiếp nhận → đủ điều kiện.
        await ThemBanCuoiAsync(svId);
        var sv3 = (await lt.Doc<List<DuKienTotNghiepItem>>(await c.Pdt.GetAsync(url, Ct))).Single(x => x.SVTrongDotId == svId);
        Assert.True(sv3.BanCuoiDaNop);
        Assert.True(sv3.DuDieuKienDayXet);
    }

    [Fact]
    public async Task Sinh_vien_khong_xem_duoc_danh_sach_xet_tot_nghiep()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var sv = await lt.Login("sv.6551019004");
        var res = await sv.GetAsync($"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    /// <summary>P2.1a: đẩy xét ghi lượt, đánh dấu SV đã đẩy, cảnh báo khi đẩy lại, xác nhận thì ghi lượt mới; không đổi trạng thái.</summary>
    [Fact]
    public async Task P21a_day_xet_ghi_luot_danh_dau_SV_canh_bao_day_lai_va_khong_doi_trang_thai()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        var url = $"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep";
        await DatTrangThaiDatAsync(svId);
        await DatGpaChinhThucAsync(svId, 3.0m);
        await ThemBanCuoiAsync(svId);

        var luot1 = await lt.Doc<LuotDayXetItem>(await c.Pdt.PostAsJsonAsync($"{url}/day-xet", new DayXetRequest([svId], false), Json, Ct));
        Assert.Equal(1, luot1.SoSinhVien);
        Assert.Equal(TrangThaiSVTrongDot.DAT, await TrangThaiAsync(svId)); // đẩy xét không đổi trạng thái hồ sơ

        var sv = (await lt.Doc<List<DuKienTotNghiepItem>>(await c.Pdt.GetAsync(url, Ct))).Single(x => x.SVTrongDotId == svId);
        Assert.True(sv.DaDayXet);
        Assert.NotNull(sv.NgayDayXetGanNhat);

        // Đẩy lại SV đã đẩy mà chưa xác nhận: cảnh báo, không ghi lượt.
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync($"{url}/day-xet", new DayXetRequest([svId], false), Json, Ct), "UPM_DAY_XET_DA_DAY");
        Assert.Single(await lt.Doc<List<LuotDayXetItem>>(await c.Pdt.GetAsync($"{url}/luot", Ct)));

        // Xác nhận đẩy lại: ghi lượt thứ hai, mới nhất đứng đầu.
        var luot2 = await lt.Doc<LuotDayXetItem>(await c.Pdt.PostAsJsonAsync($"{url}/day-xet", new DayXetRequest([svId], true), Json, Ct));
        var luots = await lt.Doc<List<LuotDayXetItem>>(await c.Pdt.GetAsync($"{url}/luot", Ct));
        Assert.Equal(2, luots.Count);
        Assert.Equal(luot2.Id, luots[0].Id);

        // Xuất xlsx của lượt: có đúng MSSV của SV đã đẩy.
        var res = await c.Pdt.GetAsync($"{url}/luot/{luot1.Id}/xlsx", Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        using var ms = new MemoryStream(await res.Content.ReadAsByteArrayAsync(Ct));
        using var wb = new XLWorkbook(ms);
        Assert.Equal(sv.MaSV, wb.Worksheets.First().Cell(2, 2).GetString());
        Assert.True(wb.Worksheets.First().Cell(3, 2).IsEmpty());
    }

    /// <summary>P2.1a: SV chưa đủ điều kiện không được đẩy; không chọn SV nào thì không ghi; giảng viên không đẩy được.</summary>
    [Fact]
    public async Task P21a_SV_chua_du_dieu_kien_va_giang_vien_khong_day_xet_duoc()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var svId = c.SVIds[0];
        var url = $"/api/v1/dot-datn/{c.DotId}/xet-tot-nghiep";
        await DatTrangThaiDatAsync(svId);
        await DatGpaChinhThucAsync(svId, 1.5m); // dưới 2,00 → không đủ điều kiện (G02)

        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync($"{url}/day-xet", new DayXetRequest([svId], false), Json, Ct), "UPM_DAY_XET_KHONG_DU_DK");
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync($"{url}/day-xet", new DayXetRequest([], false), Json, Ct), "UPM_DAY_XET_CHUA_CHON");
        Assert.Empty(await lt.Doc<List<LuotDayXetItem>>(await c.Pdt.GetAsync($"{url}/luot", Ct)));

        var gv = await lt.Login("gv001");
        Assert.Equal(HttpStatusCode.Forbidden, (await gv.PostAsJsonAsync($"{url}/day-xet", new DayXetRequest([svId], false), Json, Ct)).StatusCode);
    }

    private async Task<TrangThaiSVTrongDot> TrangThaiAsync(long svId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == svId)
            .Select(x => x.TrangThai).SingleAsync(Ct);
    }

    private async Task DatTrangThaiDatAsync(long svId)
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == svId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, TrangThaiSVTrongDot.DAT), Ct);
    }

    /// <summary>Đặt GPA chính thức của sinh viên (ThongTinTienDoSV): thêm dòng nếu chưa có.</summary>
    private async Task DatGpaChinhThucAsync(long svTrongDotId, decimal gpa)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var svId = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == svTrongDotId).Select(x => x.SinhVienId).SingleAsync(Ct);
        var tt = await db.ThongTinTienDoSV.SingleOrDefaultAsync(x => x.SinhVienId == svId, Ct);
        if (tt is null)
        {
            db.ThongTinTienDoSV.Add(new ThongTinTienDoSV
            {
                SinhVienId = svId, KyCuoiKeHoach = "2027.1", HanToiDa = new DateOnly(2030, 1, 1), DungTienDo = true,
                DongBoLuc = DateTime.UtcNow, NguonDongBo = "test", GpaChinhThuc = gpa,
            });
        }
        else
        {
            tt.GpaChinhThuc = gpa;
        }
        await db.SaveChangesAsync(Ct);
    }

    private async Task ThemBanCuoiAsync(long svId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem { TenGoc = "ban-cuoi.pdf", ContentType = "application/pdf", KichThuocByte = 10, DuongDan = "test/ban-cuoi.pdf", HashSHA256 = new string('b', 64) };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        var pb = new PhienBanQuyen { SVTrongDotId = svId, SoPhienBan = 97, LoaiBan = LoaiBanQuyen.BanCuoi, FileId = tep.Id,
            HashSHA256 = new string('b', 64), KichThuocByte = 10, NgayNop = DateTime.UtcNow, NopQuaHan = false, LaBanBaoVe = false };
        db.PhienBanQuyen.Add(pb);
        await db.SaveChangesAsync(Ct);
        var nguoi = await db.TaiKhoan.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).FirstAsync(Ct);
        db.LuuTruThuVien.Add(new LuuTruThuVien { PhienBanQuyenId = pb.Id, NguoiNhanId = nguoi, NgayNhan = DateTime.UtcNow, MaLuuTru = "LTV-TEST-" + svId });
        await db.SaveChangesAsync(Ct);
    }
}
