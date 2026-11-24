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
using Upm.Application.QuyenDocDuyet;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Workflow;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// UC-4 · Job xét điều kiện bảo vệ K1–K6 trên SQL Server thật: DUOC_BAO_VE (T10), HOAN_BAO_VE (T11, có hạn học kỳ liền kề),
/// PHAI_LAM_LAI (T12 do Phòng ĐT chạy lượt xét), thiếu ý kiến GVHD → lỗi theo SV, không dừng cả đợt.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class XetBaoVeTests(UpmApiFactory factory)
{
    private const long CS = 2; // cơ sở duy nhất (TP.HCM), Id 2

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Du_dieu_kien_bao_ve_chuyen_T10_va_luu_snapshot_K1_K6()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true);

        var kq = await ChayXetBaoVeAsync(dotId);

        var ketLuan = Assert.Single(kq.KetQua, x => x.SVTrongDotId == hoSo);
        Assert.Equal("DUOC_BAO_VE", ketLuan.KetLuan);
        Assert.Empty(kq.Loi);
        Assert.Equal(TrangThaiSVTrongDot.DUOC_BAO_VE, await TrangThaiAsync(hoSo));

        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var snap = await db.XetDieuKien.AsNoTracking().Where(x => x.SVTrongDotId == hoSo && x.LoaiXet == LoaiXet.BaoVe)
            .OrderByDescending(x => x.Id).FirstAsync(Ct);
        Assert.Equal("DUOC_BAO_VE", snap.KetQua);
        Assert.Equal(true, snap.K1_KyLuat);
        Assert.Equal(true, snap.K2_GVHD);
        Assert.Equal(true, snap.K3_GVDD);
        Assert.Equal(true, snap.K4_DuTC);
        Assert.Equal(true, snap.K5_Gpa);
        Assert.Equal(true, snap.K6_TTTN);
    }

    [Fact]
    public async Task GPA_duoi_1_90_chuyen_T11_HOAN_BAO_VE_kem_han_hoc_ky_lien_ke()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);

        var kq = await ChayXetBaoVeAsync(dotId);

        var ketLuan = Assert.Single(kq.KetQua, x => x.SVTrongDotId == hoSo);
        Assert.Equal("HOAN_BAO_VE", ketLuan.KetLuan);
        Assert.Contains("2026.2", ketLuan.LyDo); // hết học kỳ liền kề (D01)
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task GVHD_khong_dong_y_da_chuyen_T12_ngay_khi_ghi_y_kien_nen_job_bo_qua()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: false);

        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await TrangThaiAsync(hoSo));
        var kq = await ChayXetBaoVeAsync(dotId);
        Assert.DoesNotContain(kq.KetQua, x => x.SVTrongDotId == hoSo);
        Assert.DoesNotContain(kq.Loi, x => x.SVTrongDotId == hoSo);
    }

    [Fact]
    public async Task Ky_luat_dang_hieu_luc_lam_K1_truot_va_job_chuyen_T12_PHAI_LAM_LAI()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true);
        await ThemKyLuatDinhChiAsync(hoSo);

        var kq = await ChayXetBaoVeAsync(dotId);

        var ketLuan = Assert.Single(kq.KetQua, x => x.SVTrongDotId == hoSo);
        Assert.Equal("PHAI_LAM_LAI", ketLuan.KetLuan);
        Assert.Equal("C06", ketLuan.MaNgoaiLe);
        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await TrangThaiAsync(hoSo));
    }

    internal async Task ThemKyLuatDinhChiAsync(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var svId = await db.SVTrongDot.Where(x => x.Id == hoSoId).Select(x => x.SinhVienId).SingleAsync(Ct);
        db.KyLuatSV.Add(new KyLuatSV
        {
            SinhVienId = svId, MucKyLuat = "DinhChi", TuNgay = Today(-30), DenNgay = null, DinhChiHocTap = true,
            TruyCuuHinhSu = false, NguonCTSV = "TEST",
        });
        await db.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Thieu_y_kien_GVHD_bao_loi_cho_SV_do_con_SV_khac_van_xet()
    {
        var (dotId, hoSoCoYKien) = await DuaDenDaNopQuyenAsync(gvhdDongY: true);
        var (_, hoSoThieu) = await DuaDenDaNopQuyenAsync(gvhdDongY: null, dotIdDaCo: dotId, maSVMau: "6551019004");

        var kq = await ChayXetBaoVeAsync(dotId);

        Assert.Equal(2, kq.TongSo);
        Assert.Contains(kq.KetQua, x => x.SVTrongDotId == hoSoCoYKien);
        var loi = Assert.Single(kq.Loi);
        Assert.Equal(hoSoThieu, loi.SVTrongDotId);
        Assert.Equal("UPM_BAO_VE_THIEU_Y_KIEN_GVHD", loi.Code);
        Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN, await TrangThaiAsync(hoSoThieu));
    }

    /// <summary>
    /// Tái hiện 6551019107/108 của bộ demo: HOAN_BAO_VE cần ngày kết thúc học kỳ liền kề (D01); thiếu dòng LichHocKy thì
    /// hồ sơ không chuyển được. Nguyên tắc: lô không bỏ qua im lặng – hồ sơ phải nằm trong Loi của kết quả job (màn hình PĐT)
    /// kèm mã và lý do, và mọi hồ sơ trong lô đều có mặt ở KetQua hoặc Loi.
    /// </summary>
    [Fact]
    public async Task Lo_xet_bao_ve_khong_bo_qua_im_lang_ho_so_thieu_lich_hoc_ky_co_ly_do_trong_ket_qua()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await using (var scope = factory.CreateScope())
        {
            // Học kỳ liền kề 2030.2 không có trong bảng LichHocKy (seed mẫu 2024–2028) → UPM_LICH_HOC_KY_THIEU.
            var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
            await db.DotDATN.Where(x => x.Id == dotId).ExecuteUpdateAsync(s => s.SetProperty(x => x.NamHoc, "2030-2031"), Ct);
        }

        var job = await ChayXetBaoVeJobAsync(dotId);

        var loi = Assert.Single(job.Loi, x => x.SVTrongDotId == hoSo);
        Assert.Equal("UPM_LICH_HOC_KY_THIEU", loi.Code);
        Assert.Contains("2030.2", loi.Message);
        Assert.False(string.IsNullOrWhiteSpace(loi.MaSV));
        var tongKet = job.KetQua!;
        Assert.Equal(tongKet.TongSo, tongKet.KetQua.Count + tongKet.Loi.Count);
        Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task GPA_chinh_thuc_duoc_uu_tien_va_canh_bao_khi_lech_hon_0_01()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true);
        await DatGpaChinhThucAsync(hoSo, 3.00m);

        var kq = await ChayXetBaoVeAsync(dotId);

        var item = Assert.Single(kq.KetQua, x => x.SVTrongDotId == hoSo);
        var snap = await SnapshotBaoVeAsync(hoSo);
        Assert.Equal(3.00m, snap.GpaChinhThuc);
        Assert.Equal(3.00m, snap.GpaTichLuy); // GPA dùng cho K5 = GPA chính thức
        Assert.NotNull(snap.GpaTinhLai);      // vẫn lưu GPA tự tính để đối chiếu
        var lech = Math.Abs(3.00m - snap.GpaTinhLai!.Value) > 0.01m;
        Assert.Equal(lech, snap.CanhBaoGpa is not null);
        Assert.Equal(lech, item.CanhBaoGpa is not null);
    }

    [Fact]
    public async Task Khong_co_GPA_chinh_thuc_thi_dung_GPA_tinh_lai_va_khong_canh_bao()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true);

        await ChayXetBaoVeAsync(dotId);

        var snap = await SnapshotBaoVeAsync(hoSo);
        Assert.Null(snap.GpaChinhThuc);
        Assert.Equal(snap.GpaTinhLai, snap.GpaTichLuy);
        Assert.Null(snap.CanhBaoGpa);
    }

    private async Task DatGpaChinhThucAsync(long hoSoId, decimal gpa)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var svId = await db.SVTrongDot.Where(x => x.Id == hoSoId).Select(x => x.SinhVienId).SingleAsync(Ct);
        var tienDo = await db.ThongTinTienDoSV.SingleAsync(x => x.SinhVienId == svId, Ct);
        tienDo.GpaChinhThuc = gpa;
        await db.SaveChangesAsync(Ct);
    }

    private async Task<XetDieuKien> SnapshotBaoVeAsync(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().XetDieuKien.AsNoTracking()
            .Where(x => x.SVTrongDotId == hoSoId && x.LoaiXet == LoaiXet.BaoVe)
            .OrderByDescending(x => x.Id).FirstAsync(Ct);
    }

    // ================================================================= Chuẩn bị dữ liệu

    /// <summary>
    /// Đưa một SV (mẫu 6551019001 hoặc mẫu khác) tới DA_NOP_QUYEN: đề tài, GVHD/GVĐD, QĐ giao, nộp quyển, GVĐD đồng ý.
    /// gvhdDongY = null → không tạo ý kiến GVHD (kịch bản thiếu K2).
    /// </summary>
    internal async Task<(long DotId, long HoSo)> DuaDenDaNopQuyenAsync(bool? gvhdDongY, bool gpaLaTi = false,
        long? dotIdDaCo = null, string maSVMau = "6551019001")
    {
        var pdt = await Login("pdt");
        var dotId = dotIdDaCo ?? (await TaoDotAsync(pdt, Today(-1))).Id;

        var svId = await SinhVienMau.TaoAsync(factory, maSVMau, Array.Empty<string>(), Ct);
        var maSV = await MaSVAsync(svId);
        var hoSo = (await ThemAsync(pdt, dotId, maSV)).Single();
        var gv = await Login("gv001");
        var tbm = await Login("tbm.cau");
        var de = await Doc<DeTaiItem>(await gv.PostAsJsonAsync("/api/v1/de-tai", new
        {
            dotId, boMonId = await BoMonIdAsync("CAU"), tenDeTai = $"Đề tài BV {Guid.NewGuid():N}"[..24], loaiDeTai = "LyThuyet",
        }, Json, Ct));
        await tbm.PostAsJsonAsync($"/api/v1/de-tai/{de.Id}/duyet", new { dongY = true }, Json, Ct);
        var pc = await tbm.PostAsJsonAsync("/api/v1/de-tai/phan-cong", new
        {
            svTrongDotId = hoSo, gvhdId = await GiangVienIdAsync("GV001"), gvddId = (long?)await GiangVienIdAsync("GV003"),
            dongHDIds = Array.Empty<long>(), deTaiId = de.Id, vuotQuotaXacNhan = false,
        }, Json, Ct);
        Assert.Equal(HttpStatusCode.OK, pc.StatusCode);

        await using (var scope = factory.CreateScope())
        {
            var kq = await scope.ServiceProvider.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotId, null, ct: Ct);
            Assert.DoesNotContain(kq.Loi, x => x.SVTrongDotId == hoSo);
        }
        var qd = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dotId}/quyet-dinh-giao",
            new QuyetDinhGiaoRequest($"QD-BV-{Guid.NewGuid():N}"[..20], Today(0), null, [hoSo], "Hiệu trưởng"), Json, Ct);
        Assert.Equal(HttpStatusCode.OK, qd.StatusCode);
        await using (var scope = factory.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INhacViecService>().ChayAsync(factory.Clock.Today, Ct);
        }

        if (gpaLaTi) await DatDiem4Async(svId, 1.0m);

        var svClient = (await factory.DangNhapAsync(await SinhVienMau.TenDangNhapAsync(factory, svId, Ct), Ct)).Client;
        using (var form = new MultipartFormDataContent())
        {
            form.Add(new ByteArrayContent("%PDF-1.4 quyen bao ve"u8.ToArray()), "File", "quyen.pdf");
            await Doc<PhienBanQuyenItem>(await svClient.PostAsync($"/api/v1/svtrongdot/{hoSo}/quyen", form, Ct));
        }

        var gvNhanXet = await Login("gv001");
        if (gvhdDongY is { } dongY)
        {
            await Doc<YKienGvhdItem>(await gvNhanXet.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/y-kien-gvhd",
                new YKienGvhdRequest(dongY, dongY ? null : "Đề tài chưa đạt yêu cầu.", dongY ? 8m : null, null), Json, Ct));
        }
        // GVHD không đồng ý: T12 do chính ý kiến GVHD (D05) → không còn ở DA_NOP_QUYEN, không đọc duyệt nữa.
        if (gvhdDongY is false) return (dotId, hoSo);

        var gvdd = await Login("gv003");
        await Doc<DocDuyetItem>(await gvdd.PostAsJsonAsync($"/api/v1/svtrongdot/{hoSo}/doc-duyet",
            new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, null, 8m, null), Json, Ct));

        Assert.Equal(TrangThaiSVTrongDot.DA_NOP_QUYEN, await TrangThaiAsync(hoSo));
        return (dotId, hoSo);
    }

    /// <summary>POST đưa job vào hàng đợi (202) → poll tiến độ đến khi xong (tối đa 60 giây). Trả về kết quả của job.</summary>
    private async Task<XetBaoVeJobItem> ChayXetBaoVeJobAsync(long dotId)
    {
        var pdt = await Login("pdt");
        var res = await pdt.PostAsync($"/api/v1/dot-datn/{dotId}/xet-bao-ve", null, Ct);
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var job = (await res.Content.ReadFromJsonAsync<XetBaoVeJobItem>(Json, Ct))!;
        var han = DateTime.UtcNow.AddSeconds(60);
        while (job.TrangThai is not ("Succeeded" or "Failed" or "Deleted"))
        {
            Assert.True(DateTime.UtcNow < han, $"Job xét bảo vệ {job.JobId} chưa xong sau 60 giây (trạng thái {job.TrangThai}).");
            await Task.Delay(200, Ct);
            job = (await pdt.GetFromJsonAsync<XetBaoVeJobItem>($"/api/v1/dot-datn/{dotId}/xet-bao-ve/jobs/{job.JobId}", Json, Ct))!;
        }
        Assert.Equal("Succeeded", job.TrangThai);
        return job;
    }

    internal async Task<XetBaoVeTongKet> ChayXetBaoVeAsync(long dotId) => (await ChayXetBaoVeJobAsync(dotId)).KetQua!;

    [Fact]
    public async Task Job_xet_bao_ve_co_tien_do_gan_nhat_va_chay_lai_khong_chuyen_lai()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true);

        var job = await ChayXetBaoVeJobAsync(dotId);
        Assert.Equal(1, job.TongSo);
        Assert.Equal(1, job.DaXuLy);
        Assert.Equal(TrangThaiSVTrongDot.DUOC_BAO_VE, await TrangThaiAsync(hoSo));

        // Lượt gần nhất của đợt là chính job này.
        var pdt = await Login("pdt");
        var ganNhat = await Doc<XetBaoVeJobItem>(await pdt.GetAsync($"/api/v1/dot-datn/{dotId}/xet-bao-ve/jobs/gan-nhat", Ct));
        Assert.Equal(job.JobId, ganNhat.JobId);

        // Chạy lại: hồ sơ đã DUOC_BAO_VE không còn trong danh sách xét → không chuyển trạng thái lần nữa.
        var chayLai = await ChayXetBaoVeJobAsync(dotId);
        Assert.Equal(0, chayLai.TongSo);
        Assert.Equal(TrangThaiSVTrongDot.DUOC_BAO_VE, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task HOAN_BAO_VE_khi_du_K4_K6_chuyen_T13_DUOC_BAO_VE()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId);
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, await TrangThaiAsync(hoSo));

        // Điểm được cập nhật (GPA chính thức đạt) → xét lại trong job tiếp theo → T13.
        await DatGpaChinhThucAsync(hoSo, 3.00m);
        var kq = await ChayXetBaoVeAsync(dotId);

        Assert.Empty(kq.Loi);
        Assert.Equal("DUOC_BAO_VE", Assert.Single(kq.KetQua, x => x.SVTrongDotId == hoSo).KetLuan);
        Assert.Equal(TrangThaiSVTrongDot.DUOC_BAO_VE, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task Qua_han_hoan_chuyen_T14_PHAI_LAM_LAI_va_thong_bao_SV_va_GVHD()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId);
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, await TrangThaiAsync(hoSo));
        await DatHanHoanAsync(hoSo, Today(-1));

        await using (var scope = factory.CreateScope())
        {
            var dem = await scope.ServiceProvider.GetRequiredService<IXetBaoVeBatchRunner>().ChuyenQuaHanHoanAsync(factory.Clock.Today, Ct);
            Assert.True(dem >= 1);
        }

        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await TrangThaiAsync(hoSo));
        await using var check = factory.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<UpmDbContext>();
        var svId = await db.SVTrongDot.Where(x => x.Id == hoSo).Select(x => x.SinhVienId).SingleAsync(Ct);
        var svTk = await db.TaiKhoan.AsNoTracking().Where(x => x.SinhVienId == svId).Select(x => x.Id).SingleAsync(Ct);
        Assert.True(await db.ThongBao.AnyAsync(x => x.TaiKhoanId == svTk && x.TieuDe.Contains("hoãn"), Ct));
    }

    [Fact]
    public async Task Job_hang_ngay_2_ngay_khong_doi_du_lieu_chi_co_1_snapshot()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId); // Phòng ĐT bấm chạy: luôn ghi snapshot
        Assert.Equal(1, await DemSnapshotBaoVeAsync(hoSo));
        Assert.Equal(64, (await SnapshotBaoVeAsync(hoSo)).InputHash?.Length);

        try
        {
            for (var ngay = 1; ngay <= 2; ngay++)
            {
                factory.Clock.Lech = TimeSpan.FromDays(ngay);
                await ChayJobHangNgayAsync();
            }
        }
        finally
        {
            factory.Clock.Lech = TimeSpan.Zero;
        }

        Assert.Equal(1, await DemSnapshotBaoVeAsync(hoSo));
        Assert.Equal(TrangThaiSVTrongDot.HOAN_BAO_VE, await TrangThaiAsync(hoSo));
    }

    [Fact]
    public async Task Job_hang_ngay_thay_1_diem_tao_snapshot_moi()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId);

        try
        {
            factory.Clock.Lech = TimeSpan.FromDays(1);
            await ChayJobHangNgayAsync();
            Assert.Equal(1, await DemSnapshotBaoVeAsync(hoSo));

            await DoiMotDiemAsync(hoSo);
            await ChayJobHangNgayAsync();
        }
        finally
        {
            factory.Clock.Lech = TimeSpan.Zero;
        }

        Assert.Equal(2, await DemSnapshotBaoVeAsync(hoSo));
    }

    [Fact]
    public async Task Phong_DT_bam_chay_luon_tao_snapshot_ke_ca_khi_du_lieu_khong_doi()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId);
        await ChayXetBaoVeAsync(dotId);

        Assert.Equal(2, await DemSnapshotBaoVeAsync(hoSo));
    }

    [Fact]
    public async Task T13_gui_email_va_thong_bao_mot_lan()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId); // T11 HOAN_BAO_VE
        var truoc = factory.Email.DaGui.Count;

        await DatGpaChinhThucAsync(hoSo, 3.00m);
        await ChayXetBaoVeAsync(dotId); // T13
        Assert.Equal(TrangThaiSVTrongDot.DUOC_BAO_VE, await TrangThaiAsync(hoSo));
        var thuT13 = factory.Email.DaGui.Skip(truoc).ToArray();
        Assert.Contains(thuT13, x => x.Subject.Contains("Đủ điều kiện bảo vệ"));
        Assert.All(thuT13, x => Assert.False(string.IsNullOrWhiteSpace(x.To)));

        // Đã ở DUOC_BAO_VE: job hằng ngày không xử lý lại → không gửi thêm.
        factory.Clock.Lech = TimeSpan.FromDays(1);
        try
        {
            await ChayJobHangNgayAsync();
        }
        finally
        {
            factory.Clock.Lech = TimeSpan.Zero;
        }
        // Đếm bản nhắc của ĐÚNG hồ sơ này (đợt dùng chung với test khác nên không đếm thư toàn cục).
        await using (var chk = factory.CreateScope())
            Assert.Equal(1, await chk.ServiceProvider.GetRequiredService<UpmDbContext>().LichNhacViec.CountAsync(x => x.SVTrongDotId == hoSo && x.LoaiNhac == LoaiNhac.DuDieuKienBaoVe, Ct));
    }

    [Fact]
    public async Task T14_gui_email_va_ghi_lich_nhac_mot_lan()
    {
        var (dotId, hoSo) = await DuaDenDaNopQuyenAsync(gvhdDongY: true, gpaLaTi: true);
        await ChayXetBaoVeAsync(dotId);
        await DatHanHoanAsync(hoSo, Today(-1));
        var truoc = factory.Email.DaGui.Count;

        await using (var scope = factory.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IXetBaoVeBatchRunner>().ChuyenQuaHanHoanAsync(factory.Clock.Today, Ct);
        }

        Assert.Equal(TrangThaiSVTrongDot.PHAI_LAM_LAI, await TrangThaiAsync(hoSo));
        var thuT14 = factory.Email.DaGui.Skip(truoc).ToArray();
        Assert.Contains(thuT14, x => x.Subject.Contains("Quá hạn hoãn"));

        await using var check = factory.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<UpmDbContext>();
        Assert.Equal(1, await db.LichNhacViec.CountAsync(x => x.SVTrongDotId == hoSo && x.LoaiNhac == LoaiNhac.QuaHanHoanBaoVe, Ct));
    }

    private async Task ChayJobHangNgayAsync()
    {
        await using var scope = factory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<XetBaoVeHangNgayHangfireJob>().ChayAsync(Ct);
    }

    private async Task<int> DemSnapshotBaoVeAsync(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().XetDieuKien
            .CountAsync(x => x.SVTrongDotId == hoSoId && x.LoaiXet == LoaiXet.BaoVe, Ct);
    }

    /// <summary>Đổi điểm hệ 4 của đúng MỘT lần học (lần học đầu tiên) – dữ liệu đầu vào thay đổi → hash khác.</summary>
    private async Task DoiMotDiemAsync(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var svId = await db.SVTrongDot.Where(x => x.Id == hoSoId).Select(x => x.SinhVienId).SingleAsync(Ct);
        var diem = await db.BangDiem.Where(x => x.SinhVienId == svId).OrderBy(x => x.Id).FirstAsync(Ct);
        diem.Diem4 = (diem.Diem4 ?? 0m) == 4.0m ? 3.0m : 4.0m;
        await db.SaveChangesAsync(Ct);
    }

    private async Task DatHanHoanAsync(long hoSoId, DateOnly han)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var hoSo = await db.SVTrongDot.SingleAsync(x => x.Id == hoSoId, Ct);
        hoSo.NgayHanHoanBaoVe = han;
        await db.SaveChangesAsync(Ct);
    }

    private async Task DatDiem4Async(long svId, decimal diem4)
    {
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        foreach (var d in await db.BangDiem.Where(x => x.SinhVienId == svId).ToListAsync(Ct)) d.Diem4 = diem4;
        await db.SaveChangesAsync(Ct);
    }

    internal async Task<HttpClient> Login(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        return client;
    }

    private static async Task<DotDATNItem> TaoDotAsync(HttpClient client, DateOnly batDau)
    {
        var req = new DotDATNRequest(CS, $"BV{Guid.NewGuid():N}"[..14], "Đợt bảo vệ", "2026-2027", 1, batDau, 12, batDau.AddDays(84));
        var res = await client.PostAsJsonAsync("/api/v1/dot-datn", req, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }

    private async Task<List<long>> ThemAsync(HttpClient pdt, long dotId, string maSV)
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
            .Where(x => x.DotId == dotId && x.SinhVienId == svId).Select(x => x.Id).ToListAsync(Ct);
    }

    private async Task<string> MaSVAsync(long svId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SinhVien
            .Where(x => x.Id == svId).Select(x => x.MaSV).SingleAsync(Ct);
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

    private async Task<TrangThaiSVTrongDot> TrangThaiAsync(long hoSoId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().SVTrongDot
            .Where(x => x.Id == hoSoId).Select(x => x.TrangThai).SingleAsync(Ct);
    }

    private static DateOnly Today(int offset) => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(offset);

    private static async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }
}
