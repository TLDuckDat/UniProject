using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.Common;
using Upm.Application.DeTaiPhanCong;
using Upm.Application.LiemChinh;
using Upm.Application.QuyenDocDuyet;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Workflow;

namespace Upm.Api.IntegrationTests.QuyenDocDuyet;

/// <summary>
/// UC-3b trên SQL Server thật: nộp quyển + hash, ý kiến GVHD (D05), đọc duyệt và sửa gấp (D06, D08, D10),
/// đạo văn (D11), bản bảo vệ (D13), nộp muộn có gia hạn (D12), GVĐD trễ hạn và thay GVĐD (D09).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class QuyenDocDuyetTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ================================================================= Nộp quyển, hash, T07

    [Fact]
    public async Task P26_Quyen_vuot_gioi_han_quyen_bi_tu_choi_voi_ma_UPM_QUYEN_QUA_GIOI_HAN_va_khong_tao_phien_ban()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");

        // Quyển giới hạn 3 MB trong factory test: 3,5 MB vượt quyển nhưng còn dưới trần truyền tải (≈ 4,4 MB).
        using (var vuot = new MultipartFormDataContent())
        {
            vuot.Add(new ByteArrayContent(new byte[3_500_000]), "File", "quyen-lon.pdf");
            var res = await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", vuot, Ct);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
            var doc = await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
            Assert.Equal("UPM_QUYEN_QUA_GIOI_HAN", doc.GetProperty("code").GetString());
            Assert.Contains("vượt giới hạn 3 MB", doc.GetProperty("detail").GetString());
        }
        // Không tạo phiên bản và hồ sơ vẫn đang thực hiện.
        Assert.Equal(TrangThaiSVTrongDot.DANG_THUC_HIEN, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task Nop_quyen_luu_hash_chuyen_T07_va_khong_nop_lai_khi_da_nop()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");

        var pb = await NopQuyenAsync(sv, hoSo, "quyen-v1.pdf", "%PDF-1.4 quyen v1");
        Assert.Equal(1, pb.SoPhienBan);
        Assert.Equal(LoaiBanQuyen.NopQuyen, pb.LoaiBan);
        Assert.Equal(64, pb.HashSHA256.Length);
        Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN, await TrangThaiAsync(hoSo));

        // Đã nộp (DA_NOP_QUYEN): không được nộp thêm.
        using (var lai = new MultipartFormDataContent())
        {
            lai.Add(new ByteArrayContent("%PDF-1.4 lan 2"u8.ToArray()), "File", "quyen-lai.pdf");
            var res = await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", lai, Ct);
            Assert.Contains("UPM_QUYEN_TRANG_THAI", await res.Content.ReadAsStringAsync(Ct));
        }
        var lichSu = await Doc<List<PhienBanQuyenItem>>(await sv.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct));
        Assert.Single(lichSu);
        Assert.Equal("quyen-v1.pdf", lichSu[0].TenFile);
    }

    // ================================================================= D05 + D07: ý kiến GVHD

    [Fact]
    public async Task D05_GVHD_khong_dong_y_bat_buoc_ly_do_va_chuyen_PHAI_LAM_LAI()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019004", gvdd: "GV003");
        await NopQuyenAsync(await Login("sv.6551019004"), hoSo, "quyen.pdf", "%PDF-1.4 quyen");
        var gv = await Login("gv001");

        await AssertLoiAsync(await gv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/y-kien-gvhd",
            new YKienGvhdRequest(false, null, null, null), Json, Ct), "UPM_D05_THIEU_LY_DO");

        var yKien = await Doc<YKienGvhdItem>(await gv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/y-kien-gvhd",
            new YKienGvhdRequest(false, "Chưa đạt yêu cầu nội dung chương 3.", 5m, null), Json, Ct));
        Assert.False(yKien.DongY);
        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await TrangThaiAsync(hoSo));
    }

    // ================================================================= D06, D08, D10: đọc duyệt, sửa gấp, vòng 2

    [Fact]
    public async Task D06_D08_D10_doc_duyet_sua_gap_mot_vong_va_diem_GVDD_rieng()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");
        await NopQuyenAsync(sv, hoSo, "quyen-v1.pdf", "%PDF-1.4 v1 noi dung");
        var gvdd = await Login("gv003");

        // D10: đồng ý thì phải có điểm.
        await AssertLoiAsync(await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
            new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, null, null), Json, Ct), "UPM_D10_THIEU_DIEM_GVDD");

        // D06: hạn sửa gấp ngoài khoảng cho phép (1–số ngày cấu hình) bị từ chối.
        await AssertLoiAsync(await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
            new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "Sửa bảng số liệu.", null, Today(40)), Json, Ct), "UPM_D06_HAN_SUA_KHONG_HOP_LE");

        // Sửa gấp vòng 1 → T08 (YEU_CAU_CHINH_SUA).
        var sua = await Doc<DocDuyetItem>(await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
            new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "Sửa bảng số liệu.", null, Today(2)), Json, Ct));
        Assert.Equal(1, sua.VongDoc);
        Assert.Equal(TrangThaiSVTrongDot.YEU_CAU_CHINH_SUA, await TrangThaiAsync(hoSo));

        // SV nộp bản sửa gấp → T09, bản mới có số phiên bản 2.
        var ban2 = await NopQuyenAsync(sv, hoSo, "quyen-v2.pdf", "%PDF-1.4 v2 noi dung da sua");
        Assert.Equal(2, ban2.SoPhienBan);
        Assert.Equal(LoaiBanQuyen.BanSuaGap, ban2.LoaiBan);
        Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN, await TrangThaiAsync(hoSo));

        // D08: vòng 2 không còn sửa gấp; GVĐD phải chọn đồng ý / không đồng ý.
        await AssertLoiAsync(await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
            new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "Sửa thêm.", null, Today(2)), Json, Ct), "UPM_D08_HET_VONG_SUA_GAP");

        var dongY = await Doc<DocDuyetItem>(await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
            new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, 8.5m, null), Json, Ct));
        Assert.Equal(2, dongY.VongDoc);
        Assert.Equal(ban2.Id, dongY.PhienBanQuyenId);
    }

    // ================================================================= D11: đạo văn vượt ngưỡng

    [Fact]
    public async Task Cau_hinh_dao_van_chi_PDT_va_BM_xem_va_khop_ThamSoDaoVan()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019005", gvdd: "GV003");
        var ctdtId = await CtdtIdAsync("6551019005");

        // Giá trị kỳ vọng lấy từ chính ThamSoDaoVan của khoa × chương trình (không đổi dữ liệu dùng chung).
        CauHinhDaoVanItem kyVong;
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            var ct = await db.ChuongTrinhDaoTao.AsNoTracking().Where(x => x.Id == ctdtId).Select(x => new { x.KhoaId, x.ChuongTrinh }).SingleAsync(Ct);
            var ts = await db.ThamSoDaoVan.AsNoTracking().SingleAsync(x => x.KhoaId == ct.KhoaId && x.ChuongTrinh == ct.ChuongTrinh, Ct);
            kyVong = new CauHinhDaoVanItem(ts.Bat, ts.NguongPhanTram, ts.Bat);
        }

        var cauHinh = await Doc<CauHinhDaoVanItem>(await pdt.GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct));
        Assert.Equal(kyVong, cauHinh);

        // Trưởng BM (cùng cơ sở) được xem; GVHD, GVĐD, SV đều bị 403.
        var tbm = await Login("tbm.cau");
        Assert.Equal(HttpStatusCode.OK, (await tbm.GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct)).StatusCode);
        foreach (var tk in new[] { "gv001", "gv003", "sv.6551019005" })
        {
            var res = await (await Login(tk)).GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        }
    }

    [Fact]
    public async Task D11_vuot_nguong_dao_van_mo_ho_so_liem_chinh_mot_lan_roi_PDT_ghi_nhan_va_ket_luan()
    {
        var (tsId, batGoc) = await BatDaoVanAsync("6551019005");
        try
        {
            await ChayD11Async();
        }
        finally
        {
            await KhoiPhucDaoVanAsync(tsId, batGoc);
        }
    }

    /// <summary>Bật kiểm đạo văn cho khoa × CTDT của SV (dữ liệu dùng chung) để nhập tay được; trả về bản ghi và giá trị gốc.</summary>
    private async Task<(long Id, bool BatGoc)> BatDaoVanAsync(string maSV)
    {
        var ctdtId = await CtdtIdAsync(maSV);
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var ct = await db.ChuongTrinhDaoTao.AsNoTracking().Where(x => x.Id == ctdtId).Select(x => new { x.KhoaId, x.ChuongTrinh }).SingleAsync(Ct);
        var ts = await db.ThamSoDaoVan.SingleAsync(x => x.KhoaId == ct.KhoaId && x.ChuongTrinh == ct.ChuongTrinh, Ct);
        var goc = ts.Bat;
        ts.Bat = true;
        await db.SaveChangesAsync(Ct);
        return (ts.Id, goc);
    }

    private async Task KhoiPhucDaoVanAsync(long id, bool batGoc)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var ts = await db.ThamSoDaoVan.SingleAsync(x => x.Id == id, Ct);
        ts.Bat = batGoc;
        await db.SaveChangesAsync(Ct);
    }

    private async Task ChayD11Async()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019005", gvdd: "GV003");
        await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen.pdf", "%PDF-1.4 quyen d11");

        // Tỉ lệ trùng 99% luôn vượt ngưỡng (20–25%) → mở hồ sơ liêm chính tự động.
        var kq = await Doc<KiemTraDaoVanItem>(await pdt.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay",
            new NhapTayDaoVanRequest("Turnitin (khoa)", 99m), Json, Ct));
        Assert.True(kq.VuotNguong);

        var dangMo = await Doc<PagedResult<HoSoLiemChinhItem>>(await pdt.GetAsync("/api/v1/liem-chinh?trangThai=DangXuLy&pageSize=100", Ct));
        var hs = Assert.Single(dangMo.Items, x => x.SVTrongDotId == hoSo);
        Assert.Contains("D11", hs.LyDoMo);

        // Vượt ngưỡng lần nữa khi còn hồ sơ đang xử lý: không mở thêm hồ sơ.
        await pdt.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay", new NhapTayDaoVanRequest("Turnitin (khoa)", 99m), Json, Ct);
        var sauLanNuaDangMo = await Doc<PagedResult<HoSoLiemChinhItem>>(await pdt.GetAsync("/api/v1/liem-chinh?trangThai=DangXuLy&pageSize=100", Ct));
        Assert.Single(sauLanNuaDangMo.Items, x => x.SVTrongDotId == hoSo);

        var ghiNhan = await Doc<HoSoLiemChinhItem>(await pdt.PostAsJsonAsync($"/api/v1/liem-chinh/{hs.Id}/ghi-nhan",
            new LiemChinhGhiNhanRequest("Đã đối chiếu nguồn trùng."), Json, Ct));
        Assert.Equal("Đã đối chiếu nguồn trùng.", ghiNhan.GhiNhan);

        var ketLuan = await Doc<HoSoLiemChinhItem>(await pdt.PostAsJsonAsync($"/api/v1/liem-chinh/{hs.Id}/ket-luan",
            new LiemChinhKetLuanRequest(true, "Vi phạm liêm chính học thuật."), Json, Ct));
        Assert.Equal(TrangThaiLiemChinh.DaKetLuan, ketLuan.TrangThai);
        Assert.True(ketLuan.CoViPham);
        await AssertLoiAsync(await pdt.PostAsJsonAsync($"/api/v1/liem-chinh/{hs.Id}/ket-luan",
            new LiemChinhKetLuanRequest(false, "Đổi ý."), Json, Ct), "UPM_LIEM_CHINH_DA_KET_LUAN");

        // G06 chỉ mở sau tốt nghiệp: hồ sơ chưa tốt nghiệp bị chặn.
        await AssertLoiAsync(await pdt.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/mo-hau-kiem",
            new LiemChinhMoHauKiemRequest("Hậu kiểm thử."), Json, Ct), "UPM_LIEM_CHINH_CHUA_TOT_NGHIEP");

        // Chi tiết kèm mọi phiên bản quyển theo băm SHA-256 (64 ký tự hex).
        var chiTiet = await Doc<HoSoLiemChinhChiTietItem>(await pdt.GetAsync($"/api/v1/liem-chinh/{hs.Id}", Ct));
        Assert.NotEmpty(chiTiet.PhienBan);
        Assert.All(chiTiet.PhienBan, pb => Assert.Equal(64, pb.HashSHA256.Length));
    }

    [Fact]
    public async Task IDOR_tai_phien_ban_quyen_cua_nguoi_khong_lien_quan_bi_chan()
    {
        // Phần 15.2 (IDOR): tải một phiên bản quyển cần quan hệ với hồ sơ (SV chính chủ, GVHD/GVĐD, PĐT đúng cơ sở).
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019005", gvdd: "GV003");
        var pb = await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen-idor.pdf", "%PDF-1.4 idor");

        // SV khác (hồ sơ khác, không cùng đề tài) và GV không được phân công hồ sơ này: không tải được.
        var svKhac = await Login("sv.6551019001");
        Assert.False((await svKhac.GetAsync($"/api/v1/quyen/{pb.Id}/tai", Ct)).IsSuccessStatusCode);
        // gv004 không được phân công hồ sơ này (ChuanBiAsync gán GV001 làm GVHD, GV003 làm GVĐD).
        Assert.False((await (await Login("gv004")).GetAsync($"/api/v1/quyen/{pb.Id}/tai", Ct)).IsSuccessStatusCode);

        // PĐT cơ sở khác: không thấy phiên bản của cơ sở Hà Nội.
        Assert.False((await (await Login("pdt.phu")).GetAsync($"/api/v1/quyen/{pb.Id}/tai", Ct)).IsSuccessStatusCode);

        // Chủ hồ sơ (SV chính chủ) tải được.
        var chuHoSo = await (await Login("sv.6551019005")).GetAsync($"/api/v1/quyen/{pb.Id}/tai", Ct);
        Assert.True(chuHoSo.IsSuccessStatusCode, await chuHoSo.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Liem_chinh_ngoai_pham_vi_co_so_bi_coi_la_khong_tim_thay()
    {
        var (tsId, batGoc) = await BatDaoVanAsync("6551019005");
        try
        {
            await ChayLiemChinhNgoaiPhamViAsync();
        }
        finally
        {
            await KhoiPhucDaoVanAsync(tsId, batGoc);
        }
    }

    private async Task ChayLiemChinhNgoaiPhamViAsync()
    {
        var pdtHn = await Login("pdt");
        var dot = await TaoDotAsync(pdtHn, Today(-1));
        var hoSo = await ChuanBiAsync(pdtHn, dot.Id, "6551019005", gvdd: "GV003");
        await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen.pdf", "%PDF-1.4 quyen liem chinh ngoai pham vi");
        await pdtHn.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay", new NhapTayDaoVanRequest("Turnitin (khoa)", 99m), Json, Ct);
        var dangMo = await Doc<PagedResult<HoSoLiemChinhItem>>(await pdtHn.GetAsync("/api/v1/liem-chinh?trangThai=DangXuLy&pageSize=100", Ct));
        var hs = Assert.Single(dangMo.Items, x => x.SVTrongDotId == hoSo);

        var pdtHcm = await Login("pdt.phu");
        await AssertLoiAsync(await pdtHcm.GetAsync($"/api/v1/liem-chinh/{hs.Id}", Ct), "UPM_LIEM_CHINH_NOT_FOUND");
        await AssertLoiAsync(await pdtHcm.PostAsJsonAsync($"/api/v1/liem-chinh/{hs.Id}/ghi-nhan",
            new LiemChinhGhiNhanRequest("Không được ghi."), Json, Ct), "UPM_LIEM_CHINH_NOT_FOUND");
    }

    [Fact]
    public async Task Dao_van_va_ban_bao_ve_ngoai_pham_vi_co_so_bi_coi_la_khong_tim_thay()
    {
        // PĐT UTC2 (pdt.phu) có quyền PĐT nhưng hồ sơ thuộc cơ sở Hà Nội: không được nhập tay, xem cấu hình, hay đánh dấu bản bảo vệ.
        var pdtHn = await Login("pdt");
        var dot = await TaoDotAsync(pdtHn, Today(-1));
        var hoSo = await ChuanBiAsync(pdtHn, dot.Id, "6551019005", gvdd: "GV003");
        await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen.pdf", "%PDF-1.4 quyen ngoai pham vi");
        var pdtHcm = await Login("pdt.phu");

        await AssertLoiAsync(await pdtHcm.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay",
            new NhapTayDaoVanRequest("Turnitin (khoa)", 35m), Json, Ct), "UPM_DOT_HO_SO_NOT_FOUND");
        await AssertLoiAsync(await pdtHcm.GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct), "UPM_DOT_HO_SO_NOT_FOUND");
        await AssertLoiAsync(await pdtHcm.PostAsync($"/api/v1/svtrongdot/{hoSo}/ban-bao-ve", null, Ct), "UPM_DOT_HO_SO_NOT_FOUND");
    }

    [Fact]
    public async Task Truong_BM_khac_bo_mon_hoac_khac_co_so_bi_coi_la_khong_tim_thay()
    {
        // BA (15.2): hồ sơ có đề tài thuộc BM CAU (HN). BM cùng khoa khác bộ môn (DUONG) và BM khác cơ sở (HCM/CAU) đều không thấy.
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019005", gvdd: "GV003");
        await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen.pdf", "%PDF-1.4 quyen pham vi bo mon");

        foreach (var tk in new[] { "tbm.duong", "tbm.cau.phu" })
        {
            var bm = await Login(tk);
            await AssertLoiAsync(await bm.GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct), "UPM_DOT_HO_SO_NOT_FOUND");
            await AssertLoiAsync(await bm.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay",
                new NhapTayDaoVanRequest("Turnitin (khoa)", 35m), Json, Ct), "UPM_DOT_HO_SO_NOT_FOUND");
            await AssertLoiAsync(await bm.PostAsync($"/api/v1/svtrongdot/{hoSo}/ban-bao-ve", null, Ct), "UPM_DOT_HO_SO_NOT_FOUND");
        }
    }

    [Fact]
    public async Task Ho_so_chua_co_de_tai_thi_BM_cung_khoa_thay_va_BM_khac_co_so_khong_thay()
    {
        // BA (15.2): chưa có đề tài → theo khoa của SV (6551019005 thuộc khoa CT): BM DUONG (khoa CT) thấy; BM HCM thì không.
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = (await ThemAsync(pdt, dot.Id, "6551019005")).Single();

        Assert.Equal(HttpStatusCode.OK, (await (await Login("tbm.duong")).GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct)).StatusCode);
        await AssertLoiAsync(await (await Login("tbm.cau.phu")).GetAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/cau-hinh", Ct), "UPM_DOT_HO_SO_NOT_FOUND");
    }

    [Fact]
    public async Task D11_Dao_van_vuot_nguong_chan_bao_ve()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019005", gvdd: "GV003");
        var pb = await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen.pdf", "%PDF-1.4 quyen dao van");
        var ctdtId = await CtdtIdAsync("6551019005");
        var tsId = await BatDaoVanAsync(ctdtId, 20m);
        try
        {
            var bm = await Login("tbm.cau");
            var kq = await Doc<KiemTraDaoVanItem>(await bm.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay",
                new NhapTayDaoVanRequest("Turnitin (khoa)", 35m), Json, Ct));
            Assert.True(kq.VuotNguong);
            Assert.Equal(20m, kq.NguongApDungPct);

            var baoVe = await Doc<KiemTraBaoVeItem>(await bm.GetAsync($"/api/v1/svtrongdot/{hoSo}/kiem-tra-bao-ve", Ct));
            Assert.False(baoVe.DuocBaoVe);
            Assert.Contains(baoVe.LyDo, x => x.StartsWith("D11", StringComparison.Ordinal));

            // Dưới ngưỡng thì không vướng D11 (bản ghi mới nhất là kết quả quét mới).
            var sach = await Doc<KiemTraDaoVanItem>(await bm.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/dao-van/nhap-tay",
                new NhapTayDaoVanRequest("Turnitin (khoa)", 5m), Json, Ct));
            Assert.False(sach.VuotNguong);
            Assert.DoesNotContain(
                (await Doc<KiemTraBaoVeItem>(await bm.GetAsync($"/api/v1/svtrongdot/{hoSo}/kiem-tra-bao-ve", Ct))).LyDo,
                x => x.StartsWith("D11", StringComparison.Ordinal));
            Assert.True(pb.Id > 0);
        }
        finally
        {
            await XoaThamSoDaoVanAsync(tsId);
        }
    }

    // ================================================================= D13: bản bảo vệ và hash

    [Fact]
    public async Task D13_Ban_bao_ve_la_ban_GVDD_da_doc_va_hash_doi_khi_nop_ban_khac()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");
        var v1 = await NopQuyenAsync(sv, hoSo, "quyen-v1.pdf", "%PDF-1.4 ban thu nhat");
        var gvdd = await Login("gv003");
        var suaGap = await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet", new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "Sửa.", null, Today(2)), Json, Ct);
        Assert.True(suaGap.IsSuccessStatusCode, await suaGap.Content.ReadAsStringAsync(Ct));
        var v2 = await NopQuyenAsync(sv, hoSo, "quyen-v2.pdf", "%PDF-1.4 ban thu hai da sua");
        await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet", new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, 9m, null), Json, Ct);

        // Hash thay đổi khi nộp bản khác.
        Assert.NotEqual(v1.HashSHA256, v2.HashSHA256);

        // Chưa đánh dấu → chưa đủ điều kiện bảo vệ.
        var bm = await Login("tbm.cau");
        var truocDanhDau = await Doc<KiemTraBaoVeItem>(await bm.GetAsync($"/api/v1/svtrongdot/{hoSo}/kiem-tra-bao-ve", Ct));
        Assert.Contains(truocDanhDau.LyDo, x => x.Contains("bản bảo vệ", StringComparison.Ordinal));

        // Đánh dấu bản GVĐD đã đọc và đồng ý (v2), không phải bản cũ.
        var danhDau = await Doc<BanBaoVeItem>(await bm.PostAsync($"/api/v1/svtrongdot/{hoSo}/ban-bao-ve", null, Ct));
        Assert.Equal(v2.Id, danhDau.PhienBanQuyenId);
        Assert.Equal(v2.HashSHA256, danhDau.HashSHA256);

        var sauDanhDau = await Doc<KiemTraBaoVeItem>(await bm.GetAsync($"/api/v1/svtrongdot/{hoSo}/kiem-tra-bao-ve", Ct));
        Assert.True(sauDanhDau.DuocBaoVe, string.Join("; ", sauDanhDau.LyDo));
    }

    // ================================================================= D12: nộp muộn cần gia hạn

    [Fact]
    public async Task D12_Nop_qua_han_bi_chan_tru_khi_co_gia_han_duyet()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-100));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019004", gvdd: "GV003");
        var sv = await Login("sv.6551019004");

        using (var muon = new MultipartFormDataContent())
        {
            muon.Add(new ByteArrayContent("%PDF-1.4 muon"u8.ToArray()), "File", "quyen.pdf");
            var res = await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", muon, Ct);
            Assert.Contains("UPM_D12_QUA_HAN_NOP", await res.Content.ReadAsStringAsync(Ct));
        }

        var don = await Doc<DonTienDoItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tien-do",
            new DonTienDoTaoRequest(LoaiDon.GiaHan, "Thiếu dữ liệu thực nghiệm."), Json, Ct));
        Assert.Equal(HttpStatusCode.NoContent, (await (await Login("gv001")).PostAsJsonAsync($"/api/v1/tien-do/don/{don.DonTuId}/duyet",
            new DuyetDonTienDoRequest(true, Today(7), null), Json, Ct)).StatusCode);

        var pb = await NopQuyenAsync(sv, hoSo, "quyen-tre.pdf", "%PDF-1.4 nop tre co gia han");
        Assert.True(pb.NopQuaHan);
        Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN, await TrangThaiAsync(hoSo));
    }

    // ================================================================= D09: GVĐD trễ hạn → BM thay

    [Fact]
    public async Task D09_GVDD_tre_han_BM_thay_duoc_con_SV_khong_bi_loi()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019005", gvdd: "GV003");
        await NopQuyenAsync(await Login("sv.6551019005"), hoSo, "quyen.pdf", "%PDF-1.4 quyen cho doc");
        var tbm = await Login("tbm.cau");
        var gvdd = await Login("gv003");

        // Vừa nộp: chưa quá hạn đọc → không thay được; hàng đợi GVĐD có hạn đọc.
        await AssertLoiAsync(await tbm.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/thay-gvdd",
            new ThayGvddRequest(await GiangVienIdAsync("GV002"), "GVĐD đi công tác."), Json, Ct), "UPM_D09_CHUA_QUA_HAN");
        var hangDoi = await Doc<List<QuyenCanDocItem>>(await gvdd.GetAsync($"/api/v1/quyen/can-doc?dotId={dot.Id}", Ct));
        var muc = Assert.Single(hangDoi);
        Assert.Equal(1, muc.VongDoc);
        Assert.InRange(muc.ConLaiNgay, 6, 7);

        // Đồng hồ chạy qua hạn đọc (7 ngày): BM thấy GVĐD trễ hạn và thay được.
        factory.Clock.Lech = factory.Clock.Lech + TimeSpan.FromDays(10);
        try
        {
            var treHan = await Doc<List<GvddTreHanItem>>(await tbm.GetAsync($"/api/v1/quyen/gvdd-tre-han?dotId={dot.Id}", Ct));
            Assert.Contains(treHan, x => x.SVTrongDotId == hoSo && x.MaGVDD == "GV003");

            Assert.Equal(HttpStatusCode.NoContent, (await tbm.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/thay-gvdd",
                new ThayGvddRequest(await GiangVienIdAsync("GV002"), "GVĐD quá hạn đọc quyển."), Json, Ct)).StatusCode);

            await using var scope = factory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            var gvdds = await db.PhanCong.AsNoTracking().Where(p => p.SVTrongDotId == hoSo && p.VaiTro == VaiTroPhanCong.GVDD)
                .OrderBy(p => p.Id).ToListAsync(Ct);
            Assert.Equal(2, gvdds.Count);
            Assert.NotNull(gvdds[0].NgayKetThuc);
            Assert.Null(gvdds[1].NgayKetThuc);
            Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN,
                await db.SVTrongDot.Where(x => x.Id == hoSo).Select(x => x.TrangThai).SingleAsync(Ct));
        }
        finally
        {
            factory.Clock.Lech = factory.Clock.Lech - TimeSpan.FromDays(10);
        }
    }

    // ================================================================= Helpers

    private static DateOnly Today(int offset) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(offset);

    private async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private static async Task<DotDATNItem> TaoDotAsync(HttpClient client, DateOnly batDau)
    {
        var req = new DotDATNRequest(CS, $"QD{Guid.NewGuid():N}"[..14], "Đợt UC-3b", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await client.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }

    /// <summary>SV vào đợt + đề tài LyThuyet đã duyệt + GVHD GV001 + GVĐD (mã) + xét giao + QĐ + T04 (đang thực hiện).</summary>
    private async Task<long> ChuanBiAsync(HttpClient pdt, long dotId, string maSV, string gvdd)
    {
        var hoSo = (await ThemAsync(pdt, dotId, maSV)).Single();
        var gv = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var boMon = await BoMonIdAsync("CAU");
        var de = await Doc<DeTaiItem>(await gv.PostAsJsonAsync("/api/v1/de-tai", new
        {
            dotId, boMonId = boMon, tenDeTai = $"Đề tài QD {Guid.NewGuid():N}"[..24], loaiDeTai = "LyThuyet",
        }, Json, Ct));
        await tbm.PostAsJsonAsync($"/api/v1/de-tai/{de.Id}/duyet", new { dongY = true }, Json, Ct);
        var gvhdId = await GiangVienIdAsync("GV001");
        var gvddId = await GiangVienIdAsync(gvdd);
        var pc = await tbm.PostAsJsonAsync("/api/v1/de-tai/phan-cong", new
        {
            svTrongDotId = hoSo, gvhdId, gvddId = (long?)gvddId, dongHDIds = Array.Empty<long>(), deTaiId = de.Id, vuotQuotaXacNhan = false,
        }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, pc.StatusCode);
        await using (var scope = factory.CreateScope())
        {
            var kq = await scope.ServiceProvider.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotId, null, ct: Ct);
            Assert.Empty(kq.Loi);
        }
        var qd = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dotId}/quyet-dinh-giao",
            new QuyetDinhGiaoRequest($"QD-QD-{Guid.NewGuid():N}"[..20], Today(0), null, [hoSo], "Hiệu trưởng"), Json, Ct);
        Assert.Equal(HttpStatusCode.OK, qd.StatusCode);
        await using (var scope = factory.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INhacViecService>().ChayAsync(factory.Clock.Today, Ct);
        }
        Assert.Equal(TrangThaiSVTrongDot.DANG_THUC_HIEN, await TrangThaiAsync(hoSo));
        return hoSo;
    }

    [Fact]
    public async Task Ban_chinh_DOCX_bi_tu_choi_khi_bat_chi_chap_nhan_PDF()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(TaoDocx()), "File", "quyen.docx");
        await AssertLoiAsync(await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", form, Ct), "UPM_QUYEN_BAN_CHINH_PHAI_PDF");
        Assert.Equal(TrangThaiSVTrongDot.DANG_THUC_HIEN, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task File_gia_mao_duoi_pdf_bi_tu_choi_theo_noi_dung()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("MZ\x90\x00 exe gia mao"u8.ToArray()), "File", "quyen.pdf");
        await AssertLoiAsync(await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", form, Ct), "UPM_TEP_NOI_DUNG_KHONG_KHOP_DUOI");
        Assert.Equal(TrangThaiSVTrongDot.DANG_THUC_HIEN, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task Ban_chinh_PDF_kem_DOCX_dinh_kem_duoc_luu_rieng()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hoSo = await ChuanBiAsync(pdt, dot.Id, "6551019001", gvdd: "GV003");
        var sv = await Login("sv.6551019001");

        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("%PDF-1.4 ban chinh"u8.ToArray()), "File", "quyen.pdf");
        form.Add(new ByteArrayContent(TaoDocx()), "FileDinhKem", "phu-luc.docx");
        var pb = await Doc<PhienBanQuyenItem>(await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", form, Ct));

        await using var scope = factory.CreateScope();
        var row = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().PhienBanQuyen.AsNoTracking()
            .SingleAsync(x => x.Id == pb.Id, Ct);
        Assert.NotNull(row.FileDinhKemId);
        Assert.NotEqual(row.FileId, row.FileDinhKemId!.Value);
    }

    /// <summary>Một file DOCX tối thiểu (zip có word/document.xml) để test kiểm nội dung.</summary>
    private static byte[] TaoDocx()
    {
        using var ms = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(ms, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntry("word/document.xml");
        }
        return ms.ToArray();
    }

    private static async Task<PhienBanQuyenItem> NopQuyenAsync(HttpClient sv, long hoSoId, string tenFile, string noiDung)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(noiDung)), "File", tenFile);
        return await Doc<PhienBanQuyenItem>(await sv.PostAsync($"/api/v1/svtrongdot/{hoSoId}/quyen", form, Ct));
    }

    private async Task<List<long>> ThemAsync(HttpClient pdt, long dotId, string maSV)
    {
        var ids = await IdsAsync(maSV);
        var res = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dotId}/sinh-vien", new[] { new HoSoTrongDotRequest(ids.SinhVienId, ids.CTDTId) }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.DotId == dotId && x.SinhVienId == ids.SinhVienId).Select(x => x.Id).ToListAsync(Ct);
    }

    private async Task<(long SinhVienId, long CTDTId)> IdsAsync(string maSV)
    {
        await factory.SeedAsync(Ct);
        await using var scope = factory.CreateScope();
        var sv = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SinhVien
            .Where(x => x.MaSV == maSV).Select(x => new { x.Id, x.CTDTId }).SingleAsync(Ct);
        return (sv.Id, sv.CTDTId);
    }

    private async Task<long> CtdtIdAsync(string maSV) => (await IdsAsync(maSV)).CTDTId;

    private async Task<long> BoMonIdAsync(string maBM)
    {
        await factory.SeedAsync(Ct);
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().BoMon
            .Where(x => x.MaBM == maBM && x.Khoa.CoSoId == CS && x.Khoa.MaKhoa == "CT").Select(x => x.Id).SingleAsync(Ct);
    }

    private async Task<long> GiangVienIdAsync(string maGV)
    {
        await factory.SeedAsync(Ct);
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.MaGV == maGV).Select(x => x.Id).SingleAsync(Ct);
    }

    /// <summary>
    /// Bật kiểm tra đạo văn cho khoa × chương trình bằng CHÍNH dòng ThamSoDaoVan đã seed (không thêm dòng trùng khóa).
    /// Trả về Id; <see cref="XoaThamSoDaoVanAsync"/> khôi phục trạng thái ban đầu.
    /// </summary>
    private async Task<long> BatDaoVanAsync(long ctdtId, decimal nguong)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var ct = await db.ChuongTrinhDaoTao.AsNoTracking().Where(x => x.Id == ctdtId).Select(x => new { x.KhoaId, x.ChuongTrinh }).SingleAsync(Ct);
        var ts = await db.ThamSoDaoVan.SingleAsync(x => x.KhoaId == ct.KhoaId && x.ChuongTrinh == ct.ChuongTrinh, Ct);
        ts.Bat = true;
        ts.NguongPhanTram = nguong;
        await db.SaveChangesAsync(Ct);
        return ts.Id;
    }

    private async Task XoaThamSoDaoVanAsync(long id)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var ts = await db.ThamSoDaoVan.SingleAsync(x => x.Id == id, Ct);
        ts.Bat = false;
        ts.NguongPhanTram = 25m;
        await db.SaveChangesAsync(Ct);
    }

    private async Task<TrangThaiSVTrongDot> TrangThaiAsync(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.Id == hoSoId).Select(x => x.TrangThai).SingleAsync(Ct);
    }

    private static async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }

    private static async Task AssertLoiAsync(HttpResponseMessage res, string code)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        var mongDoi = Upm.Domain.Common.DomainException.LaLoiTuChoiQuyen(code) ? HttpStatusCode.Forbidden : HttpStatusCode.UnprocessableEntity;
        Assert.True(res.StatusCode == mongDoi, $"Mong đợi {(int)mongDoi} {code}, nhận {(int)res.StatusCode}: {body}");
        Assert.Equal(code, JsonDocument.Parse(body).RootElement.GetProperty("code").GetString());
    }
}
