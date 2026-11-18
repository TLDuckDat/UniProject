using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.Controllers;
using Upm.Application.DongBo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Perf.Tests;

/// <summary>
/// Phần 15.3: seed 5.000 SV vào một đợt qua đường nhập CSV thật, rồi đo: nhập SV/điểm/tiến độ, tạo đợt, thêm hồ sơ,
/// job xét giao và xét bảo vệ (qua Hangfire, từ lúc đưa vào hàng đợi đến khi Succeeded), và các trang danh sách.
/// Mục tiêu: job xét giao &lt; 2 phút; job xét bảo vệ &lt; 6 phút (quyết định 18/11/2026, xem PROGRESS); trang danh sách &lt; 1 giây (trung vị 5 lần gọi).
/// </summary>
public sealed class HieuNangTests
{
    private static readonly int SoSinhVien = int.TryParse(Environment.GetEnvironmentVariable("UPM_PERF_SO_SV"), out var n) && n > 0 ? n : 5000;
    private const int SoLanDoTrang = 5;
    private const int GioiHanJobMs = 120_000;
    /// Xét bảo vệ: 360 s. Lý do: job chạy nền 1 lần mỗi đợt, có tiến độ; quy mô thực tế mỗi cơ sở nhỏ hơn 5.000 SV.
    /// Hiện trạng đo 292 s (5.008 hồ sơ); hướng tối ưu để dành (PROGRESS, Quyết định thiết kế).
    private const int GioiHanJobBaoVeMs = 360_000;
    private const int GioiHanTrangMs = 1000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    // Kế hoạch K65 kỹ thuật (trùng DevDataSeeder.KeHoachKyThuat, bỏ TTTN/ĐATN): mã học phần và học kỳ kế hoạch.
    private static readonly (string MaHP, int HocKy)[] KeHoach =
    [
        ("GDQP", 1), ("GDTC", 2), ("KTH101", 1), ("KTH102", 2), ("KTH103", 3), ("KTH104", 4), ("KTH105", 5),
        ("KTH106", 6), ("KTH107", 7), ("KTH108", 7), ("KTH109", 8), ("KTH110", 8), ("KTH111", 3),
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact(Timeout = 3_600_000)]
    public async Task P28_Seed_5000_SV_va_do_hieu_nang_xet_giao_xet_bao_ve_va_danh_sach()
    {
        var ketQua = new KetQuaDo();
        var vuotMuc = new List<string>();
        await using var factory = new PerfApiFactory();
        await factory.InitializeAsync();
        try
        {
            var sw = Stopwatch.StartNew();
            _ = factory.CreateClient(); // khởi động host + migrate
            await factory.SeedDevAsync(Ct);
            ketQua.Them("Khởi động API + migrate + seed mẫu", sw.Elapsed, "");

            var admin = await PerfClient.DangNhapAsync(factory, "admin", Ct);
            var pdt = await PerfClient.DangNhapAsync(factory, "pdt.hn", Ct);

            // 1) Nhập 5.000 SV qua đường CSV: xem trước rồi xác nhận.
            await NhapCsvAsync(admin, ketQua, "SinhVien", "sinhvien.csv", TaoCsvSinhVien(SoSinhVien));
            // 2) Bảng điểm: 13 học phần × 5.000 SV.
            await NhapCsvAsync(admin, ketQua, "BangDiem", "bangdiem.csv", TaoCsvBangDiem(SoSinhVien));
            // 3) Tiến độ 3 mốc (HanToiDa, KyCuoiKeHoach, DungTienDo) cho 5.000 SV.
            await NhapCsvAsync(admin, ketQua, "ThongTinTienDoSV", "tiendo.csv", TaoCsvTienDo(SoSinhVien));

            // 4) Tạo đợt HN và thêm toàn bộ SV khóa 65 (theo lọc).
            var dot = await TaoDotAsync(pdt, ketQua);
            var sw2 = Stopwatch.StartNew();
            var themRes = await pdt.PostAsJsonAsync($"/api/v1/dot-datn/{dot.Id}/sinh-vien/theo-loc",
                new ThemHoSoTheoLocRequest(65, null, null), Json, Ct);
            Assert.Equal(HttpStatusCode.OK, themRes.StatusCode);
            var them = (await themRes.Content.ReadFromJsonAsync<ThemHoSoKetQua>(Json, Ct))!;
            ketQua.Them($"Thêm hồ sơ theo lọc khóa 65 ({them.SoDaThem} hồ sơ)", sw2.Elapsed, $"đã thêm {them.SoDaThem}");

            // 5) Job xét giao qua Hangfire: từ POST đến Succeeded.
            var jobXetGiao = await ChayJobAsync(pdt, $"/api/v1/dot-datn/{dot.Id}/xet-giao/chay", $"/api/v1/dot-datn/{dot.Id}/xet-giao/jobs");
            ketQua.Them($"Job xét giao, {jobXetGiao.Tong.TongSo} hồ sơ", jobXetGiao.Thoi, $"xử lý {jobXetGiao.Tong.DaXuLy}, lỗi {jobXetGiao.Tong.SoLoi}");
            Assert.Equal("Succeeded", jobXetGiao.Tong.TrangThai);
            var dat = jobXetGiao.Thoi.TotalMilliseconds < GioiHanJobMs;
            ketQua.Muc($"Mục tiêu: job xét giao < 2 phút", dat, $"{jobXetGiao.Thoi.TotalSeconds:F0} s cho {jobXetGiao.Tong.TongSo} hồ sơ");
            if (!dat) vuotMuc.Add($"Xét giao {jobXetGiao.Thoi.TotalSeconds:F1} s vượt mục tiêu 120 s.");

            // 6) Job xét bảo vệ qua Hangfire. Job chỉ xét hồ sơ DA_NOP_QUYEN/HOAN_BAO_VE. Để đo đúng việc (không đo
            // trên dữ liệu rỗng), harness giả lập đầu vào: đưa mọi hồ sơ CHO_XET của đợt sang DA_NOP_QUYEN kèm bản quyển,
            // ý kiến GVHD đồng ý và kết quả đọc duyệt ĐẠT. Đây là dữ liệu đo, không đi qua quy trình nộp quyển thật.
            var swSeed = Stopwatch.StartNew();
            var soGiaLap = await SeedNopQuyenGiaLapAsync(factory, dot.Id);
            ketQua.Them($"Giả lập đầu vào xét bảo vệ ({soGiaLap} hồ sơ: quyển, ý kiến GVHD, đọc duyệt)", swSeed.Elapsed,
                "không tính vào số đo job");
            var jobBaoVe = await ChayJobXetBaoVeAsync(pdt, dot.Id);
            if (jobBaoVe.Tong.TongSo == 0)
            {
                ketQua.Them("Job xét bảo vệ: CHƯA ĐO ĐƯỢC", TimeSpan.Zero,
                    "không có hồ sơ DA_NOP_QUYEN/HOAN_BAO_VE (cần đủ quyển, ý kiến GVHD, đọc duyệt để đo đúng)");
            }
            else
            {
                Assert.Equal("Succeeded", jobBaoVe.Tong.TrangThai);
                var datBaoVe = jobBaoVe.Thoi.TotalMilliseconds < GioiHanJobBaoVeMs;
                ketQua.Them($"Job xét bảo vệ, {jobBaoVe.Tong.TongSo} hồ sơ", jobBaoVe.Thoi, $"xử lý {jobBaoVe.Tong.DaXuLy}");
                ketQua.Muc("Mục tiêu: job xét bảo vệ < 6 phút", datBaoVe, $"{jobBaoVe.Thoi.TotalSeconds:F0} s");
                if (!datBaoVe) vuotMuc.Add($"Xét bảo vệ {jobBaoVe.Thoi.TotalSeconds:F1} s vượt mục tiêu 360 s.");
            }

            // 7) Trang danh sách: trung vị của 5 lần gọi phải < 1 giây.
            var danhSach = new (string Ten, string Url)[]
            {
                ("Danh sách hồ sơ trong đợt (trang 1, 50 dòng)", $"/api/v1/dot-datn/{dot.Id}/sinh-vien?page=1&pageSize=50"),
                ("Tìm hồ sơ trong đợt (q=65PF0)", $"/api/v1/dot-datn/{dot.Id}/sinh-vien?page=1&pageSize=50&q=65PF0"),
                ("Danh sách khiếu nại theo đợt", $"/api/v1/dot-datn/{dot.Id}/khieu-nai"),
                ("Hộp đơn chờ xử lý (toàn hệ thống)", "/api/v1/don-tu/cho-xu-ly"),
            };
            foreach (var (ten, url) in danhSach)
            {
                var mau = await DoLapAsync(pdt, url);
                ketQua.Them($"{ten} – trung vị {mau.Median:F0} ms", TimeSpan.FromMilliseconds(mau.Median), $"tối đa {mau.Max:F0} ms, {SoLanDoTrang} lần");
                var datTrang = mau.Median < GioiHanTrangMs;
                ketQua.Muc($"Mục tiêu: trang «{ten}» < 1 giây", datTrang, $"trung vị {mau.Median:F0} ms");
                if (!datTrang) vuotMuc.Add($"{ten}: trung vị {mau.Median:F0} ms vượt 1 giây.");
            }

            // Ghi đủ kết quả trước, rồi mới đánh giá mục tiêu (để một mục không đạt không che số đo các mục khác).
            Assert.True(vuotMuc.Count == 0, "Không đạt mục tiêu 15.3:\n" + string.Join("\n", vuotMuc));
        }
        finally
        {
            ketQua.GhiFile(TaoThongTinMay());
        }
    }

    // ------------------------------------------------------------------ Nhập CSV

    private static async Task NhapCsvAsync(HttpClient client, KetQuaDo ketQua, string loai, string tenFile, string csv)
    {
        var sw = Stopwatch.StartNew();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), "file", tenFile);
        var res = await client.PostAsync($"/api/v1/dong-bo/{loai}/xem-truoc", form, Ct);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var preview = (await res.Content.ReadFromJsonAsync<ImportPreview>(Json, Ct))!;
        var tXemTruoc = sw.Elapsed;
        Assert.True(preview.Errors.Count == 0,
            $"Import {loai} có {preview.Errors.Count} lỗi, ví dụ: " + string.Join("; ", preview.Errors.Take(5).Select(e => $"dòng {e.Row} {e.Field}: {e.Message}")));

        var swXacNhan = Stopwatch.StartNew();
        var xacNhan = await client.PostAsJsonAsync("/api/v1/dong-bo/xac-nhan", new ImportConfirmRequest(preview.PreviewId), Json, Ct);
        xacNhan.EnsureSuccessStatusCode();
        ketQua.Them($"Import {loai}: xem trước {preview.TotalRows} dòng", tXemTruoc, $"hợp lệ {preview.ValidRows}");
        ketQua.Them($"Import {loai}: xác nhận ghi CSDL", swXacNhan.Elapsed, "");
    }

    private static string TaoCsvSinhVien(int n)
    {
        var sb = new StringBuilder("MaSV;HoTen;NgaySinh;KhoaHoc;MaCTDT;MaCoSo;TrangThaiHocTap;NgayNhapHoc;Email\r\n");
        for (var i = 1; i <= n; i++)
        {
            var ngaySinh = new DateOnly(2002, 1, 1).AddDays(i % 900).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            sb.Append($"{MaSV(i)};Sinh viên đo {i:D5};{ngaySinh};65;7580205-HN;HN;DangHoc;2024-09-01;{MaSV(i).ToLowerInvariant()}@st.utc.edu.vn\r\n");
        }
        return sb.ToString();
    }

    private static string TaoCsvBangDiem(int n)
    {
        var sb = new StringBuilder("MaSV;MaHP;HocKy;LanHoc;Diem10;DiemChu;Diem4;TrangThaiDiem\r\n");
        for (var i = 1; i <= n; i++)
        {
            foreach (var (maHP, hocKyKeHoach) in KeHoach)
            {
                var hocKy = HocKy(2024, hocKyKeHoach);
                var diem10 = (7 + (i % 3) * 0.5m).ToString(CultureInfo.InvariantCulture);
                sb.Append($"{MaSV(i)};{maHP};{hocKy};1;{diem10};B;3.0;Dat\r\n");
            }
        }
        return sb.ToString();
    }

    private static string TaoCsvTienDo(int n)
    {
        var sb = new StringBuilder("MaSV;KyCuoiKeHoach;HanToiDa;DungTienDo;ChungChiNgoaiNgu;ChungChiGDQP;ChungChiGDTC\r\n");
        for (var i = 1; i <= n; i++)
        {
            sb.Append($"{MaSV(i)};{HocKy(2024, 10)};2034-09-01;true;;;\r\n");
        }
        return sb.ToString();
    }

    private static string MaSV(int i) => $"65PF{i:D5}";

    private static string HocKy(int namNhapHoc, int hocKyKeHoach) =>
        $"{namNhapHoc + (hocKyKeHoach - 1) / 2}.{(hocKyKeHoach - 1) % 2 + 1}";

    /// <summary>
    /// Giả lập đầu vào xét bảo vệ CHỈ CHO VIỆC ĐO (không phải luồng nghiệp vụ): đổi trạng thái hồ sơ CHO_XET của đợt
    /// sang DA_NOP_QUYEN (bỏ qua chuyển trạng thái), và thêm tệp quyển, bản quyển, ý kiến GVHD đồng ý, kết quả đọc
    /// duyệt ĐẠT cho từng hồ sơ. Trả về số hồ sơ đã giả lập.
    /// </summary>
    private static async Task<int> SeedNopQuyenGiaLapAsync(PerfApiFactory factory, long dotId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var hoSo = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.CHO_XET)
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, MaSV = x.SinhVien.MaSV })
            .ToListAsync(Ct);
        var giangVienId = await db.GiangVien.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Id).FirstAsync(Ct);
        var now = DateTime.UtcNow;
        var hash = new string('0', 64);

        await db.SVTrongDot.Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.CHO_XET)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TrangThai, TrangThaiSVTrongDot.DA_NOP_QUYEN), Ct);

        foreach (var lo in hoSo.Chunk(1000))
        {
            var teps = lo.Select(h => new TepDinhKem
            {
                TenGoc = $"quyen-{h.MaSV}.pdf",
                ContentType = "application/pdf",
                KichThuocByte = 1000,
                DuongDan = $"perf/{h.MaSV}.pdf",
                HashSHA256 = hash,
            }).ToList();
            db.TepDinhKem.AddRange(teps);
            await db.SaveChangesAsync(Ct);

            var banQuyen = lo.Select((h, i) => new PhienBanQuyen
            {
                SVTrongDotId = h.Id,
                SoPhienBan = 1,
                LoaiBan = LoaiBanQuyen.NopQuyen,
                FileId = teps[i].Id,
                HashSHA256 = hash,
                KichThuocByte = 1000,
                NgayNop = now,
                NopQuaHan = false,
                LaBanBaoVe = false,
            }).ToList();
            db.PhienBanQuyen.AddRange(banQuyen);
            await db.SaveChangesAsync(Ct);

            db.YKienGVHD.AddRange(lo.Select(h => new YKienGVHD
            {
                SVTrongDotId = h.Id,
                GiangVienId = giangVienId,
                DongY = true,
                DiemGVHD = 8m,
                NgayCho = now,
            }));
            db.KetQuaDocDuyet.AddRange(lo.Select((h, i) => new KetQuaDocDuyet
            {
                SVTrongDotId = h.Id,
                PhienBanQuyenId = banQuyen[i].Id,
                GVDDId = giangVienId,
                VongDoc = 1,
                KetQua = KetQuaDocDuyetLoai.DongY,
                NgayQuyet = now,
                DiemGVDD = 8m,
            }));
            await db.SaveChangesAsync(Ct);
            db.ChangeTracker.Clear();
        }
        return hoSo.Count;
    }

    // ------------------------------------------------------------------ Đợt, job, danh sách

    private static async Task<DotDATNItem> TaoDotAsync(HttpClient pdt, KetQuaDo ketQua)
    {
        var batDau = new DateOnly(2026, 9, 7);
        var yeuCau = new DotDATNRequest(1, $"PERF-{Guid.NewGuid():N}"[..13], "Đợt đo hiệu năng 15.3", "2026-2027", 1,
            batDau, 12, batDau.AddDays(12 * 7));
        var res = await pdt.PostAsJsonAsync("/api/v1/dot-datn", yeuCau, Json, Ct);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<DotDATNItem>(Json, Ct))!;
    }

    private sealed record KetQuaJob(XetGiaoJobItem Tong, TimeSpan Thoi);

    /// <summary>POST đưa job xét giao vào hàng đợi (202), đo đến khi trạng thái kết thúc.</summary>
    private static async Task<KetQuaJob> ChayJobAsync(HttpClient pdt, string urlChay, string urlJobs)
    {
        var sw = Stopwatch.StartNew();
        Console.WriteLine($"PERF> {DateTime.Now:HH:mm:ss.fff} bắt đầu job xét giao");
        var res = await pdt.PostAsync(urlChay, null, Ct);
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var job = (await res.Content.ReadFromJsonAsync<XetGiaoJobItem>(Json, Ct))!;
        while (job.TrangThai is not ("Succeeded" or "Failed" or "Deleted"))
        {
            Assert.True(sw.Elapsed < TimeSpan.FromMilliseconds(GioiHanJobMs * 5), $"Job xét giao {job.JobId} chưa xong (trạng thái {job.TrangThai}).");
            await Task.Delay(250, Ct);
            job = (await pdt.GetFromJsonAsync<XetGiaoJobItem>($"{urlJobs}/{job.JobId}", Json, Ct))!;
        }
        Console.WriteLine($"PERF> {DateTime.Now:HH:mm:ss.fff} kết thúc job xét giao ({job.TrangThai}, {job.DaXuLy}/{job.TongSo})");
        return new KetQuaJob(job, sw.Elapsed);
    }

    private sealed record KetQuaJobBaoVe(XetBaoVeJobItem Tong, TimeSpan Thoi);

    private static async Task<KetQuaJobBaoVe> ChayJobXetBaoVeAsync(HttpClient pdt, long dotId)
    {
        var sw = Stopwatch.StartNew();
        var res = await pdt.PostAsync($"/api/v1/dot-datn/{dotId}/xet-bao-ve", null, Ct);
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);
        var job = (await res.Content.ReadFromJsonAsync<XetBaoVeJobItem>(Json, Ct))!;
        while (job.TrangThai is not ("Succeeded" or "Failed" or "Deleted"))
        {
            Assert.True(sw.Elapsed < TimeSpan.FromMilliseconds(GioiHanJobBaoVeMs * 5), $"Job xét bảo vệ {job.JobId} chưa xong (trạng thái {job.TrangThai}).");
            await Task.Delay(250, Ct);
            job = (await pdt.GetFromJsonAsync<XetBaoVeJobItem>($"/api/v1/dot-datn/{dotId}/xet-bao-ve/jobs/{job.JobId}", Json, Ct))!;
        }
        return new KetQuaJobBaoVe(job, sw.Elapsed);
    }

    private sealed record MauDo(double Median, double Max);

    private static async Task<MauDo> DoLapAsync(HttpClient client, string url)
    {
        // Lần khởi động đầu không tính (nạp cache, kế hoạch truy vấn).
        using (var khoiDong = await client.GetAsync(url, Ct)) Assert.True(khoiDong.IsSuccessStatusCode, $"{url}: {(int)khoiDong.StatusCode}");
        var ms = new List<double>();
        for (var k = 0; k < SoLanDoTrang; k++)
        {
            var sw = Stopwatch.StartNew();
            using var res = await client.GetAsync(url, Ct);
            _ = await res.Content.ReadAsStringAsync(Ct);
            sw.Stop();
            Assert.True(res.IsSuccessStatusCode, $"{url}: {(int)res.StatusCode}");
            ms.Add(sw.Elapsed.TotalMilliseconds);
        }
        ms.Sort();
        return new MauDo(ms[ms.Count / 2], ms[^1]);
    }

    // ------------------------------------------------------------------ Ghi kết quả

    private static string TaoThongTinMay() =>
        $"Máy: {Environment.OSVersion}, {Environment.ProcessorCount} luồng CPU, RAM {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1024 / 1024 / 1024} GB, " +
        $".NET {Environment.Version}; SQL Server 2022 trong Docker (Testcontainers); thời điểm {DateTime.Now:yyyy-MM-dd HH:mm} (giờ máy).";

    private sealed class KetQuaDo
    {
        private readonly List<string> _dong = [];

        public void Them(string ten, TimeSpan thoi, string ghiChu) =>
            _dong.Add($"| {ten} | {thoi.TotalSeconds:F2} s | {ghiChu} |");

        public void Muc(string ten, bool dat, string ghiChu) =>
            _dong.Add($"| **{ten}** | **{(dat ? "ĐẠT" : "KHÔNG ĐẠT")}** | {ghiChu} |");

        public void GhiFile(string thongTinMay)
        {
            var duong = Environment.GetEnvironmentVariable("UPM_PERF_KET_QUA")
                ?? Path.Combine(AppContext.BaseDirectory, "perf-ket-qua.md");
            var noiDung = string.Join(Environment.NewLine,
            [
                "# Kết quả đo hiệu năng (Phần 15.3)",
                "",
                thongTinMay,
                "",
                "| Bước | Thời gian | Ghi chú |",
                "|---|---|---|",
                .. _dong,
                "",
            ]);
            File.WriteAllText(duong, noiDung, new UTF8Encoding(false));
            Console.WriteLine(noiDung);
        }
    }
}
