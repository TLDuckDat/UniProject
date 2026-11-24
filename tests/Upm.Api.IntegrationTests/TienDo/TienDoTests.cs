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
using Upm.Application.DonTuTongQuat;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Workflow;

namespace Upm.Api.IntegrationTests.TienDo;

/// <summary>
/// UC-3a trên SQL Server thật: mốc tự sinh, phiếu riêng cho từng SV (nhóm), báo cáo + cam kết AI (C07), nhận xét,
/// job nhắc việc không gửi trùng, C01/C02 gửi SV+GVHD+BM, bỏ 2 mốc chỉ gợi ý RUT, gia hạn (C05), xin dừng → RUT (C04).
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class TienDoTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ================================================================= Mốc tiến độ

    [Fact]
    public async Task Dot_moi_sinh_3_moc_voi_han_mac_dinh_theo_tuan()
    {
        var pdt = await Login("pdt");
        var batDau = Today(-1);
        var dot = await TaoDotAsync(pdt, batDau);

        var mocs = await Doc<List<MocTienDoItem>>(await pdt.GetAsync($"/api/v1/tien-do/moc?dotId={dot.Id}", Ct));

        Assert.Equal(3, mocs.Count);
        Assert.Equal(batDau.AddDays(27), mocs.Single(x => x.MaMoc == MaMocTienDo.M1).NgayHan);
        Assert.Equal(batDau.AddDays(62), mocs.Single(x => x.MaMoc == MaMocTienDo.M2).NgayHan);
        Assert.Equal(batDau.AddDays(84), mocs.Single(x => x.MaMoc == MaMocTienDo.M3).NgayHan);
        Assert.Equal(60m, mocs.Single(x => x.MaMoc == MaMocTienDo.M2).YeuCauToiThieuPct);
    }

    // ================================================================= Phiếu giao nhiệm vụ cho nhóm

    [Fact]
    public async Task Nhom_2_SV_co_phieu_rieng_va_PDF_dung_dinh_dang()
    {
        var pdt = await Login("pdt");
        var gv = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var boMon = await BoMonIdAsync("CAU");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var hsA = (await ThemAsync(pdt, dot.Id, "6551019001")).Single();
        var hsB = (await ThemAsync(pdt, dot.Id, "6551019005")).Single();
        var deTai = await TaoDeTaiNhomAsync(gv, tbm, dot.Id, boMon);
        var gv1 = await GiangVienIdAsync("GV001");
        Assert.Equal(HttpStatusCode.OK, (await PhanCongAsync(tbm, hsA, deTai.Id, gv1)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PhanCongAsync(tbm, hsB, deTai.Id, gv1)).StatusCode);

        var phieuA = await Doc<PhieuGiaoNhiemVuItem>(await gv.PutAsJsonAsync($"/api/v1/svtrongdot/{hsA}/phieu-giao-nhiem-vu",
            new PhieuGiaoNhiemVuRequest("Thiết kế cầu thép phần A", "Bản vẽ và thuyết minh", Today(0)), Json, Ct));
        var phieuB = await Doc<PhieuGiaoNhiemVuItem>(await gv.PutAsJsonAsync($"/api/v1/svtrongdot/{hsB}/phieu-giao-nhiem-vu",
            new PhieuGiaoNhiemVuRequest("Khảo sát đường bộ phần B", null, Today(0)), Json, Ct));

        // Mỗi SV một phiếu riêng, nội dung không lẫn.
        Assert.NotEqual(phieuA.Id, phieuB.Id);
        Assert.Equal("Thiết kế cầu thép phần A", (await Doc<PhieuGiaoNhiemVuItem>(await gv.GetAsync($"/api/v1/svtrongdot/{hsA}/phieu-giao-nhiem-vu", Ct))).NoiDungNhiemVu);
        Assert.Equal("Khảo sát đường bộ phần B", (await Doc<PhieuGiaoNhiemVuItem>(await gv.GetAsync($"/api/v1/svtrongdot/{hsB}/phieu-giao-nhiem-vu", Ct))).NoiDungNhiemVu);

        // GV không phải GVHD của hồ sơ không lập được phiếu.
        var gv3 = await Login("gv003");
        await AssertLoiAsync(await gv3.PutAsJsonAsync($"/api/v1/svtrongdot/{hsA}/phieu-giao-nhiem-vu",
            new PhieuGiaoNhiemVuRequest("Lập trái phép", null, Today(0)), Json, Ct), "UPM_PERMISSION_DENIED");

        var pdf = await gv.GetAsync($"/api/v1/svtrongdot/{hsA}/phieu-giao-nhiem-vu/pdf", Ct);
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        var bytes = await pdf.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 0, 4));
    }

    // ================================================================= Nộp báo cáo, C07, C02, nhận xét

    [Fact]
    public async Task Nop_bao_cao_can_cam_ket_AI_C07_va_duoi_yeu_cau_la_CanhBao_C02()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var (hoSo, gvId, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001");
        var sv = await Login("sv.6551019001");
        var mocs = await Doc<List<MocTienDoItem>>(await pdt.GetAsync($"/api/v1/tien-do/moc?dotId={dot.Id}", Ct));
        var m2 = mocs.Single(x => x.MaMoc == MaMocTienDo.M2).Id;

        // C07: thiếu cam kết AI → bị chặn.
        using (var thieu = new MultipartFormDataContent())
        {
            thieu.Add(new StringContent(m2.ToString(System.Globalization.CultureInfo.InvariantCulture)), "mocTienDoId");
            thieu.Add(new StringContent("40"), "tyLeHoanThanhPct");
            thieu.Add(new StringContent("false"), "camKetAI");
            thieu.Add(new ByteArrayContent("%PDF-1.4 test"u8.ToArray()), "file", "bao-cao.pdf");
            var res = await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/bao-cao", thieu, Ct);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
            Assert.Contains("UPM_C07_CAM_KET_BAT_BUOC", await res.Content.ReadAsStringAsync(Ct));
        }

        // File không đúng định dạng bị chặn.
        using (var exe = new MultipartFormDataContent())
        {
            exe.Add(new StringContent(m2.ToString(System.Globalization.CultureInfo.InvariantCulture)), "mocTienDoId");
            exe.Add(new StringContent("40"), "tyLeHoanThanhPct");
            exe.Add(new StringContent("true"), "camKetAI");
            exe.Add(new ByteArrayContent(new byte[] { 0x4D, 0x5A }), "file", "virus.exe");
            var res = await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/bao-cao", exe, Ct);
            Assert.Contains("UPM_TEP_DINH_DANG", await res.Content.ReadAsStringAsync(Ct));
        }

        // Hợp lệ nhưng 40% < 60% yêu cầu M2 → CanhBao (C02).
        using (var hop = new MultipartFormDataContent())
        {
            hop.Add(new StringContent(m2.ToString(System.Globalization.CultureInfo.InvariantCulture)), "mocTienDoId");
            hop.Add(new StringContent("40"), "tyLeHoanThanhPct");
            hop.Add(new StringContent("true"), "camKetAI");
            hop.Add(new ByteArrayContent("%PDF-1.4 bao cao"u8.ToArray()), "file", "bao-cao.pdf");
            var bao = await Doc<BaoCaoTienDoItem>(await sv.PostAsync($"/api/v1/svtrongdot/{hoSo}/bao-cao", hop, Ct));
            Assert.Equal(KetQuaTienDo.CanhBao, bao.KetQua);
            Assert.True(bao.CamKetAI);
            Assert.NotNull(bao.FileId);

            // Lưu hash SHA-256 của file (không để trống).
            await using var scope = factory.CreateScope();
            var tep = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().TepDinhKem
                .SingleAsync(x => x.Id == bao.FileId!.Value, Ct);
            Assert.Equal(64, tep.HashSHA256.Length);

            // GVHD nhận xét và chấm điểm.
            var gv = await Login("gv001");
            var nhanXet = await Doc<BaoCaoTienDoItem>(await gv.PostAsJsonAsync($"/api/v1/bao-cao-tien-do/{bao.Id}/nhan-xet",
                new NhanXetBaoCaoRequest(7.5m, "Tiến độ chậm, cần bổ sung."), Json, Ct));
            Assert.Equal(7.5m, nhanXet.DiemTienDo);
        }

        var cuaToi = await Doc<List<HoSoTienDoItem>>(await sv.GetAsync($"/api/v1/tien-do/cua-toi?dotId={dot.Id}", Ct));
        var moc2 = Assert.Single(cuaToi).CacMoc.Single(x => x.MaMoc == MaMocTienDo.M2);
        Assert.Equal(KetQuaTienDo.CanhBao, moc2.TrangThai);
        Assert.True(moc2.BaoCaoMoiNhat!.CamKetAI);
        Assert.Equal(gvId, cuaToi[0].GVHDId);
    }

    // ================================================================= Job nhắc việc: không gửi trùng

    [Fact]
    public async Task Job_nhac_viec_khong_gui_trung_va_chuyen_T04()
    {
        var pdt = await Login("pdt");
        // Đợt bắt đầu 25 ngày trước → mốc M1 còn 2 ngày: nhắc trước hạn.
        var dot = await TaoDotAsync(pdt, Today(-25));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001", chayNhacViec: false);
        var truoc = factory.Email.DaGui.Count;

        var lan1 = await ChayNhacViecAsync();
        var guiMoi = factory.Email.DaGui.Skip(truoc).ToArray();

        Assert.Contains(guiMoi, x => x.To == "6551019001@st.utc.edu.vn" && x.Subject.StartsWith("Sắp đến hạn", StringComparison.Ordinal));
        Assert.True(lan1.SoEmail > 0);

        // Chạy lại trong cùng ngày: không gửi thêm lần nào.
        var lan2 = await ChayNhacViecAsync();
        Assert.Equal(0, lan2.SoEmail);
        Assert.Equal(0, lan2.SoThongBao);
        Assert.Equal(guiMoi.Length, factory.Email.DaGui.Skip(truoc).Count());

        // Đúng một bản ghi nhắc cho hồ sơ + loại + hạn.
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(1, await db.LichNhacViec.CountAsync(x => x.SVTrongDotId == hoSo && x.LoaiNhac == LoaiNhac.MocTienDo, Ct));
    }

    // ================================================================= C01 quá hạn + bỏ 2 mốc → gợi ý RUT (không tự động)

    [Fact]
    public async Task Bo_hai_moc_chi_goi_y_RUT_cho_Bo_mon_khong_tu_dong_chuyen()
    {
        var pdt = await Login("pdt");
        var tbm = await Login("tbm.cau");
        // Đợt bắt đầu 70 ngày trước: M1 (cuối tuần 4) và M2 (cuối tuần 9) đều đã quá hạn, không nộp báo cáo.
        var dot = await TaoDotAsync(pdt, Today(-70));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019004");

        var cham = await Doc<List<HoSoTienDoItem>>(await tbm.GetAsync($"/api/v1/tien-do/bo-mon?dotId={dot.Id}", Ct));
        var h = cham.Single(x => x.SVTrongDotId == hoSo);
        Assert.True(h.CanNhacRut);
        Assert.All(h.CacMoc.Where(m => m.MaMoc != MaMocTienDo.M3), m => Assert.Equal(KetQuaTienDo.KhongNop, m.TrangThai));

        // Không tự động chuyển trạng thái (chỉ gợi ý).
        await using var scope = factory.CreateScope();
        Assert.Equal(TrangThaiSVTrongDot.DANG_THUC_HIEN,
            await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == hoSo).Select(x => x.TrangThai).SingleAsync(Ct));

        // Job cảnh báo C01 gửi cho SV và GVHD (mã trong tiêu đề).
        await ChayNhacViecAsync();
        Assert.Contains(factory.Email.DaGui, x => x.To == "6551019004@st.utc.edu.vn" && x.Subject.StartsWith("[C01]", StringComparison.Ordinal));
    }

    // ================================================================= C05 gia hạn, C04 xin dừng → RUT

    [Fact]
    public async Task C05_gia_han_phai_sau_han_cu_va_C04_xin_dung_duyet_roi_chuyen_RUT()
    {
        var pdt = await Login("pdt");
        var gv = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var dot = await TaoDotAsync(pdt, Today(-25));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001");
        var sv = await Login("sv.6551019001");
        var mocs = await Doc<List<MocTienDoItem>>(await pdt.GetAsync($"/api/v1/tien-do/moc?dotId={dot.Id}", Ct));
        var hanM1 = mocs.Single(x => x.MaMoc == MaMocTienDo.M1).NgayHan;

        var don = await Doc<DonTienDoItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tien-do",
            new DonTienDoTaoRequest(LoaiDon.GiaHan, "Cần thêm thời gian thu thập số liệu."), Json, Ct));

        // Hạn mới không sau hạn cũ → bị chặn (C05).
        await AssertLoiAsync(await gv.PostAsJsonAsync($"/api/v1/tien-do/don/{don.DonTuId}/duyet",
            new DuyetDonTienDoRequest(true, hanM1, null), Json, Ct), "UPM_C05_HAN_MOI_KHONG_HOP_LE");

        var duyetGiaHan = await gv.PostAsJsonAsync($"/api/v1/tien-do/don/{don.DonTuId}/duyet",
            new DuyetDonTienDoRequest(true, hanM1.AddDays(14), null), Json, Ct);
        Assert.True(duyetGiaHan.StatusCode == HttpStatusCode.NoContent, await duyetGiaHan.Content.ReadAsStringAsync(Ct));
        var sauGiaHan = await Doc<List<HoSoTienDoItem>>(await sv.GetAsync($"/api/v1/tien-do/cua-toi?dotId={dot.Id}", Ct));
        var m1 = sauGiaHan.Single().CacMoc.Single(x => x.MaMoc == MaMocTienDo.M1);
        Assert.Equal(hanM1.AddDays(14), m1.HanHieuLuc);
        Assert.True(m1.DaGiaHan);

        // C04: SV xin dừng; Trưởng BM duyệt → hồ sơ chuyển RUT (T06) với lý do.
        var (hoSo2, _, _) = await DuaDenDangThucHienAsync(pdt, (await TaoDotAsync(pdt, Today(-1))).Id, "6551019004");
        var sv4 = await Login("sv.6551019004");
        var xinDung = await Doc<DonTienDoItem>(await sv4.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo2}/don-tien-do",
            new DonTienDoTaoRequest(LoaiDon.XinDung, "Chuyển ngành, xin dừng ĐATN."), Json, Ct));
        var duyetDung = await tbm.PostAsJsonAsync($"/api/v1/tien-do/don/{xinDung.DonTuId}/duyet",
            new DuyetDonTienDoRequest(true, null, "Đồng ý cho dừng theo đơn."), Json, Ct);
        Assert.True(duyetDung.StatusCode == HttpStatusCode.NoContent, await duyetDung.Content.ReadAsStringAsync(Ct));

        await using var scope = factory.CreateScope();
        Assert.Equal(TrangThaiSVTrongDot.RUT,
            await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot.Where(x => x.Id == hoSo2).Select(x => x.TrangThai).SingleAsync(Ct));
    }

    [Fact]
    public async Task C03_tam_dung_qua_khung_don_PDT_dong_y_moi_chuyen_T05_va_loi_thi_giu_nguyen()
    {
        var pdt = await Login("pdt");
        var gv = await Login("gv001");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001");
        var sv = await Login("sv.6551019001");

        // Chỉ SV chính chủ tạo đơn: giảng viên không tạo được.
        var gvTao = await gv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tu",
            new DonTuTaoRequest(LoaiDon.TamDung, "Nghỉ học tạm thời."), Json, Ct);
        Assert.False(gvTao.IsSuccessStatusCode);

        var don = await Doc<DonTuTongQuatItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tu",
            new DonTuTaoRequest(LoaiDon.TamDung, "Nghỉ học tạm thời 1 học kỳ theo quyết định trường."), Json, Ct));
        Assert.Equal(TrangThaiDonTu.ChoXuLy, don.TrangThai);
        Assert.Equal(Today(0).AddDays(7), don.HanXuLy); // hạn xử lý = ngày gửi + 7 ngày (cấu hình CauHinhLuongDon)

        // Mỗi hồ sơ chỉ một đơn cùng loại đang chờ.
        await AssertLoiAsync(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tu",
            new DonTuTaoRequest(LoaiDon.TamDung, "Gửi lại."), Json, Ct), "UPM_DON_DANG_CHO_XU_LY");

        // Hộp đơn chờ xử lý của Phòng ĐT có đơn này.
        var cho = await Doc<List<DonTuTongQuatItem>>(await pdt.GetAsync("/api/v1/don-tu/cho-xu-ly", Ct));
        Assert.Contains(cho, x => x.Id == don.Id);

        // Từ chối bắt buộc lý do.
        await AssertLoiAsync(await pdt.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly",
            new DonTuXuLyRequest(false, " "), Json, Ct), "UPM_DON_LY_DO_TU_CHOI_BAT_BUOC");

        var trangThaiHocTapGoc = TrangThaiHocTap.NghiTamThoi;
        // Đồng ý khi SV chưa được xác nhận nghỉ học tạm thời: máy trạng thái chặn T05, đơn vẫn chờ xử lý.
        var dongYSomNhung = await pdt.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly", new DonTuXuLyRequest(true, null), Json, Ct);
        Assert.False(dongYSomNhung.IsSuccessStatusCode);
        await using (var scope = factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            Assert.Equal(TrangThaiSVTrongDot.DANG_THUC_HIEN,
                await db.SVTrongDot.Where(x => x.Id == hoSo).Select(x => x.TrangThai).SingleAsync(Ct));
            Assert.Equal(TrangThaiDonTu.ChoXuLy, await db.DonTu.Where(x => x.Id == don.Id).Select(x => x.TrangThai).SingleAsync(Ct));

            // Chuẩn bị dữ liệu test: QLĐT ghi nhận SV nghỉ học tạm thời (điều kiện của T05). Trả lại sau test vì DB dùng chung.
            var sinhVien = await db.SinhVien.SingleAsync(x => x.MaSV == "6551019001", Ct);
            trangThaiHocTapGoc = sinhVien.TrangThaiHocTap;
            sinhVien.TrangThaiHocTap = TrangThaiHocTap.NghiTamThoi;
            await db.SaveChangesAsync(Ct);
        }

        try
        {
            var dongY = await pdt.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly", new DonTuXuLyRequest(true, null), Json, Ct);
            Assert.True(dongY.StatusCode == HttpStatusCode.NoContent, await dongY.Content.ReadAsStringAsync(Ct));

            await using var scope2 = factory.CreateScope();
            var db2 = scope2.ServiceProvider.GetRequiredService<UpmDbContext>();
            Assert.Equal(TrangThaiSVTrongDot.TAM_DUNG,
                await db2.SVTrongDot.Where(x => x.Id == hoSo).Select(x => x.TrangThai).SingleAsync(Ct));
            var sauDuyet = await db2.DonTu.Where(x => x.Id == don.Id).Select(x => new { x.TrangThai, x.KetQuaXuLy }).SingleAsync(Ct);
            Assert.Equal(TrangThaiDonTu.DaDuyet, sauDuyet.TrangThai);
            Assert.Equal("Đã chuyển tạm dừng (T05).", sauDuyet.KetQuaXuLy);
        }
        finally
        {
            await using var scopeDon = factory.CreateScope();
            var dbDon = scopeDon.ServiceProvider.GetRequiredService<UpmDbContext>();
            var svTra = await dbDon.SinhVien.SingleAsync(x => x.MaSV == "6551019001", Ct);
            svTra.TrangThaiHocTap = trangThaiHocTapGoc;
            await dbDon.SaveChangesAsync(Ct);
        }
    }

    /// <summary>P2.3: duyệt gia hạn qua khung đơn chung (xu-ly) áp hạn mới; hạn không hợp lệ bị chặn và đơn vẫn chờ xử lý.</summary>
    [Fact]
    public async Task P23_xu_ly_chung_gia_han_ap_hieu_luc_va_chan_han_khong_hop_le()
    {
        var pdt = await Login("pdt");
        var gv = await Login("gv001");
        var dot = await TaoDotAsync(pdt, Today(-25));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001");
        var sv = await Login("sv.6551019001");
        var mocs = await Doc<List<MocTienDoItem>>(await pdt.GetAsync($"/api/v1/tien-do/moc?dotId={dot.Id}", Ct));
        var hanM1 = mocs.Single(x => x.MaMoc == MaMocTienDo.M1).NgayHan;
        var don = await Doc<DonTienDoItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tien-do",
            new DonTienDoTaoRequest(LoaiDon.GiaHan, "Cần thêm thời gian (kiểm khung chung)."), Json, Ct));

        // Hạn mới không sau hạn cũ: bị chặn, đơn vẫn chờ xử lý (C05).
        await AssertLoiAsync(await gv.PostAsJsonAsync($"/api/v1/don-tu/{don.DonTuId}/xu-ly",
            new DonTuXuLyRequest(true, null, hanM1), Json, Ct), "UPM_C05_HAN_MOI_KHONG_HOP_LE");
        await using (var scope = factory.CreateScope())
        {
            var row = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DonTu.AsNoTracking()
                .Where(x => x.Id == don.DonTuId).Select(x => new { x.TrangThai, x.HanMoi }).SingleAsync(Ct);
            Assert.Equal(TrangThaiDonTu.ChoXuLy, row.TrangThai);
            Assert.Null(row.HanMoi);
        }

        // Hạn hợp lệ: đơn duyệt xong, hạn mới được ghi trên đơn.
        var hanMoi = hanM1.AddDays(14);
        Assert.Equal(HttpStatusCode.NoContent,
            (await gv.PostAsJsonAsync($"/api/v1/don-tu/{don.DonTuId}/xu-ly", new DonTuXuLyRequest(true, null, hanMoi), Json, Ct)).StatusCode);
        await using var scope2 = factory.CreateScope();
        var fin = await scope2.ServiceProvider.GetRequiredService<UpmDbContext>().DonTu.AsNoTracking()
            .Where(x => x.Id == don.DonTuId).Select(x => new { x.TrangThai, x.HanMoi }).SingleAsync(Ct);
        Assert.Equal(TrangThaiDonTu.DaDuyet, fin.TrangThai);
        Assert.Equal(hanMoi, fin.HanMoi);
    }

    /// <summary>P2.1b: luồng N bước — GVHD duyệt bước 1 thì đơn sang bước 2 (PĐT), PĐT duyệt bước cuối thì đơn DaDuyet.</summary>
    [Fact]
    public async Task P21b_luong_hai_buoc_GVHD_roi_PDT_duyet_xong_don()
    {
        var pdt = await Login("pdt");
        var gv = await Login("gv001");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001");
        var sv = await Login("sv.6551019001");
        await CauHinhVangBaoVeHaiBuocAsync();
        try
        {
            var don = await Doc<DonTuTongQuatItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tu",
                new DonTuTaoRequest(LoaiDon.VangBaoVe, "Vắng buổi bảo vệ có lý do."), Json, Ct));
            Assert.Equal(1, don.BuocHienTai);

            // Bước 1 (GVHD của hồ sơ): thấy trong hộp và đồng ý → sang bước 2, đơn vẫn chờ.
            Assert.Contains((await Doc<List<DonTuTongQuatItem>>(await gv.GetAsync("/api/v1/don-tu/cho-xu-ly", Ct))), x => x.Id == don.Id);
            Assert.Equal(HttpStatusCode.NoContent,
                (await gv.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly", new DonTuXuLyRequest(true, null), Json, Ct)).StatusCode);
            await using (var scope = factory.CreateScope())
            {
                var row = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DonTu.AsNoTracking()
                    .Where(x => x.Id == don.Id).Select(x => new { x.BuocHienTai, x.TrangThai }).SingleAsync(Ct);
                Assert.Equal(2, row.BuocHienTai);
                Assert.Equal(TrangThaiDonTu.ChoXuLy, row.TrangThai);
            }

            // Bước 2 (PĐT): GVHD không còn thấy đơn; PĐT thấy và duyệt → đơn DaDuyet.
            Assert.DoesNotContain((await Doc<List<DonTuTongQuatItem>>(await gv.GetAsync("/api/v1/don-tu/cho-xu-ly", Ct))), x => x.Id == don.Id);
            Assert.Contains((await Doc<List<DonTuTongQuatItem>>(await pdt.GetAsync("/api/v1/don-tu/cho-xu-ly", Ct))), x => x.Id == don.Id);
            Assert.Equal(HttpStatusCode.NoContent,
                (await pdt.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly", new DonTuXuLyRequest(true, null), Json, Ct)).StatusCode);
            await using var scope2 = factory.CreateScope();
            var fin = await scope2.ServiceProvider.GetRequiredService<UpmDbContext>().DonTu.AsNoTracking()
                .Where(x => x.Id == don.Id).Select(x => new { x.TrangThai, x.KetQuaXuLy }).SingleAsync(Ct);
            Assert.Equal(TrangThaiDonTu.DaDuyet, fin.TrangThai);
            Assert.Equal("Đã duyệt.", fin.KetQuaXuLy);
        }
        finally
        {
            await XoaCauHinhVangBaoVeAsync();
        }
    }

    /// <summary>P2.1b: từ chối ở bước 1 kết thúc đơn (TuChoi), không chuyển sang bước 2.</summary>
    [Fact]
    public async Task P21b_tu_choi_o_buoc_mot_ket_thuc_don()
    {
        var pdt = await Login("pdt");
        var gv = await Login("gv001");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019001");
        var sv = await Login("sv.6551019001");
        await CauHinhVangBaoVeHaiBuocAsync();
        try
        {
            var don = await Doc<DonTuTongQuatItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tu",
                new DonTuTaoRequest(LoaiDon.VangBaoVe, "Vắng có lý do."), Json, Ct));
            await AssertLoiAsync(await gv.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly", new DonTuXuLyRequest(false, " "), Json, Ct),
                "UPM_DON_LY_DO_TU_CHOI_BAT_BUOC");
            Assert.Equal(HttpStatusCode.NoContent,
                (await gv.PostAsJsonAsync($"/api/v1/don-tu/{don.Id}/xu-ly", new DonTuXuLyRequest(false, "Chưa đủ minh chứng."), Json, Ct)).StatusCode);
            await using var scope = factory.CreateScope();
            var row = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().DonTu.AsNoTracking()
                .Where(x => x.Id == don.Id).Select(x => new { x.TrangThai, x.BuocHienTai }).SingleAsync(Ct);
            Assert.Equal(TrangThaiDonTu.TuChoi, row.TrangThai);
            Assert.Equal(1, row.BuocHienTai);
        }
        finally
        {
            await XoaCauHinhVangBaoVeAsync();
        }
    }

    /// <summary>Cấu hình tạm cho loại VangBaoVe (không dùng trong nghiệp vụ hiện tại): hai bước GVHD → PĐT. Xóa sau test.</summary>
    private async Task CauHinhVangBaoVeHaiBuocAsync()
    {
        await XoaCauHinhVangBaoVeAsync();
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        db.CauHinhLuongDon.Add(new CauHinhLuongDon { LoaiDon = LoaiDon.VangBaoVe, BuocSo = 1, VaiTroDuyet = VaiTroDuyetDon.GVHD, PhamVi = PhamViDuyet.HoSoGVHD, SoNgayXuLy = 3 });
        db.CauHinhLuongDon.Add(new CauHinhLuongDon { LoaiDon = LoaiDon.VangBaoVe, BuocSo = 2, VaiTroDuyet = VaiTroDuyetDon.PhongDaoTao, PhamVi = PhamViDuyet.CoSo, SoNgayXuLy = 5 });
        await db.SaveChangesAsync(Ct);
    }

    private async Task XoaCauHinhVangBaoVeAsync()
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UpmDbContext>().CauHinhLuongDon
            .Where(x => x.LoaiDon == LoaiDon.VangBaoVe).ExecuteDeleteAsync(Ct);
    }

    [Fact]
    public async Task Don_tien_do_chi_BM_cua_bo_mon_co_de_tai_duyet_duoc()
    {
        // BA (15.2): hồ sơ có đề tài thuộc BM CAU (HN). BM cùng khoa khác bộ môn (DUONG) và BM khác cơ sở (HCM/CAU) bị NOT_FOUND; BM CAU duyệt được.
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var (hoSo, _, _) = await DuaDenDangThucHienAsync(pdt, dot.Id, "6551019004");
        var sv = await Login("sv.6551019004");
        var xinDung = await Doc<DonTienDoItem>(await sv.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/don-tien-do",
            new DonTienDoTaoRequest(LoaiDon.XinDung, "Xin dừng ĐATN (kiểm phạm vi bộ môn)."), Json, Ct));
        var yeuCau = new DuyetDonTienDoRequest(true, null, "Đồng ý cho dừng theo đơn.");

        foreach (var tk in new[] { "tbm.duong", "tbm.cau.phu" })
        {
            await AssertLoiAsync(await (await Login(tk)).PostAsJsonAsync($"/api/v1/tien-do/don/{xinDung.DonTuId}/duyet", yeuCau, Json, Ct),
                "UPM_DON_NOT_FOUND");
        }

        var duyet = await (await Login("tbm.cau")).PostAsJsonAsync($"/api/v1/tien-do/don/{xinDung.DonTuId}/duyet", yeuCau, Json, Ct);
        Assert.True(duyet.StatusCode == HttpStatusCode.NoContent, await duyet.Content.ReadAsStringAsync(Ct));
    }

    // ================================================================= Helpers

    [Fact]
    public async Task Moc_khong_duoc_dat_nguoc_thu_tu_va_PDT_sua_duoc()
    {
        var pdt = await Login("pdt");
        var dot = await TaoDotAsync(pdt, Today(-1));
        var mocs = await Doc<List<MocTienDoItem>>(await pdt.GetAsync($"/api/v1/tien-do/moc?dotId={dot.Id}", Ct));
        var m1 = mocs.Single(x => x.MaMoc == MaMocTienDo.M1);
        var m2 = mocs.Single(x => x.MaMoc == MaMocTienDo.M2);

        // M2 đặt trước M1 → bị chặn; M1 đặt sau M2 → bị chặn.
        await AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/tien-do/moc/{m2.Id}",
            new CapNhatMocRequest(m1.NgayHan.AddDays(-1), 60m, null), Json, Ct), "UPM_MOC_THU_TU_KHONG_HOP_LE");
        await AssertLoiAsync(await pdt.PutAsJsonAsync($"/api/v1/tien-do/moc/{m1.Id}",
            new CapNhatMocRequest(m2.NgayHan.AddDays(1), null, null), Json, Ct), "UPM_MOC_THU_TU_KHONG_HOP_LE");

        // Đổi trong khoảng hợp lệ: thành công, và chưa có SV nộp nên số SV đã nộp = 0.
        var ok = await Doc<MocTienDoItem>(await pdt.PutAsJsonAsync($"/api/v1/tien-do/moc/{m2.Id}",
            new CapNhatMocRequest(m2.NgayHan.AddDays(-1), 60m, null), Json, Ct));
        Assert.Equal(m2.NgayHan.AddDays(-1), ok.NgayHan);
        Assert.Equal(0, ok.SoSVDaNop);
    }

    [Fact]
    public async Task Moc_da_qua_han_chi_Phong_DT_duoc_sua()
    {
        var pdt = await Login("pdt");
        var tbm = await Login("tbm.cau");
        var dot = await TaoDotAsync(pdt, Today(-100));
        var mocs = await Doc<List<MocTienDoItem>>(await pdt.GetAsync($"/api/v1/tien-do/moc?dotId={dot.Id}", Ct));
        var m1 = mocs.Single(x => x.MaMoc == MaMocTienDo.M1);
        Assert.True(m1.NgayHan < Today(0), "M1 phải đã qua hạn cho kịch bản này.");

        // Trưởng BM không sửa được mốc đã qua hạn; Phòng ĐT thì sửa được.
        await AssertLoiAsync(await tbm.PutAsJsonAsync($"/api/v1/tien-do/moc/{m1.Id}",
            new CapNhatMocRequest(m1.NgayHan.AddDays(1), null, null), Json, Ct), "UPM_PERMISSION_DENIED");
        var ok = await Doc<MocTienDoItem>(await pdt.PutAsJsonAsync($"/api/v1/tien-do/moc/{m1.Id}",
            new CapNhatMocRequest(m1.NgayHan.AddDays(1), null, null), Json, Ct));
        Assert.Equal(m1.NgayHan.AddDays(1), ok.NgayHan);
    }

    private static DateOnly Today(int offset) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(offset);

    private async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private static async Task<DotDATNItem> TaoDotAsync(HttpClient client, DateOnly batDau)
    {
        var req = new DotDATNRequest(CS, $"TD{Guid.NewGuid():N}"[..14], "Đợt UC-3a", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await client.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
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

    /// <summary>Đề tài nhóm 2 SV (chế tạo, MaxSV = 2) đã được Bộ môn duyệt.</summary>
    private static async Task<DeTaiItem> TaoDeTaiNhomAsync(HttpClient gv, HttpClient tbm, long dotId, long boMonId)
    {
        var de = await Doc<DeTaiItem>(await gv.PostAsJsonAsync("/api/v1/de-tai", new
        {
            dotId, boMonId, tenDeTai = $"Đề tài nhóm {Guid.NewGuid():N}"[..24], loaiDeTai = "CheTao", maxSV = 2,
        }, Json, Ct));
        return await Doc<DeTaiItem>(await tbm.PostAsJsonAsync($"/api/v1/de-tai/{de.Id}/duyet", new { dongY = true }, Json, Ct));
    }

    private static async Task<HttpResponseMessage> PhanCongAsync(HttpClient tbm, long hoSoId, long deTaiId, long gvhd) =>
        await tbm.PostAsJsonAsync("/api/v1/de-tai/phan-cong", new
        {
            svTrongDotId = hoSoId, gvhdId = gvhd, gvddId = (long?)null, dongHDIds = Array.Empty<long>(), deTaiId, vuotQuotaXacNhan = false,
        }, Json, Ct);

    /// <summary>
    /// Đưa một SV tới DANG_THUC_HIEN: đề tài đã duyệt → GVHD (GV001) → chạy xét → QĐ giao (T03) → job nhắc việc (T04).
    /// </summary>
    private async Task<(long HoSoId, long GvId, long DeTaiId)> DuaDenDangThucHienAsync(HttpClient pdt, long dotId, string maSV, bool chayNhacViec = true)
    {
        var hoSo = (await ThemAsync(pdt, dotId, maSV)).Single();
        var gv = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var boMon = await BoMonIdAsync("CAU");
        var de = await Doc<DeTaiItem>(await gv.PostAsJsonAsync("/api/v1/de-tai", new
        {
            dotId, boMonId = boMon, tenDeTai = $"Đề tài TD {Guid.NewGuid():N}"[..24], loaiDeTai = "LyThuyet",
        }, Json, Ct));
        await tbm.PostAsJsonAsync($"/api/v1/de-tai/{de.Id}/duyet", new { dongY = true }, Json, Ct);
        var gvId = await GiangVienIdAsync("GV001");
        Assert.Equal(HttpStatusCode.OK, (await PhanCongAsync(tbm, hoSo, de.Id, gvId)).StatusCode);

        await using (var scope = factory.CreateScope())
        {
            var kq = await scope.ServiceProvider.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotId, null, ct: Ct);
            Assert.Empty(kq.Loi);
        }
        var qd = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dotId}/quyet-dinh-giao",
            new QuyetDinhGiaoRequest($"QD-TD-{Guid.NewGuid():N}"[..20], Today(0), null, [hoSo], "Hiệu trưởng"), Json, Ct);
        Assert.Equal(HttpStatusCode.OK, qd.StatusCode);
        if (chayNhacViec) await ChayNhacViecAsync();
        return (hoSo, gvId, de.Id);
    }

    private async Task<KetQuaNhacViec> ChayNhacViecAsync()
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<INhacViecService>().ChayAsync(factory.Clock.Today, Ct);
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
