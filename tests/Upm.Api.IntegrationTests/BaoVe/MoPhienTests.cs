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
/// UC-4 · Mở phiên và ghi vắng (Phần 11.5): E02 quorum, E12 (K1 tại ngày bảo vệ → T15, D15 xét riêng từng SV),
/// E06 (vắng có lý do → T16 với minh chứng), E07 (vắng không lý do → điểm 0 → KHONG_DAT → PHAI_LAM_LAI).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class MoPhienTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task E02_thieu_uy_vien_khong_mo_phien_va_du_nguoi_thi_mo_duoc()
    {
        var (lt, c, hd, _) = await ChuanBiAsync(soSV: 1);

        var thieu = await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: false)), Json, Ct);
        await LichBaoVeTests.AssertLoiAsync(thieu, "UPM_E02_KHONG_DU_NGUOI");

        var mo = await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));
        Assert.Equal(TrangThaiHoiDong.DaMoPhien, mo.HoiDong.TrangThai);
        Assert.All(mo.SinhVien, x => Assert.Equal("GIU_LICH", x.KetQua));
    }

    [Fact]
    public async Task E12_K1_het_hieu_luc_tai_ngay_bao_ve_rut_khoi_lich_va_D15_SV_khac_van_bao_ve()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 2);
        await new XetBaoVeTests(factory).ThemKyLuatDinhChiAsync(svIds[0]); // SV1 bị đình chỉ có hiệu lực tại ngày bảo vệ

        var mo = await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));

        Assert.Equal("RUT_KHOI_LICH_E12", mo.SinhVien.Single(x => x.SVTrongDotId == svIds[0]).KetQua);
        Assert.Equal("GIU_LICH", mo.SinhVien.Single(x => x.SVTrongDotId == svIds[1]).KetQua);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await db.SVTrongDot.Where(x => x.Id == svIds[0]).Select(x => x.TrangThai).SingleAsync(Ct));
        Assert.Equal(TrangThaiSVTrongDot.DUOC_BAO_VE, await db.SVTrongDot.Where(x => x.Id == svIds[1]).Select(x => x.TrangThai).SingleAsync(Ct));
        Assert.Equal(1, await db.LichBaoVe.CountAsync(x => x.HoiDongId == hd.Id, Ct));
    }

    [Fact]
    public async Task E07_vang_khong_ly_do_thanh_KHONG_DAT_roi_PHAI_LAM_LAI()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 1);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));
        var lichId = await LichIdAsync(svIds[0]);

        var ketQua = await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/vang",
            new GhiVangRequest(CoLyDo: false, LyDo: "Không có mặt, không liên hệ"), Json, Ct));
        Assert.Equal("VANG_KHONG_LY_DO_E07", ketQua.KetQua);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await db.SVTrongDot.Where(x => x.Id == svIds[0]).Select(x => x.TrangThai).SingleAsync(Ct));
        Assert.Equal(TrangThaiLichBaoVe.VangKhongLyDo, await db.LichBaoVe.Where(x => x.Id == lichId).Select(x => x.TrangThai).SingleAsync(Ct));
    }

    [Fact]
    public async Task E06_vang_co_ly_do_can_minh_chung_roi_HOAN_BAO_VE()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 1);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));
        var lichId = await LichIdAsync(svIds[0]);

        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/vang",
            new GhiVangRequest(CoLyDo: true, LyDo: "Ốm có giấy bác sĩ"), Json, Ct), "UPM_E06_THIEU_MINH_CHUNG");

        var tepId = await TaoMinhChungAsync(hd.Id);
        await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/vang",
            new GhiVangRequest(CoLyDo: true, LyDo: "Ốm có giấy bác sĩ", MinhChungTepId: tepId), Json, Ct));

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var hs = await db.SVTrongDot.AsNoTracking().SingleAsync(x => x.Id == svIds[0], Ct);
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, hs.TrangThai);
        Assert.NotNull(hs.NgayHanHoanBaoVe);
    }

    [Fact]
    public async Task E08_truc_tuyen_chua_du_dieu_kien_khong_mo_phien()
    {
        var (_, c, _, _) = await ChuanBiAsync(soSV: 1);
        var tv = new List<ThanhVienHoiDongRequest>
        {
            new(await GvIdAsync("GV001"), ChucDanhHoiDong.ChuTich),
            new(await GvIdAsync("GV002"), ChucDanhHoiDong.ThuKy),
            new(await GvIdAsync("GV006"), ChucDanhHoiDong.UyVien),
        };
        // Trực tuyến nhưng THIẾU link ghi hình và chưa ai đồng ý trực tuyến.
        var hd = await c.Ldk.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/hoi-dong",
            new HoiDongTaoRequest(c.KhoaId, $"HD-E08-{Guid.NewGuid():N}"[..12], "HD trực tuyến", HinhThucBaoVe.TrucTuyen, null, tv), Json, Ct);
        var hdItem = await hd.Content.ReadFromJsonAsync<HoiDongItem>(Json, Ct);
        await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hdItem!.Id}/quyet-dinh",
            new GhiNhanQuyetDinhHoiDongRequest($"QD-E08-{Guid.NewGuid():N}"[..20], DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)), null, null), Json, Ct);

        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hdItem.Id}/mo-phien",
            new MoPhienRequest(hdItem.ThanhViens.Select(x => new ThamDuRequest(x.Id, true)).ToList()), Json, Ct), "UPM_E08_TRUC_TUYEN_CHUA_DU");
    }

    private async Task<long> GvIdAsync(string maGV)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.MaGV == maGV).Select(x => x.Id).SingleAsync(Ct);
    }

    // ------------------------------------------------------------------ Trợ giúp

    /// <summary>Điểm danh: CT và TK luôn có mặt; ủy viên có mặt theo cờ.</summary>
    private static List<ThamDuRequest> ThamDu(HoiDongItem hd, bool uyVienCoMat) =>
        hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, tv.ChucDanh != ChucDanhHoiDong.UyVien || uyVienCoMat)).ToList();

    /// <summary>Đợt có SV DUOC_BAO_VE đã xếp lịch vào một Hội đồng có QĐ (qua đúng API của 11.4).</summary>
    private async Task<(LichBaoVeTests Lt, LichBaoVeTests.Ngu C, HoiDongItem Hd, long[] SvIds)> ChuanBiAsync(int soSV)
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-MP-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV006"]);
        var phong = await lt.TaoPhongAsync("MP");
        var ngay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(7);
        var goiY = await lt.Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], ngay, 1, 2, 2), Json, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        return (lt, c, hd, c.SVIds);
    }

    private async Task<long> LichIdAsync(long svId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().LichBaoVe
            .Where(x => x.SVTrongDotId == svId).Select(x => x.Id).SingleAsync(Ct);
    }

    /// <summary>Tệp minh chứng gắn vào QĐ thành lập của Hội đồng (PĐT có quyền xem theo cơ sở).</summary>
    private async Task<long> TaoMinhChungAsync(long hoiDongId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem
        {
            TenGoc = "minh-chung.pdf",
            ContentType = "application/pdf",
            KichThuocByte = 16,
            DuongDan = $"test/{Guid.NewGuid():N}.pdf",
            HashSHA256 = new string('a', 64),
        };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        var qd = await db.QuyetDinh.SingleAsync(x => x.DoiTuongs.Any(d => d.HoiDongId == hoiDongId), Ct);
        qd.FileScanId = tep.Id;
        await db.SaveChangesAsync(Ct);
        return tep.Id;
    }
}
