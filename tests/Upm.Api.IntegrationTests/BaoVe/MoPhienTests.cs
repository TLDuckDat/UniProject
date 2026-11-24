using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.TienDo;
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

        var tepId = await TaoTepAsync("minh-chung-om.pdf");
        await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/vang",
            new GhiVangRequest(CoLyDo: true, LyDo: "Ốm có giấy bác sĩ", MinhChungTepId: tepId), Json, Ct));

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var hs = await db.SVTrongDot.AsNoTracking().SingleAsync(x => x.Id == svIds[0], Ct);
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, hs.TrangThai);
        Assert.NotNull(hs.NgayHanHoanBaoVe);

        // E06 (11.5b): minh chứng và lý do nằm ở cột riêng, không còn trong GhiChu.
        var lich = await db.LichBaoVe.AsNoTracking().SingleAsync(x => x.Id == lichId, Ct);
        Assert.Equal(tepId, lich.MinhChungVangFileId);
        Assert.Equal("Ốm có giấy bác sĩ", lich.LyDoVang);
        Assert.NotNull(lich.NgayNopMinhChung);
        Assert.Null(lich.GhiChu);
    }

    [Fact]
    public async Task E06_minh_chung_IDOR_chi_chinh_chu_PDT_cung_co_so_va_thanh_vien_HD()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 1);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));
        var lichId = await LichIdAsync(svIds[0]);
        var tepId = await TaoTepAsync("minh-chung-idor.pdf");
        await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/vang",
            new GhiVangRequest(CoLyDo: true, LyDo: "Ốm", MinhChungTepId: tepId), Json, Ct));

        await using var scopeSv = factory.CreateScope();
        var svId = await scopeSv.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.Id == svIds[0]).Select(x => x.SinhVienId).SingleAsync(Ct);
        var tenSv = await SinhVienMau.TenDangNhapAsync(factory, svId, Ct);
        var url = $"/api/v1/lich-bao-ve/{lichId}/minh-chung";

        // Được xem: SV chính chủ, PĐT cùng cơ sở, Chủ tịch/Thư ký/Ủy viên của phiên.
        Assert.Equal(HttpStatusCode.OK, (await (await lt.Login(tenSv)).GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.Pdt.GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await lt.Login("gv001")).GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await lt.Login("gv002")).GetAsync(url, Ct)).StatusCode);

        // Không được xem: SV khác, PĐT khác cơ sở, GV không thuộc Hội đồng, Giáo vụ không có quyền trên HĐ.
        var svKhac = await lt.Login("sv.6551019004");
        Assert.Equal(HttpStatusCode.Forbidden, (await svKhac.GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("pdt.phu")).GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv004")).GetAsync(url, Ct)).StatusCode);

        // Cùng một tệp qua đường chung /tep/{id} cũng bị chặn đúng quy tắc.
        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv004")).GetAsync($"/api/v1/tep/{tepId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await lt.Login("gv001")).GetAsync($"/api/v1/tep/{tepId}", Ct)).StatusCode);

        // Lịch không tồn tại hoặc chưa có minh chứng → cùng một lỗi, không lộ thông tin.
        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.GetAsync("/api/v1/lich-bao-ve/999999999/minh-chung", Ct), "UPM_TEP_NOT_FOUND");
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

    /// <summary>BA: Chủ tịch mở được phiên của CHÍNH HĐ; Ủy viên và GV ngoài HĐ thì không.</summary>
    [Fact]
    public async Task Mo_phien_Chu_tich_duoc_Uy_vien_va_GV_ngoai_HD_bi_chan()
    {
        var (lt, _, hd, _) = await ChuanBiAsync(soSV: 1);
        var url = $"/api/v1/hoi-dong/{hd.Id}/mo-phien";
        var body = new MoPhienRequest(ThamDu(hd, uyVienCoMat: true));

        // GV003 là Ủy viên của HĐ (xem ChuanBiAsync); GV004 không thuộc HĐ.
        await LichBaoVeTests.AssertLoiAsync(await (await lt.Login("gv003")).PostAsJsonAsync(url, body, Json, Ct), "UPM_PERMISSION_DENIED");
        await LichBaoVeTests.AssertLoiAsync(await (await lt.Login("gv004")).PostAsJsonAsync(url, body, Json, Ct), "UPM_PERMISSION_DENIED");

        await lt.Doc<MoPhienKetQua>(await (await lt.Login("gv001")).PostAsJsonAsync(url, body, Json, Ct));
        await using var scope = factory.CreateScope();
        var trangThai = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().HoiDong.AsNoTracking()
            .Where(x => x.Id == hd.Id).Select(x => x.TrangThai).SingleAsync(Ct);
        Assert.Equal(TrangThaiHoiDong.DaMoPhien, trangThai);
    }

    [Fact]
    public async Task Mo_phien_Thu_ky_cua_HD_duoc()
    {
        var (lt, _, hd, _) = await ChuanBiAsync(soSV: 1);
        var url = $"/api/v1/hoi-dong/{hd.Id}/mo-phien";
        await lt.Doc<MoPhienKetQua>(await (await lt.Login("gv002")).PostAsJsonAsync(url, new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));
    }

    /// <summary>BA: lịch toàn đợt chỉ PĐT, Lãnh đạo Khoa, Giáo vụ. Thành viên HĐ bị 403 (dùng "Lịch của tôi").</summary>
    [Fact]
    public async Task Lich_toan_dot_chi_PDT_LDK_GiaoVu_thanh_vien_HD_bi_403()
    {
        var (lt, c, hd, _) = await ChuanBiAsync(soSV: 1);
        var url = $"/api/v1/dot-datn/{c.DotId}/lich-bao-ve";

        Assert.Contains(await lt.Doc<List<LichBaoVeItem>>(await c.Ldk.GetAsync(url, Ct)), x => x.HoiDongId == hd.Id);
        await lt.Doc<List<LichBaoVeItem>>(await c.Pdt.GetAsync(url, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.GetAsync(url, Ct));

        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv001")).GetAsync(url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await lt.Login("gv003")).GetAsync(url, Ct)).StatusCode);
    }

    /// <summary>"Lịch của tôi": Chủ tịch và Ủy viên thấy lịch HĐ của mình; GV ngoài HĐ không thấy.</summary>
    [Fact]
    public async Task Lich_cua_toi_chi_gom_HD_con_hieu_luc_cua_nguoi_dung()
    {
        var (lt, _, hd, _) = await ChuanBiAsync(soSV: 1);
        var url = "/api/v1/lich-bao-ve/cua-toi";

        Assert.Contains(await lt.Doc<List<LichBaoVeItem>>(await (await lt.Login("gv001")).GetAsync(url, Ct)), x => x.HoiDongId == hd.Id);
        Assert.Contains(await lt.Doc<List<LichBaoVeItem>>(await (await lt.Login("gv003")).GetAsync(url, Ct)), x => x.HoiDongId == hd.Id);
        Assert.DoesNotContain(await lt.Doc<List<LichBaoVeItem>>(await (await lt.Login("gv004")).GetAsync(url, Ct)), x => x.HoiDongId == hd.Id);
    }

    // ------------------------------------------------------------------ SV nộp minh chứng (E06, 11.6-3)

    private static readonly byte[] PdfMau = "%PDF-1.4 minh chung"u8.ToArray();

    [Fact]
    public async Task SV_nop_minh_chung_chi_chinh_chu_kiem_dinh_dang_va_chi_nop_mot_lan()
    {
        var (lt, c, _, svIds) = await ChuanBiAsync(soSV: 1);
        var lichId = await LichIdAsync(svIds[0]);
        var svClient = await SvClientAsync(lt, svIds[0]);

        // SV khác không nộp được cho lịch của người khác.
        await LichBaoVeTests.AssertLoiAsync(await NopMinhChungAsync(await lt.Login("sv.6551019004"), lichId, "Ốm", PdfMau), "UPM_PERMISSION_DENIED");
        // Đuôi .pdf nhưng nội dung không phải PDF → bị từ chối theo magic bytes.
        Assert.False((await NopMinhChungAsync(svClient, lichId, "Ốm", "không phải pdf"u8.ToArray())).IsSuccessStatusCode);

        Assert.Equal(HttpStatusCode.OK, (await NopMinhChungAsync(svClient, lichId, "Ốm có giấy bác sĩ", PdfMau)).StatusCode);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var lich = await db.LichBaoVe.AsNoTracking().SingleAsync(x => x.Id == lichId, Ct);
        Assert.Equal(TrangThaiLichBaoVe.DuKien, lich.TrangThai);
        Assert.NotNull(lich.MinhChungVangFileId);
        Assert.Equal("Ốm có giấy bác sĩ", lich.LyDoVang);
        Assert.Equal(factory.Clock.Today, lich.NgayNopMinhChung);

        // Danh sách lịch của đợt báo buổi này đang có minh chứng chờ PĐT duyệt.
        var dsLich = await lt.Doc<List<LichBaoVeItem>>(await c.Pdt.GetAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve", Ct));
        Assert.True(dsLich.Single(x => x.Id == lichId).CoMinhChungChoDuyet);

        // Đã có minh chứng đang chờ → không nộp lại.
        await LichBaoVeTests.AssertLoiAsync(await NopMinhChungAsync(svClient, lichId, "Ốm", PdfMau), "UPM_MINH_CHUNG_DA_NOP");
    }

    [Fact]
    public async Task PDT_dong_y_minh_chung_SV_nop_thi_VangCoLyDo_va_HOAN_BAO_VE()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 1);
        var lichId = await LichIdAsync(svIds[0]);
        await NopMinhChungAsync(await SvClientAsync(lt, svIds[0]), lichId, "Ốm", PdfMau);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));

        await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/duyet-minh-chung",
            new DuyetMinhChungRequest(DongY: true), Json, Ct));

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(TrangThaiLichBaoVe.VangCoLyDo, await db.LichBaoVe.Where(x => x.Id == lichId).Select(x => x.TrangThai).SingleAsync(Ct));
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, await db.SVTrongDot.Where(x => x.Id == svIds[0]).Select(x => x.TrangThai).SingleAsync(Ct));
    }

    [Fact]
    public async Task PDT_tu_choi_minh_chung_giu_E07_va_PHAI_LAM_LAI()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 1);
        var lichId = await LichIdAsync(svIds[0]);
        await NopMinhChungAsync(await SvClientAsync(lt, svIds[0]), lichId, "Ốm", PdfMau);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));

        await lt.Doc<MoPhienSvItem>(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/duyet-minh-chung",
            new DuyetMinhChungRequest(DongY: false, LyDo: "Không đủ căn cứ"), Json, Ct));

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(TrangThaiLichBaoVe.VangKhongLyDo, await db.LichBaoVe.Where(x => x.Id == lichId).Select(x => x.TrangThai).SingleAsync(Ct));
        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await db.SVTrongDot.Where(x => x.Id == svIds[0]).Select(x => x.TrangThai).SingleAsync(Ct));
    }

    [Fact]
    public async Task SV_nop_qua_han_5_ngay_lam_viec_bi_tu_choi()
    {
        var (lt, _, _, svIds) = await ChuanBiAsync(soSV: 1);
        var lichId = await LichIdAsync(svIds[0]);
        var svClient = await SvClientAsync(lt, svIds[0]);
        factory.Clock.Lech = TimeSpan.FromDays(60);
        try
        {
            await LichBaoVeTests.AssertLoiAsync(await NopMinhChungAsync(svClient, lichId, "Ốm", PdfMau), "UPM_E06_QUA_HAN_MINH_CHUNG");
        }
        finally
        {
            factory.Clock.Lech = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task Lich_cua_sv_chi_tra_lich_cua_chinh_sinh_vien()
    {
        var (lt, _, _, svIds) = await ChuanBiAsync(soSV: 2);
        var lichId = await LichIdAsync(svIds[0]);
        var cua = await lt.Doc<List<LichBaoVeItem>>(await (await SvClientAsync(lt, svIds[0])).GetAsync("/api/v1/lich-bao-ve/cua-sv", Ct));
        Assert.Single(cua);
        Assert.Equal(lichId, cua[0].Id);
        Assert.Equal(svIds[0], cua[0].SVTrongDotId);
    }

    [Fact]
    public async Task PDT_khong_duyet_tep_khong_do_SV_tai_len()
    {
        var (lt, c, hd, svIds) = await ChuanBiAsync(soSV: 1);
        var lichId = await LichIdAsync(svIds[0]);
        // Gắn minh chứng do PĐT tải (không phải SV của lịch) làm minh chứng chờ duyệt.
        var tepId = await TaoTepAsync("minh-chung-gia.pdf");
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            var lich = await db.LichBaoVe.SingleAsync(x => x.Id == lichId, Ct);
            lich.MinhChungVangFileId = tepId;
            lich.LyDoVang = "Ốm";
            lich.NgayNopMinhChung = factory.Clock.Today;
            await db.SaveChangesAsync(Ct);
        }
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd, uyVienCoMat: true)), Json, Ct));

        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PostAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/duyet-minh-chung",
            new DuyetMinhChungRequest(DongY: true), Json, Ct), "UPM_TEP_KHONG_DUNG_NGUOI_NOP");
    }

    private async Task<HttpClient> SvClientAsync(LichBaoVeTests lt, long hoSoId)
    {
        await using var scope = factory.CreateScope();
        var svId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.Id == hoSoId).Select(x => x.SinhVienId).SingleAsync(Ct);
        return await lt.Login(await SinhVienMau.TenDangNhapAsync(factory, svId, Ct));
    }

    private static Task<HttpResponseMessage> NopMinhChungAsync(HttpClient client, long lichId, string lyDo, byte[] noiDung)
    {
        var form = new MultipartFormDataContent();
        form.Add(new StringContent(lyDo), "LyDo");
        form.Add(new ByteArrayContent(noiDung), "File", "minh-chung.pdf");
        return client.PostAsync($"/api/v1/lich-bao-ve/{lichId}/minh-chung", form, Ct);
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
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-MP-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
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

    /// <summary>Tệp minh chứng vắng (chưa gắn đối tượng nào – việc gắn vào lịch làm khi ghi vắng E06).</summary>
    private async Task<long> TaoTepAsync(string tenGoc)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var luu = await scope.ServiceProvider.GetRequiredService<IFileStorage>()
            .LuuAsync(new MemoryStream("%PDF-1.4 minh chung"u8.ToArray()), tenGoc, "application/pdf", Ct);
        var tep = new TepDinhKem
        {
            TenGoc = tenGoc,
            ContentType = "application/pdf",
            KichThuocByte = luu.KichThuocByte,
            DuongDan = luu.DuongDan,
            HashSHA256 = luu.HashSHA256,
        };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        return tep.Id;
    }
}
