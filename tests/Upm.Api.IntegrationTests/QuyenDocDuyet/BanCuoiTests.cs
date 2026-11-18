using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.BaoVe;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.QuyenDocDuyet;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.QuyenDocDuyet;

/// <summary>
/// Phần 13.1 · Bản cuối sau bảo vệ: SV DAT nộp (T21 → CHO_BAN_CUOI); GVHD đồng ý hoặc yêu cầu nộp lại (có nhận xét);
/// Thư viện tiếp nhận khi GVHD đã đồng ý (LuuTruThuVien có MaLuuTru, T22 → HOAN_TAT). Hạn nộp: RuleSet.SoNgayNopBanCuoi (mặc định 14).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class BanCuoiTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ban_cuoi_tu_nop_den_hoan_tat_qua_GVHD_va_Thu_vien()
    {
        var (lt, hoSo, svLogin) = await ChuanBiHoSoDatAsync(soNgayTruocBaoVe: 1);
        var sv = await lt.Login(svLogin);
        var gv = await lt.Login("gv001");
        var thuVien = await lt.Login("thuvien.hn");

        // SV nộp bản cuối (T21): hồ sơ chuyển CHO_BAN_CUOI.
        var nop = await lt.Doc<PhienBanQuyenItem>(await NopBanCuoiAsync(sv, hoSo, "ban-cuoi-1.pdf", "%PDF-1.4 ban cuoi 1"));
        Assert.Equal(TrangThaiSVTrongDot.CHO_BAN_CUOI, await TrangThaiAsync(hoSo));

        // Thư viện chưa tiếp nhận được khi GVHD chưa đồng ý.
        await LichBaoVeTests.AssertLoiAsync(await thuVien.PostAsync(TiepNhanUrl(nop.Id), null, Ct), "UPM_BAN_CUOI_CHUA_GVHD");

        // GVHD yêu cầu nộp lại: bắt buộc nhận xét; có nhận xét thì hồ sơ vẫn CHO_BAN_CUOI.
        await LichBaoVeTests.AssertLoiAsync(await gv.PostAsJsonAsync(GvhdUrl(nop.Id), new BanCuoiXacNhanRequest(false, " "), Json, Ct),
            "UPM_BAN_CUOI_THIEU_NHAN_XET");
        Assert.Equal(HttpStatusCode.NoContent,
            (await gv.PostAsJsonAsync(GvhdUrl(nop.Id), new BanCuoiXacNhanRequest(false, "Thiếu số liệu thực nghiệm."), Json, Ct)).StatusCode);
        Assert.Equal(TrangThaiSVTrongDot.CHO_BAN_CUOI, await TrangThaiAsync(hoSo));

        // SV nộp lại bản mới: thêm phiên bản, không chuyển trạng thái lần nữa.
        var nop2 = await lt.Doc<PhienBanQuyenItem>(await NopBanCuoiAsync(sv, hoSo, "ban-cuoi-2.pdf", "%PDF-1.4 ban cuoi 2"));
        Assert.Equal(nop.SoPhienBan + 1, nop2.SoPhienBan);
        Assert.Equal(TrangThaiSVTrongDot.CHO_BAN_CUOI, await TrangThaiAsync(hoSo));

        // GVHD đồng ý bản mới; Thư viện tiếp nhận → LuuTruThuVien (MaLuuTru) + T22 → HOAN_TAT.
        Assert.Equal(HttpStatusCode.NoContent, (await gv.PostAsJsonAsync(GvhdUrl(nop2.Id), new BanCuoiXacNhanRequest(true, null), Json, Ct)).StatusCode);
        var luuTru = await lt.Doc<LuuTruThuVienItem>(await thuVien.PostAsync(TiepNhanUrl(nop2.Id), null, Ct));
        Assert.StartsWith("LTTV-", luuTru.MaLuuTru);
        Assert.Equal(TrangThaiSVTrongDot.HOAN_TAT, await TrangThaiAsync(hoSo));

        // Tiếp nhận lần hai bị chặn; bản đã tiếp nhận không xác nhận lại được.
        await LichBaoVeTests.AssertLoiAsync(await thuVien.PostAsync(TiepNhanUrl(nop2.Id), null, Ct), "UPM_BAN_CUOI_DA_TIEP_NHAN");
        await LichBaoVeTests.AssertLoiAsync(await gv.PostAsJsonAsync(GvhdUrl(nop2.Id), new BanCuoiXacNhanRequest(false, "Đổi ý."), Json, Ct),
            "UPM_BAN_CUOI_DA_TIEP_NHAN");
    }

    [Fact]
    public async Task Nop_ban_cuoi_qua_han_14_ngay_sau_bao_ve_bi_chan()
    {
        var (lt, hoSo, svLogin) = await ChuanBiHoSoDatAsync(soNgayTruocBaoVe: 30);
        var sv = await lt.Login(svLogin);
        await LichBaoVeTests.AssertLoiAsync(await NopBanCuoiAsync(sv, hoSo, "ban-cuoi.pdf", "%PDF-1.4 qua han"), "UPM_BAN_CUOI_QUA_HAN");
        Assert.Equal(TrangThaiSVTrongDot.DAT, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task Nhac_viec_han_ban_cuoi_chi_gui_mot_lan_khi_sap_het_han()
    {
        // Bảo vệ cách đây 13 ngày: hạn bản cuối (14 ngày) là ngày mai → nằm trong cửa sổ nhắc (≤ 3 ngày).
        var (_, hoSo, _) = await ChuanBiHoSoDatAsync(soNgayTruocBaoVe: 13);
        var homNay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));

        await using var scope = factory.CreateScope();
        var nhac = scope.ServiceProvider.GetRequiredService<INhacViecService>();
        await nhac.ChayAsync(homNay, Ct);
        await nhac.ChayAsync(homNay, Ct); // chạy lại trong cùng ngày không gửi trùng

        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var lich = await db.LichNhacViec.AsNoTracking()
            .Where(x => x.SVTrongDotId == hoSo && x.LoaiNhac == LoaiNhac.HanBanCuoi).ToListAsync(Ct);
        Assert.Single(lich);
        Assert.Equal(homNay.AddDays(1), lich[0].HanNgay);
    }

    [Fact]
    public async Task Ban_cuoi_chi_SV_chinh_chu_nop_chi_GVHD_xac_nhan_chi_Thu_vien_tiep_nhan()
    {
        var (lt, hoSo, svLogin) = await ChuanBiHoSoDatAsync(soNgayTruocBaoVe: 1);
        var sv = await lt.Login(svLogin);
        var gvKhac = await lt.Login("gv002");
        var gvHuongDan = await lt.Login("gv001");

        // Giảng viên (không phải SV chính chủ) không nộp được bản cuối: chặn bởi quyền SV.
        Assert.Equal(HttpStatusCode.Forbidden, (await NopBanCuoiAsync(gvKhac, hoSo, "ban-cuoi.pdf", "%PDF-1.4 gv")).StatusCode);
        var nop = await lt.Doc<PhienBanQuyenItem>(await NopBanCuoiAsync(sv, hoSo, "ban-cuoi.pdf", "%PDF-1.4 sv"));

        // GV không phải GVHD còn hiệu lực không xác nhận được bản cuối.
        await LichBaoVeTests.AssertLoiAsync(await gvKhac.PostAsJsonAsync(GvhdUrl(nop.Id), new BanCuoiXacNhanRequest(true, null), Json, Ct),
            "UPM_PERMISSION_DENIED");
        // Chỉ Thư viện tiếp nhận: GVHD không có quyền tiếp nhận.
        Assert.Equal(HttpStatusCode.Forbidden, (await gvHuongDan.PostAsync(TiepNhanUrl(nop.Id), null, Ct)).StatusCode);
    }

    /// <summary>
    /// Hồ sơ đã đến bước bảo vệ: có Hội đồng, lịch đã DaBaoVe (NgayBaoVe = hôm nay − soNgayTruocBaoVe), hồ sơ DAT,
    /// GVHD GV001 còn hiệu lực. Trả về SV đăng nhập được của hồ sơ.
    /// </summary>
    /// <summary>Danh sách bản cuối chờ GVHD: chỉ của hồ sơ mà GV là GVHD; mất khỏi danh sách sau khi GVHD quyết định.</summary>
    [Fact]
    public async Task GVHD_thay_ban_cuoi_cho_xac_nhan_cua_minh_va_mat_sau_khi_quyet_dinh()
    {
        var (lt, hoSo, svLogin) = await ChuanBiHoSoDatAsync(soNgayTruocBaoVe: 1);
        var sv = await lt.Login(svLogin);
        var gv = await lt.Login("gv001");
        var gvKhac = await lt.Login("gv002");
        var nop = await lt.Doc<PhienBanQuyenItem>(await NopBanCuoiAsync(sv, hoSo, "ban-cuoi-cho.pdf", "%PDF-1.4 ban cuoi cho"));
        // SV nộp lại: GVHD chỉ thấy phiên bản mới nhất, không thấy bản cũ.
        var nop2 = await lt.Doc<PhienBanQuyenItem>(await NopBanCuoiAsync(sv, hoSo, "ban-cuoi-cho-2.pdf", "%PDF-1.4 ban cuoi cho 2"));

        long dotId;
        await using (var scope = factory.CreateScope())
        {
            dotId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
                .Where(x => x.Id == hoSo).Select(x => x.DotId).SingleAsync(Ct);
        }

        var url = $"/api/v1/svtrongdot/ban-cuoi/cho-gvhd?dotId={dotId}";
        var choGv = await lt.Doc<List<BanCuoiChoTiepNhanItem>>(await gv.GetAsync(url, Ct));
        Assert.Contains(choGv, x => x.PhienBanId == nop2.Id);
        Assert.DoesNotContain(choGv, x => x.PhienBanId == nop.Id);
        var choKhac = await lt.Doc<List<BanCuoiChoTiepNhanItem>>(await gvKhac.GetAsync(url, Ct));
        Assert.DoesNotContain(choKhac, x => x.PhienBanId == nop2.Id);
        // Sinh viên không xem được danh sách chờ GVHD.
        var svXem = await sv.GetAsync(url, Ct);
        Assert.False(svXem.IsSuccessStatusCode);

        // Hàng đợi Thư viện cũng chỉ có phiên bản mới nhất của SV.
        var thuVien = await lt.Login("thuvien.hn");
        var hangDoi = await lt.Doc<List<BanCuoiChoTiepNhanItem>>(await thuVien.GetAsync("/api/v1/svtrongdot/ban-cuoi/cho-tiep-nhan", Ct));
        Assert.Contains(hangDoi, x => x.PhienBanId == nop2.Id);
        Assert.DoesNotContain(hangDoi, x => x.PhienBanId == nop.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await gv.PostAsJsonAsync(GvhdUrl(nop2.Id), new BanCuoiXacNhanRequest(true, null), Json, Ct)).StatusCode);
        choGv = await lt.Doc<List<BanCuoiChoTiepNhanItem>>(await gv.GetAsync(url, Ct));
        Assert.DoesNotContain(choGv, x => x.PhienBanId == nop2.Id);
    }

    private async Task<(LichBaoVeTests Lt, long HoSo, string SvLogin)> ChuanBiHoSoDatAsync(int soNgayTruocBaoVe)
    {
        const string maSv = "65HN005";
        var lt = new LichBaoVeTests(factory);
        var pdt = await lt.Login("pdt.hn");
        var giaoVu = await lt.Login("giaovu.ct.hn");
        var ldk = await lt.Login("ldk.ct.hn");

        // Đợt mới ở cơ sở Hà Nội; SV 65HN005 có tài khoản đăng nhập sẵn (sv.65hn005) nên hồ sơ dùng đúng SV này.
        var dot = await TaoDotAsync(pdt, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-60));
        var hoSo = (await ThemAsync(pdt, dot.Id, maSv)).Single();

        long khoaId;
        await using (var scope = factory.CreateScope())
        {
            khoaId = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().Khoa
                .Where(x => x.MaKhoa == "CT" && x.CoSoId == 1).Select(x => x.Id).SingleAsync(Ct);
        }
        var c = new LichBaoVeTests.Ngu(giaoVu, pdt, ldk, dot.Id, khoaId, [hoSo]);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-BC-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV006"]);
        var phong = await lt.TaoPhongAsync($"BC-{Guid.NewGuid():N}"[..10]);

        var ngayBaoVe = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-soNgayTruocBaoVe);
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            // Lịch đã bảo vệ (DaBaoVe) với ngày bảo vệ đã định; hồ sơ đạt (DAT) và có GVHD GV001 còn hiệu lực.
            db.LichBaoVe.Add(new LichBaoVe
            {
                HoiDongId = hd.Id,
                SVTrongDotId = hoSo,
                PhongBaoVeId = phong,
                NgayBaoVe = ngayBaoVe,
                Ca = 1,
                ThuTu = 1,
                TrangThai = TrangThaiLichBaoVe.DaBaoVe,
            });
            await db.SVTrongDot.Where(x => x.Id == hoSo).ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, TrangThaiSVTrongDot.DAT), Ct);
            var gvhdId = await db.GiangVien.Where(x => x.MaGV == "GV001").Select(x => x.Id).SingleAsync(Ct);
            db.PhanCong.Add(new PhanCong
            {
                SVTrongDotId = hoSo,
                GiangVienId = gvhdId,
                VaiTro = VaiTroPhanCong.GVHD,
                NgayBatDau = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-60),
            });
            await db.SaveChangesAsync(Ct);
        }
        return (lt, hoSo, "sv." + maSv.ToLowerInvariant());
    }

    private async Task<DotDATNItem> TaoDotAsync(HttpClient pdt, DateOnly batDau)
    {
        var req = new DotDATNRequest(1, $"DT{Guid.NewGuid():N}"[..10], "Đợt bản cuối", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await pdt.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }

    private async Task<List<long>> ThemAsync(HttpClient pdt, long dotId, string maSv)
    {
        long svId, ctdtId;
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            (svId, ctdtId) = await db.SinhVien.AsNoTracking().Where(x => x.MaSV == maSv)
                .Select(x => ValueTuple.Create(x.Id, x.CTDTId)).SingleAsync(Ct);
        }
        var res = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dotId}/sinh-vien", new[] { new HoSoTrongDotRequest(svId, ctdtId) }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        await using var scope2 = factory.CreateScope();
        return await scope2.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.DotId == dotId && x.SinhVienId == svId).Select(x => x.Id).ToListAsync(Ct);
    }

    private async Task<HttpResponseMessage> NopBanCuoiAsync(HttpClient client, long hoSo, string tenFile, string noiDung)
    {
        using var form = new MultipartFormDataContent();
        var tep = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(noiDung));
        tep.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(tep, "File", tenFile);
        return await client.PostAsync($"/api/v1/svtrongdot/{hoSo}/ban-cuoi", form, Ct);
    }

    private async Task<TrangThaiSVTrongDot> TrangThaiAsync(long hoSo)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == hoSo)
            .Select(x => x.TrangThai).SingleAsync(Ct);
    }

    private static string GvhdUrl(long phienBanId) => $"/api/v1/svtrongdot/phien-ban/{phienBanId}/ban-cuoi/gvhd";

    private static string TiepNhanUrl(long phienBanId) => $"/api/v1/svtrongdot/phien-ban/{phienBanId}/ban-cuoi/tiep-nhan";
}
