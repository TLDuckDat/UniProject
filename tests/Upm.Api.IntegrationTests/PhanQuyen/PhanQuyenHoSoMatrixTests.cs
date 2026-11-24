using System.Net;
using System.Text;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.DeTaiPhanCong;
using Upm.Application.QuyenDocDuyet;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.PhanQuyen;

/// <summary>
/// Ma trận quyền trên TỪNG hồ sơ SV (Phần 8–10): vai trò × thao tác → mã HTTP kỳ vọng.
/// Chặn IDOR: SV khác, GV ngoài phạm vi → 403 (không phải 200 hay 404). Đồng HD chỉ nhận xét, không chấm điểm.
/// Mỗi dòng trong bảng dưới là một ô của ma trận trong docs/PHAN-QUYEN.md mục 4.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class PhanQuyenHoSoMatrixTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ma_tran_quyen_tren_ho_so_SV_dung_vai_tro_va_pham_vi()
    {
        var pdt = await Login("pdt");
        var gvhd = await Login("gv001");
        var gvdd = await Login("gv002");
        var dongHd = await Login("gv003");
        var gvNgoai = await Login("gv004");
        var tbm = await Login("tbm.cau");
        var svChinh = await Login("sv.6551019001");
        var svKhac = await Login("sv.6551019004");

        var (dotId, hoSo, baoCaoId) = await ChuanBiHoSoAsync(pdt, gvhd, tbm);

        // ---- Ma trận: (thao tác, vai trò, gọi API, HTTP kỳ vọng)
        var ketQua = new List<string>();
        var cases = new List<(string Thao, string VaiTro, Func<HttpClient, Task<HttpResponseMessage>> Gui, HttpStatusCode Mong)>
        {
            // Xem phiếu: SV chính chủ, GVHD, PĐT, Trưởng BM trong cơ sở. GVĐD, đồng HD, GV ngoài, SV khác: không.
            ("Xem phiếu", "SV chính chủ", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.OK),
            ("Xem phiếu", "GVHD", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.OK),
            ("Xem phiếu", "PĐT", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.OK),
            ("Xem phiếu", "TBM", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.OK),
            ("Xem phiếu", "GVĐD", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.Forbidden),
            ("Xem phiếu", "Đồng HD", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.Forbidden),
            ("Xem phiếu", "GV ngoài", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.Forbidden),
            ("Xem phiếu", "SV khác", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu", Ct), HttpStatusCode.Forbidden),

            // Lập/sửa phiếu: chỉ GVHD còn hiệu lực.
            ("Lập phiếu", "GVHD", c => c.PutAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu",
                new PhieuGiaoNhiemVuRequest("Thiết kế cầu thép (cập nhật)", null, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))), Json, Ct), HttpStatusCode.OK),
            ("Lập phiếu", "GVĐD", c => c.PutAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu",
                new PhieuGiaoNhiemVuRequest("Lập trái phép", null, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))), Json, Ct), HttpStatusCode.Forbidden),
            ("Lập phiếu", "Đồng HD", c => c.PutAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu",
                new PhieuGiaoNhiemVuRequest("Lập trái phép", null, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))), Json, Ct), HttpStatusCode.Forbidden),
            ("Lập phiếu", "SV chính chủ", c => c.PutAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu",
                new PhieuGiaoNhiemVuRequest("Lập trái phép", null, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))), Json, Ct), HttpStatusCode.Forbidden),

            // Lịch sử quyển: SV chính chủ, GVHD, GVĐD, PĐT, TBM trong cơ sở. Đồng HD không đọc quyển.
            ("Xem lịch sử quyển", "SV chính chủ", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.OK),
            ("Xem lịch sử quyển", "GVHD", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.OK),
            ("Xem lịch sử quyển", "GVĐD", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.OK),
            ("Xem lịch sử quyển", "PĐT", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.OK),
            ("Xem lịch sử quyển", "Đồng HD", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.Forbidden),
            ("Xem lịch sử quyển", "GV ngoài", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.Forbidden),
            ("Xem lịch sử quyển", "SV khác", c => c.GetAsync($"/api/v1/svtrongdot/{hoSo}/quyen/lich-su", Ct), HttpStatusCode.Forbidden),

            // Nộp quyển: chỉ SV chính chủ (GV không có quyền HoSoCuaToi; SV khác bị từ chối theo chủ hồ sơ).
            ("Nộp quyển", "GVHD", c => NopQuyenAsync(c, hoSo), HttpStatusCode.Forbidden),
            ("Nộp quyển", "SV khác", c => NopQuyenAsync(c, hoSo), HttpStatusCode.Forbidden),

            // Ý kiến GVHD (D05): chỉ GVHD.
            ("Ý kiến GVHD", "GVĐD", c => c.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/y-kien-gvhd",
                new YKienGvhdRequest(true, null, 8m, null), Json, Ct), HttpStatusCode.Forbidden),
            ("Ý kiến GVHD", "Đồng HD", c => c.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/y-kien-gvhd",
                new YKienGvhdRequest(true, null, 8m, null), Json, Ct), HttpStatusCode.Forbidden),
            ("Ý kiến GVHD", "SV chính chủ", c => c.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/y-kien-gvhd",
                new YKienGvhdRequest(true, null, 8m, null), Json, Ct), HttpStatusCode.Forbidden),

            // Đọc duyệt (D06/D08/D10): chỉ GVĐD. GVHD không đọc duyệt quyển của chính mình.
            ("Đọc duyệt quyển", "GVHD", c => c.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
                new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, 8m, null), Json, Ct), HttpStatusCode.Forbidden),
            ("Đọc duyệt quyển", "Đồng HD", c => c.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
                new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, 8m, null), Json, Ct), HttpStatusCode.Forbidden),
            ("Đọc duyệt quyển", "GV ngoài", c => c.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
                new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, 8m, null), Json, Ct), HttpStatusCode.Forbidden),

            // Nhận xét báo cáo tiến độ: GVHD chấm điểm và nhận xét; đồng HD chỉ nhận xét (không điểm).
            ("Nhận xét (không điểm)", "GV ngoài", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(null, "GV ngoài"), Json, Ct), HttpStatusCode.Forbidden),
            ("Nhận xét (không điểm)", "GVĐD", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(null, "GVĐD"), Json, Ct), HttpStatusCode.Forbidden),
            ("Nhận xét (không điểm)", "SV chính chủ", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(null, "SV"), Json, Ct), HttpStatusCode.Forbidden),
            ("Nhận xét (không điểm)", "Đồng HD", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(null, "Đồng HD nhận xét"), Json, Ct), HttpStatusCode.OK),
            ("Chấm điểm tiến độ", "Đồng HD", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(7.5m, null), Json, Ct), HttpStatusCode.Forbidden),
            ("Chấm điểm tiến độ", "GVĐD", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(7.5m, null), Json, Ct), HttpStatusCode.Forbidden),
            ("Chấm điểm tiến độ", "GVHD", c => c.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{baoCaoId}/nhan-xet",
                new NhanXetBaoCaoRequest(7.5m, "GVHD nhận xét"), Json, Ct), HttpStatusCode.OK),
        };

        var theoVaiTro = new Dictionary<string, HttpClient>
        {
            ["SV chính chủ"] = svChinh,
            ["SV khác"] = svKhac,
            ["GVHD"] = gvhd,
            ["GVĐD"] = gvdd,
            ["Đồng HD"] = dongHd,
            ["GV ngoài"] = gvNgoai,
            ["PĐT"] = pdt,
            ["TBM"] = tbm,
        };

        foreach (var (thao, vaiTro, gui, mong) in cases)
        {
            var res = await gui(theoVaiTro[vaiTro]);
            if (res.StatusCode != mong)
            {
                ketQua.Add($"{thao} · {vaiTro}: mong {(int)mong}, nhận {(int)res.StatusCode} ({await res.Content.ReadAsStringAsync(Ct)})");
            }
        }
        Assert.Empty(ketQua);

        // Đồng HD nhận xét không được ghi đè nhận xét GVHD, và thất bại chấm điểm không được để lại điểm.
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var bao = await db.BaoCaoTienDo.AsNoTracking().SingleAsync(x => x.Id == baoCaoId, Ct);
        Assert.Equal("GVHD nhận xét", bao.GVHDNhanXet);
        Assert.Equal("Đồng HD nhận xét", bao.DongHDNhanXet);
        Assert.Equal(7.5m, bao.DiemTienDo);
    }

    [Fact]
    public async Task Tep_bao_cao_chi_mo_cho_nguoi_co_quyen_tren_ho_so()
    {
        var pdt = await Login("pdt");
        var gvhd = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var (_, _, baoCaoId) = await ChuanBiHoSoAsync(pdt, gvhd, tbm);
        const string noiDung = "%PDF-1.4 bao cao tien do";
        var tepId = await LuuTepAsync("bao-cao-tien-do.pdf", noiDung);
        await GanTepBaoCaoAsync(baoCaoId, tepId);

        var mong = new (string VaiTro, string TaiKhoan, HttpStatusCode Ma)[]
        {
            ("SV chính chủ", "sv.6551019001", HttpStatusCode.OK),
            ("GVHD", "gv001", HttpStatusCode.OK),
            ("Đồng HD", "gv003", HttpStatusCode.OK),
            ("GVĐD", "gv002", HttpStatusCode.Forbidden),
            ("SV khác", "sv.6551019004", HttpStatusCode.Forbidden),
            ("GV ngoài", "gv004", HttpStatusCode.Forbidden),
            ("PĐT", "pdt", HttpStatusCode.OK),
            ("TBM", "tbm.cau", HttpStatusCode.OK),
        };
        var sai = new List<string>();
        foreach (var (vaiTro, taiKhoan, ma) in mong)
        {
            var res = await (await Login(taiKhoan)).GetAsync($"/api/v1/tep/{tepId}", Ct);
            if (res.StatusCode != ma) sai.Add($"{vaiTro}: mong {(int)ma}, nhận {(int)res.StatusCode}");
            else if (ma == HttpStatusCode.OK) Assert.Equal(noiDung, await res.Content.ReadAsStringAsync(Ct));
        }
        Assert.Empty(sai);

        // Tệp không gắn với đối tượng nào → 422 UPM_TEP_NOT_FOUND (không lộ tệp của người khác).
        var khong = await (await Login("pdt")).GetAsync("/api/v1/tep/999999", Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, khong.StatusCode);
        Assert.Contains("UPM_TEP_NOT_FOUND", await khong.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task FK_cot_tep_chan_tham_chieu_toi_tep_khong_ton_tai()
    {
        var pdt = await Login("pdt");
        var gvhd = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var (_, _, baoCaoId) = await ChuanBiHoSoAsync(pdt, gvhd, tbm);

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var bao = await db.BaoCaoTienDo.SingleAsync(x => x.Id == baoCaoId, Ct);
        bao.FileId = 999999;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Tai_phien_ban_quyen_chi_mo_cho_GVHD_GVDD_va_SV_chinh_chu()
    {
        var pdt = await Login("pdt");
        var gvhd = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var (_, hoSo, _) = await ChuanBiHoSoAsync(pdt, gvhd, tbm);
        var tepId = await LuuTepAsync("quyen-v1.pdf", "%PDF-1.4 quyen");
        long phienBanId;
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            var pb = new PhienBanQuyen
            {
                SVTrongDotId = hoSo, SoPhienBan = 1, LoaiBan = LoaiBanQuyen.NopQuyen, FileId = tepId,
                HashSHA256 = new string('a', 64), KichThuocByte = 16, NgayNop = DateTime.UtcNow,
            };
            db.PhienBanQuyen.Add(pb);
            await db.SaveChangesAsync(Ct);
            phienBanId = pb.Id;
        }

        var mong = new (string VaiTro, string TaiKhoan, HttpStatusCode Ma)[]
        {
            ("SV chính chủ", "sv.6551019001", HttpStatusCode.OK),
            ("GVHD", "gv001", HttpStatusCode.OK),
            ("GVĐD", "gv002", HttpStatusCode.OK),
            ("Đồng HD", "gv003", HttpStatusCode.Forbidden),
            ("SV khác", "sv.6551019004", HttpStatusCode.Forbidden),
            ("GV ngoài", "gv004", HttpStatusCode.Forbidden),
        };
        var sai = new List<string>();
        foreach (var (vaiTro, taiKhoan, ma) in mong)
        {
            var res = await (await Login(taiKhoan)).GetAsync($"/api/v1/quyen/{phienBanId}/tai", Ct);
            if (res.StatusCode != ma) sai.Add($"{vaiTro}: mong {(int)ma}, nhận {(int)res.StatusCode}");
        }
        Assert.Empty(sai);
    }

    // ============================================================= Hỗ trợ

    /// <summary>Đợt, hồ sơ 6551019001, đề tài CAU đã duyệt, phân công GVHD/GVĐD/đồng HD, phiếu và một báo cáo tiến độ.</summary>
    private async Task<(long DotId, long HoSo, long BaoCaoId)> ChuanBiHoSoAsync(HttpClient pdt, HttpClient gvhd, HttpClient tbm)
    {
        var dot = await TaoDotAsync(pdt, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(-1));
        var hoSo = await ThemAsync(pdt, dot.Id, "6551019001");
        var boMon = await BoMonIdAsync("CAU");
        var de = await Doc<DeTaiItem>(await gvhd.PostAsJsonAsync("/api/v1/de-tai", new
        {
            dotId = dot.Id, boMonId = boMon, tenDeTai = $"Đề tài MT {Guid.NewGuid():N}"[..24], loaiDeTai = "LyThuyet",
        }, Json, Ct));
        Assert.Equal(HttpStatusCode.OK, (await tbm.PostAsJsonAsync($"/api/v1/de-tai/{de.Id}/duyet", new { dongY = true }, Json, Ct)).StatusCode);
        var phanCong = await tbm.PostAsJsonAsync("/api/v1/de-tai/phan-cong", new
        {
            svTrongDotId = hoSo, gvhdId = await GiangVienIdAsync("GV001"), gvddId = await GiangVienIdAsync("GV002"),
            dongHDIds = new[] { await GiangVienIdAsync("GV003") }, deTaiId = de.Id, vuotQuotaXacNhan = false,
        }, Json, Ct);
        Assert.True(phanCong.IsSuccessStatusCode, await phanCong.Content.ReadAsStringAsync(Ct));

        // Phiếu và báo cáo tiến độ (ghi trực tiếp để không phụ thuộc luồng mốc/xét giao).
        Assert.Equal(HttpStatusCode.OK, (await gvhd.PutAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/phieu-giao-nhiem-vu",
            new PhieuGiaoNhiemVuRequest("Thiết kế cầu thép", null, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))), Json, Ct)).StatusCode);
        var baoCaoId = await TaoBaoCaoAsync(dot.Id, hoSo);
        return (dot.Id, hoSo, baoCaoId);
    }

    /// <summary>Lưu nội dung vào kho tệp thật (IFileStorage) và tạo bản ghi TepDinhKem; trả về Id tệp.</summary>
    private async Task<long> LuuTepAsync(string tenGoc, string noiDung)
    {
        await using var scope = factory.CreateScope();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var ms = new MemoryStream(Encoding.UTF8.GetBytes(noiDung));
        var luu = await storage.LuuAsync(ms, tenGoc, "application/pdf", Ct);
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var tep = new TepDinhKem
        {
            TenGoc = tenGoc, ContentType = "application/pdf", KichThuocByte = luu.KichThuocByte,
            DuongDan = luu.DuongDan, HashSHA256 = luu.HashSHA256,
        };
        db.TepDinhKem.Add(tep);
        await db.SaveChangesAsync(Ct);
        return tep.Id;
    }

    private async Task GanTepBaoCaoAsync(long baoCaoId, long tepId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var bao = await db.BaoCaoTienDo.SingleAsync(x => x.Id == baoCaoId, Ct);
        bao.FileId = tepId;
        await db.SaveChangesAsync(Ct);
    }

    private async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private static Task<HttpResponseMessage> NopQuyenAsync(HttpClient c, long hoSo)
    {
        var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent("%PDF-1.4 quyen"u8.ToArray()), "File", "quyen.pdf");
        return c.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", form, Ct);
    }

    private static async Task<DotDATNItem> TaoDotAsync(HttpClient client, DateOnly batDau)
    {
        var req = new DotDATNRequest(CS, $"MT{Guid.NewGuid():N}"[..14], "Đợt ma trận quyền", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await client.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }

    /// <summary>Thêm SV vào đợt và trả về Id hồ sơ SVTrongDot.</summary>
    private async Task<long> ThemAsync(HttpClient pdt, long dotId, string maSV)
    {
        await factory.SeedAsync(Ct);
        long svId, ctdtId;
        await using (var scope = factory.CreateScope())
        {
            var sv = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SinhVien
                .Where(x => x.MaSV == maSV).Select(x => new { x.Id, x.CTDTId }).SingleAsync(Ct);
            (svId, ctdtId) = (sv.Id, sv.CTDTId);
        }
        var res = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dotId}/sinh-vien", new[] { new HoSoTrongDotRequest(svId, ctdtId) }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        await using var sc = factory.CreateScope();
        return await sc.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.DotId == dotId && x.SinhVienId == svId).Select(x => x.Id).SingleAsync(Ct);
    }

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

    /// <summary>Báo cáo tiến độ ở mốc M1 của đợt (CanhBao, có cam kết AI).</summary>
    private async Task<long> TaoBaoCaoAsync(long dotId, long hoSoId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var mocId = await db.MocTienDo.Where(x => x.DotId == dotId && x.MaMoc == MaMocTienDo.M1).Select(x => x.Id).SingleAsync(Ct);
        var bao = new BaoCaoTienDo
        {
            SVTrongDotId = hoSoId,
            MocTienDoId = mocId,
            NgayNop = DateTime.UtcNow,
            TyLeHoanThanhPct = 40m,
            KetQua = KetQuaTienDo.CanhBao,
            CamKetAI = true,
            ThoiDiemCamKetAI = DateTime.UtcNow,
        };
        db.BaoCaoTienDo.Add(bao);
        await db.SaveChangesAsync(Ct);
        return bao.Id;
    }

    private static async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }
}
