using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Upm.Application.Abstractions;
using Upm.Application.DanhMucPhong;
using Upm.Application.DeTaiPhanCong;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.LiemChinh;
using Upm.Application.QuyenDocDuyet;
using Upm.Application.QuyetDinhQuanLy;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Infrastructure.Persistence.Seed.Demo;

/// <summary>
/// Bộ dữ liệu demo cho dữ liệu THẬT của Bộ môn CNTT – UTC2 (<c>Database:SeedUtc2CnttData</c>), bật bằng <c>Seed:DemoCntt = true</c>
/// (chỉ Development). Dữ liệu đầu vào: trang bìa + trang phụ bìa của 55 báo cáo ĐATN (họ tên, MSSV, đề tài, GVHD)
/// trong <c>Assets/Data/utc2-datn-demo.json</c>; sinh viên K63 lấy từ bảng điểm thật, nên kết quả xét giao tự nhiên
/// (nợ TC, chưa TTTN…) do rule engine quyết định, không gán tay.
/// <para>
/// Mọi thay đổi trạng thái hồ sơ đi qua service/workflow bằng tài khoản thật (<see cref="SeedActor"/>). Idempotent:
/// đã có đợt <see cref="MaDot"/> thì bỏ qua. Mô tả kịch bản: docs/DEMO-CNTT.md.
/// </para>
/// </summary>
public sealed class DemoCnttSeeder(
    UpmDbContext db,
    IServiceScopeFactory scopes,
    IHttpContextAccessor accessor,
    IClock clock,
    IPasswordHasher<TaiKhoan> hasher,
    ILogger<DemoCnttSeeder> logger)
{
    public const string MaDot = "DATN-T10-2026";
    public const string TenDot = "Đợt ĐATN tháng 10/2026 (HK1 2026–2027)";
    public const string MaDotLamLai = "DATN-T03-2027";
    public const string TenDotLamLai = "Đợt ĐATN tháng 03/2027 (làm lại)";

    private const string ResourceName = "Upm.Data.utc2-datn-demo.json";

    // Kế hoạch đợt giao tháng 10/2026 (thông báo của Bộ môn): làm đồ án 12/10/2026 – 09/01/2027; nộp báo cáo 11–13/01/2027.
    internal static readonly DateOnly NgayBatDau = new(2026, 10, 12);
    internal static readonly DateOnly HanNopQuyen = new(2027, 1, 13);

    private static readonly string[] GvdDong =
        ["GV004", "GV005", "GV006", "GV007", "GV008", "GV009", "GV010", "GV011", "GV012", "GV013", "GV014", "GV001", "GV002", "GV003"];

    private readonly SeedActor _dong = new(accessor, scopes);

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.SinhVien.AnyAsync(s => s.MaSV == "6351071001", ct))
        {
            throw new InvalidOperationException("Bộ demo CNTT cần dữ liệu UTC2: bật Database:SeedUtc2CnttData trước.");
        }

        if (await db.DotDATN.AnyAsync(x => x.MaDot == MaDot, ct))
        {
            if (await db.QuyetDinh.AnyAsync(x => x.SoQuyetDinh == DauHoanTat, ct))
            {
                logger.LogInformation("Đã có bộ dữ liệu demo CNTT – bỏ qua.");
                return;
            }

            throw new InvalidOperationException("Bộ demo CNTT đang dở dang (lần chạy trước lỗi giữa chừng). Xóa đợt " + MaDot + " hoặc tạo lại CSDL dev rồi chạy lại.");
        }

        var duAn = DocDuAn();
        var coSoId = ReferenceData.CoSoHcmId;
        var khoa = await db.Khoa.SingleAsync(k => k.CoSoId == coSoId && k.MaKhoa == "CNTT", ct);
        var boMon = await db.BoMon.SingleAsync(b => b.KhoaId == khoa.Id && b.MaBM == "CNTT", ct);
        var ctdtId = await db.ChuongTrinhDaoTao.Where(c => c.KhoaId == khoa.Id && c.MaCTDT == "7480201").Select(c => c.Id).SingleAsync(ct);
        var pdt = await TaiKhoanAsync("pdt", ct);
        var tbm = await TaiKhoanAsync("ttdung", ct);

        var kichBan = LapKichBan(duAn);
        await TaoSinhVienThieuAsync(duAn, kichBan, coSoId, ctdtId, ct);

        var dotId = (await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoDotAsync(
            new DotDATNRequest(coSoId, MaDot, TenDot, "2026-2027", 1, NgayBatDau, 13, HanNopQuyen), ct))).Id;

        // Đầu đợt: mọi SV trừ SV thêm sau khi đã xét giao.
        var dauDot = kichBan.Where(k => k.Value != KB.ChoXetSau).Select(k => k.Key).ToList();
        await ThemHoSoAsync(dotId, coSoId, pdt, ctdtId, dauDot, ct);
        await XetGiaoAsync(dotId, coSoId, pdt, kichBan, ct);

        var hoSo = await HoSoTheoMaSVAsync(dotId, ct);
        var dangLam = kichBan.Where(k => k.Value.CoDeTai()).Select(k => k.Key).ToList();
        await DeTaiVaPhanCongAsync(dotId, coSoId, boMon.Id, tbm, duAn, dangLam, hoSo, kichBan, ct);
        await GhiQuyetDinhGiaoAsync(dotId, coSoId, pdt, hoSo, dangLam, ct);
        await BatDauDotAsync(coSoId, pdt, hoSo, kichBan, ct);
        await BaoCaoQuyenVaDocDuyetAsync(dotId, coSoId, pdt, duAn, hoSo, kichBan, ct);
        await XetBaoVeAsync(dotId, coSoId, pdt, ct);
        await BaoVeAsync(dotId, coSoId, khoa.Id, pdt, hoSo, kichBan, ct);
        await BanCuoiAsync(coSoId, duAn, hoSo, kichBan, ct);
        await HoSoPhuAsync(coSoId, pdt, hoSo, kichBan, ct);

        // SV thêm sau khi đã xét giao: còn CHO_XET, chưa có kết quả xét.
        await ThemHoSoAsync(dotId, coSoId, pdt, ctdtId, kichBan.Where(k => k.Value == KB.ChoXetSau).Select(k => k.Key).ToList(), ct);

        // Đợt mở cho SV làm lại / hoãn bảo vệ đăng ký vào (kèm nhóm SV thực tế chia từ đợt chính).
        var dotKe = await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoDotAsync(
            new DotDATNRequest(coSoId, MaDotLamLai, TenDotLamLai, "2026-2027", 2, new DateOnly(2027, 3, 1), 13, new DateOnly(2027, 6, 30)), ct));
        var svDotKe = PoolChoDotKe(duAn).Select(x => x.MaSV).ToList();
        await ThemHoSoAsync(dotKe.Id, coSoId, pdt, ctdtId, svDotKe, ct);
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotKe.Id, pdt.TaiKhoanId, null, ct));

        // Bước cuối: quyết định nháp – đánh dấu bộ đã hoàn tất.
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().TaoAsync(new QuyetDinhTaoRequest(
            coSoId, DauHoanTat, new DateOnly(2026, 11, 25), LoaiQuyetDinh.Khac, "Trưởng phòng Đào tạo", null,
            "Quyết định nháp tổng hợp danh sách dự kiến đợt 10/2026, chưa ban hành."), ct));

        logger.LogInformation("Đã seed bộ dữ liệu CNTT: đợt {Dot}, {SoSV} hồ sơ.", MaDot, kichBan.Count);
    }

    internal const string DauHoanTat = "QD004";

    // ------------------------------------------------------------------ Kịch bản

    /// <summary>
    /// Kịch bản từng SV. 50 SV «sạch» (bảng điểm đủ, không nợ) chạy hết vòng đời để thể hiện từng trạng thái; SV có vấn đề
    /// thật về bảng điểm giữ nguyên kết quả của rule engine; SV K60/K62 chưa có trong dữ liệu UTC2 được thêm kèm bảng điểm dựng sẵn.
    /// </summary>
    private static Dictionary<string, KB> LapKichBan(IReadOnlyList<DuAnDemo> duAn)
    {
        var dacBiet = DacBietMaSV();
        var kb = new Dictionary<string, KB>(dacBiet);
        var pool = PoolSapXep(duAn);
        for (var i = 0; i < Math.Min(18, pool.Count); i++)
        {
            kb[pool[i].MaSV] = i switch
            {
                < 2 => KB.Tien1,
                2 => KB.Tien3,
                3 => KB.DaGiao,
                4 => KB.ChoGvdd,
                5 => KB.DaoVan,
                6 => KB.SuaGap,
                7 => KB.KhongDongY,
                8 => KB.DuocBaoVe,
                9 => KB.HdB3Phieu,
                10 => KB.HdB2Phieu,
                11 => KB.HdB1Phieu,
                12 => KB.HdB0Phieu,
                13 => KB.HoanTat,
                14 => KB.ChoBanCuoi,
                15 => KB.Dat,
                16 => KB.KhongDat,
                _ => KB.Tien2,
            };
        }

        // SV K63 thật không có đề tài trong 55 báo cáo: kết quả xét giao do bảng điểm quyết định.
        foreach (var m in new[] { "6351071013", "6351071015", "6351071033", "6351071060", "6351071009", "6351071029", "6351071072" })
        {
            kb[m] = KB.KhongDuDk;
        }

        foreach (var m in new[] { "6351071014", "6351071026" })
        {
            kb[m] = KB.ChoXetDuDk;
        }

        kb["6351071018"] = KB.ChoXetSau;
        return kb;
    }

    // ------------------------------------------------------------------ SV K60/K62 chưa có trong dữ liệu UTC2

    private async Task TaoSinhVienThieuAsync(IReadOnlyList<DuAnDemo> duAn, Dictionary<string, KB> kichBan, long coSoId, long ctdtId, CancellationToken ct)
    {
        var thieu = duAn.Where(d => kichBan.ContainsKey(d.MaSV)).ToList();
        var mau = await db.BangDiem.Include(b => b.HocPhan).Where(b => b.SinhVien.MaSV == "6351071001").ToListAsync(ct);
        if (mau.Count == 0)
        {
            throw new InvalidOperationException("Thiếu bảng điểm mẫu của 6351071001.");
        }

        var vaiTroSv = await db.VaiTro.Where(v => v.MaVaiTro == "SinhVien").Select(v => v.Id).SingleAsync(ct);
        var hash = hasher.HashPassword(new TaiKhoan { TenDangNhap = "seed" }, Utc2CnttDataSeeder.MatKhauMacDinh);
        var now = clock.Now.UtcDateTime;
        foreach (var d in thieu)
        {
            if (await db.SinhVien.AnyAsync(s => s.MaSV == d.MaSV, ct))
            {
                continue;
            }

            var namNhapHoc = 1959 + d.KhoaHoc;
            var sv = new SinhVien
            {
                MaSV = d.MaSV, HoTen = d.HoTen, NgaySinh = new DateOnly(1941 + d.KhoaHoc, 3, 15), KhoaHoc = d.KhoaHoc,
                CTDTId = ctdtId, CoSoId = coSoId, TrangThaiHocTap = TrangThaiHocTap.DangHoc,
                NgayNhapHoc = new DateOnly(namNhapHoc, 9, 1), Email = $"{d.MaSV}@sv.utc2.edu.vn",
                NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
            };
            db.SinhVien.Add(sv);
            await db.SaveChangesAsync(ct);

            db.ThongTinTienDoSV.Add(new ThongTinTienDoSV
            {
                SinhVienId = sv.Id,
                KyCuoiKeHoach = $"{namNhapHoc + 3}.2",
                // K60: Bộ môn ghi nhận hạn học tập cuối 31/10/2026 → A12 khi xét giao. K62/K63 còn hạn.
                HanToiDa = d.KhoaHoc <= 60 ? new DateOnly(2026, 10, 31) : new DateOnly(namNhapHoc + 8, 8, 31),
                DungTienDo = false, ChungChiGDQP = true, ChungChiGDTC = true, ChungChiNgoaiNgu = true,
                NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
            });

            var kb = kichBan[d.MaSV];
            var dich = d.KhoaHoc;
            foreach (var m in mau.Where(x => x.HocPhan.LoaiHP != LoaiHocPhan.DATN))
            {
                var ma = m.HocPhan.MaHP;
                if (kb == KB.HoanChuaTTTN && m.HocPhan.LoaiHP == LoaiHocPhan.TTTN)
                {
                    continue;
                }

                if (kb == KB.HoanNoTinChi && ma is "U2-TTNT" or "U2-ATVBMTT")
                {
                    continue; // 3 + 3 = 6 TC chưa tích lũy (A03: ≤ 10 TC vẫn được giao).
                }

                var diem10 = kb == KB.HoanGpaThap ? 4.5m : m.Diem10 ?? 7.0m;
                var (chu, he4) = ThangDiem.Quy(diem10);
                db.BangDiem.Add(new BangDiem
                {
                    SinhVienId = sv.Id, HocPhanId = m.HocPhanId, HocKy = DichHocKy(m.HocKy, 63 - dich), LanHoc = 1,
                    Diem10 = diem10, DiemChu = chu, Diem4 = kb == KB.HoanGpaThap ? he4 : m.Diem4,
                    TrangThaiDiem = diem10 >= 4.0m ? TrangThaiDiem.Dat : TrangThaiDiem.Rot,
                    NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
                });
            }

            var tk = new TaiKhoan
            {
                TenDangNhap = d.MaSV, Email = sv.Email, SinhVienId = sv.Id, LoaiTK = LoaiTaiKhoan.SV, ConHoatDong = true, MatKhauHash = hash,
            };
            db.TaiKhoan.Add(tk);
            await db.SaveChangesAsync(ct);
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroSv, CoSoId = coSoId });
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>«2025.2» lùi <paramref name="lui"/> năm → «2023.2».</summary>
    private static string DichHocKy(string hocKy, int lui)
    {
        var p = hocKy.Split('.');
        return $"{int.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture) - lui}.{p[1]}";
    }

    // ------------------------------------------------------------------ Đợt, hồ sơ, xét giao

    private async Task ThemHoSoAsync(long dotId, long coSoId, NguoiThucHien pdt, long ctdtId, IReadOnlyList<string> maSVs, CancellationToken ct)
    {
        if (maSVs.Count == 0)
        {
            return;
        }

        var ids = await db.SinhVien.Where(s => maSVs.Contains(s.MaSV)).Select(s => new { s.MaSV, s.Id }).ToListAsync(ct);
        var ketQua = await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(
            dotId, ids.Select(s => new HoSoTrongDotRequest(s.Id, ctdtId)).ToList(), ct));
        if (ketQua.SoDaThem != maSVs.Count)
        {
            throw new InvalidOperationException($"Demo CNTT: chỉ thêm {ketQua.SoDaThem}/{maSVs.Count} hồ sơ. "
                + string.Join("; ", ketQua.BoQua.Select(b => $"{b.MaSV}: {b.LyDo}")));
        }
    }

    private async Task XetGiaoAsync(long dotId, long coSoId, NguoiThucHien pdt, Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        var ketQua = await _dong.ChayAsync(pdt, coSoId,
            sp => sp.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotId, pdt.TaiKhoanId, null, ct));
        if (ketQua.Loi.Count > 0)
        {
            throw new InvalidOperationException("Demo CNTT: xét giao có hồ sơ không được xét: "
                + string.Join("; ", ketQua.Loi.Select(l => $"{l.MaSV} {l.Code}: {l.Message}")));
        }

        // Kiểm tra kịch bản: SV «có đề tài» phải được giao (không bị rule engine loại).
        var truot = await db.SVTrongDot.Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.KHONG_DU_DK)
            .Select(x => x.SinhVien.MaSV).ToListAsync(ct);
        var sai = truot.Where(m => kichBan.TryGetValue(m, out var k) && k.CoDeTai()).ToList();
        if (sai.Count > 0)
        {
            throw new InvalidOperationException("Demo CNTT: SV dự kiến được giao nhưng bị xét KHONG_DU_DK: " + string.Join(", ", sai));
        }
    }

    private async Task<IReadOnlyDictionary<string, long>> HoSoTheoMaSVAsync(long dotId, CancellationToken ct) =>
        await db.SVTrongDot.Where(x => x.DotId == dotId)
            .Select(x => new { x.Id, x.SinhVien.MaSV })
            .ToDictionaryAsync(x => x.MaSV, x => x.Id, ct);

    // ------------------------------------------------------------------ Đề tài, phân công, quyết định giao

    private async Task DeTaiVaPhanCongAsync(long dotId, long coSoId, long boMonId, NguoiThucHien tbm, IReadOnlyList<DuAnDemo> duAn,
        IReadOnlyList<string> dangLam, IReadOnlyDictionary<string, long> hoSo, Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        var tai = new Dictionary<string, int>();
        var quotas = new Dictionary<string, int>();
        foreach (var g in GvdDong.Concat(duAn.Select(x => x.MaGVHD)).Distinct())
        {
            quotas[g] = await QuotaAsync(g, ct);
        }

        foreach (var maSV in dangLam.OrderBy(x => x, StringComparer.Ordinal))
        {
            var d = duAn.Single(x => x.MaSV == maSV);
            var gvhd = await NguoiGvAsync(d.MaGVHD, ct);
            var gvhdId = gvhd.GiangVienId!.Value;

            // GVĐD: GV còn nhiều chỉ tiêu nhất, khác GVHD (B06). Quota đếm cả GVHD lẫn GVĐD.
            tai[d.MaGVHD] = tai.GetValueOrDefault(d.MaGVHD) + 1;
            // Thành viên Hội đồng của chính SV đó không làm GVĐD của SV (tránh xung đột vai trò).
            var khongChon = kichBan[maSV].TrongHdA() ? HdA : kichBan[maSV].TrongHdB() ? HdB : [];
            var maGvdd = GvdDong.Where(g => g != d.MaGVHD && !khongChon.Contains(g))
                .MaxBy(g => quotas[g] - tai.GetValueOrDefault(g))!;
            tai[maGvdd] = tai.GetValueOrDefault(maGvdd) + 1;
            var gvdd = await NguoiGvAsync(maGvdd, ct);
            var vuotQuota = tai[d.MaGVHD] > quotas[d.MaGVHD] || tai[maGvdd] > quotas[maGvdd];
            GvddCuaSV[maSV] = maGvdd;

            var deTai = await _dong.ChayAsync(gvhd, coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
                new DeTaiTaoRequest(dotId, boMonId, d.TenDeTai, $"Đề tài ĐATN của sinh viên {d.HoTen} ({d.MaSV}), lớp {d.Lop}.", LoaiDeTai.CheTao), ct));
            await _dong.ChayAsync(tbm, coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(deTai.Id, true, ct));
            await _dong.ChayAsync(tbm, coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
                new PhanCongRequest(hoSo[maSV], gvhdId, gvdd.GiangVienId, [], deTai.Id, vuotQuota), ct));
        }
    }

    /// <summary>MSSV → mã GVĐD (dùng lại ở bước đọc duyệt).</summary>
    private readonly Dictionary<string, string> GvddCuaSV = [];

    private async Task GhiQuyetDinhGiaoAsync(long dotId, long coSoId, NguoiThucHien pdt, IReadOnlyDictionary<string, long> hoSo,
        IReadOnlyList<string> dangLam, CancellationToken ct) =>
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotId, new QuyetDinhGiaoRequest("QD001", new DateOnly(2026, 10, 8), null,
                dangLam.Select(m => hoSo[m]).ToList(), "Trưởng phòng Đào tạo"), ct));

    /// <summary>T04 (DA_GIAO → DANG_THUC_HIEN) như job hằng ngày; SV «DaGiao» giữ nguyên (job chưa chạy).</summary>
    private async Task BatDauDotAsync(long coSoId, NguoiThucHien pdt, IReadOnlyDictionary<string, long> hoSo, Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        foreach (var (maSV, kb) in kichBan.Where(k => k.Value.CoDeTai() && k.Value != KB.DaGiao).OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var id = hoSo[maSV];
            var rv = Convert.ToBase64String(await db.SVTrongDot.Where(x => x.Id == id).Select(x => x.RowVersion).SingleAsync(ct));
            await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IWorkflowService>().TransitionHeThongAsync(
                id, new WorkflowTransitionRequest(rv, MaChuyen: "T04", LyDo: "Đến ngày bắt đầu đợt."), ct));
        }
    }

    // ------------------------------------------------------------------ Báo cáo mốc, quyển, đọc duyệt

    private async Task BaoCaoQuyenVaDocDuyetAsync(long dotId, long coSoId, NguoiThucHien pdt, IReadOnlyList<DuAnDemo> duAn,
        IReadOnlyDictionary<string, long> hoSo, Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        var mocIds = (await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<ITienDoService>().DanhSachMocAsync(dotId, ct)))
            .Select(m => m.Id).ToList();

        foreach (var (maSV, kb) in kichBan.Where(k => k.Value.DaBatDau()).OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var d = duAn.Single(x => x.MaSV == maSV);
            var gvhd = await NguoiGvAsync(d.MaGVHD, ct);
            var sinhVien = await TaiKhoanAsync(maSV, ct);
            var id = hoSo[maSV];

            var soMoc = kb.SoMocDaNop();
            foreach (var mocId in mocIds.Take(soMoc))
            {
                var idx = mocIds.IndexOf(mocId);
                var baoCao = await _dong.ChayAsync(sinhVien, coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
                    id, mocId, new MemoryStream(PdfMau($"Báo cáo tiến độ mốc {idx + 1} - {maSV}")), "bao-cao.pdf", "application/pdf",
                    new NopBaoCaoRequest(30m + 35m * idx, true), ct));
                await _dong.ChayAsync(gvhd, coSoId, sp => sp.GetRequiredService<ITienDoService>().NhanXetBaoCaoAsync(
                    baoCao.Id, new NhanXetBaoCaoRequest(8.0m, idx == 0 ? "Đã nộp đề cương, bám sát kế hoạch." : "Tiến độ đúng kế hoạch."), ct));
            }

            if (!kb.DaNopQuyen())
            {
                continue;
            }

            await _dong.ChayAsync(sinhVien, coSoId, sp => sp.GetRequiredService<IQuyenService>().NopQuyenAsync(
                id, new MemoryStream(PdfMau($"Quyển ĐATN {maSV}")), "quyen.pdf", "application/pdf", ct: ct));
            await _dong.ChayAsync(gvhd, coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
                id, new YKienGvhdRequest(true, null, 8.0m, null), ct));

            if (kb is KB.ChoGvdd or KB.DaoVan)
            {
                continue; // GVĐD chưa đọc duyệt.
            }

            var gvdd = await NguoiGvAsync(GvddCuaSV[maSV], ct);
            var request = kb switch
            {
                KB.SuaGap => new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "Cần sửa phần kết luận và tài liệu tham khảo.", 6.5m, clock.Today.AddDays(3)),
                KB.KhongDongY => new DocDuyetRequest(KetQuaDocDuyetLoai.KhongDongY, "Nội dung chưa đạt yêu cầu của một đồ án tốt nghiệp.", null, null),
                _ => new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đạt yêu cầu.", 8.0m, null),
            };
            await _dong.ChayAsync(gvdd, coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(id, request, ct));
        }
    }

    /// <summary>Xét bảo vệ cả đợt (K1–K6). Chỉ chấp nhận đúng ca thiết kế: GVĐD chưa đọc duyệt.</summary>
    private async Task XetBaoVeAsync(long dotId, long coSoId, NguoiThucHien pdt, CancellationToken ct)
    {
        var ketQua = await _dong.ChayAsync(pdt, coSoId,
            sp => sp.GetRequiredService<IXetBaoVeBatchRunner>().ChayAsync(dotId, pdt.TaiKhoanId, null, ct));
        var ngoaiDuKien = ketQua.Loi.Where(l => l.Code != "UPM_BAO_VE_THIEU_DOC_DUYET").ToList();
        if (ngoaiDuKien.Count > 0)
        {
            throw new InvalidOperationException("Demo CNTT: xét bảo vệ có hồ sơ không được xét: "
                + string.Join("; ", ngoaiDuKien.Select(l => $"{l.MaSV} {l.Code}: {l.Message}")));
        }
    }

    // ------------------------------------------------------------------ Bảo vệ

    private static readonly string[] HdA = ["GV010", "GV006", "GV007"]; // Chủ tịch, Thư ký, Ủy viên
    private static readonly string[] HdB = ["GV011", "GV008", "GV009"];

    /// <summary>
    /// Hai hội đồng (thành viên không là GVHD của SV trong hội đồng). HĐ-A: đã chấm đủ và chốt. HĐ-B: phiên đang mở,
    /// phiếu nộp dở dang (3/2/1/0 phiếu) – «đang bảo vệ». Lịch cùng ngày hôm nay, hai phòng.
    /// </summary>
    private async Task BaoVeAsync(long dotId, long coSoId, long khoaId, NguoiThucHien pdt, IReadOnlyDictionary<string, long> hoSo,
        Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        var phongA = (await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IPhongBaoVeService>()
            .TaoAsync(new PhongBaoVeRequest(coSoId, "Phòng 301 – UTC2", 30), ct))).Id;
        var phongB = (await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IPhongBaoVeService>()
            .TaoAsync(new PhongBaoVeRequest(coSoId, "Phòng 302 – UTC2", 30), ct))).Id;

        var hdA = await TaoHoiDongAsync(coSoId, pdt, khoaId, dotId, "HD001", "QD002", "Hội đồng 1 – Hệ thống thông tin & AI (đã bảo vệ, đã chốt)", HdA, ct);
        var hdB = await TaoHoiDongAsync(coSoId, pdt, khoaId, dotId, "HD002", "QD003", "Hội đồng 2 – Phần mềm & Mạng (đang bảo vệ)", HdB, ct);

        var svA = kichBan.Where(k => k.Value.TrongHdA()).Select(k => k.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var svB = kichBan.Where(k => k.Value.TrongHdB()).Select(k => k.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var ngay = clock.Today;
        var suats = new List<SuatLichRequest>();
        for (var i = 0; i < svA.Count; i++)
        {
            suats.Add(new SuatLichRequest(hdA.Id, hoSo[svA[i]], phongA, ngay, (byte)(1 + i / 4), i % 4 + 1));
        }

        for (var i = 0; i < svB.Count; i++)
        {
            suats.Add(new SuatLichRequest(hdB.Id, hoSo[svB[i]], phongB, ngay, (byte)(3 + i / 4), i % 4 + 1));
        }

        var giaoVu = await TaiKhoanAsync("giaovu.cntt", ct);
        var lich = await _dong.ChayAsync(giaoVu, coSoId, sp => sp.GetRequiredService<ILichBaoVeService>().LuuAsync(dotId, new LuuLichBaoVeRequest(suats), ct));
        var lichTheoSV = lich.ToDictionary(x => x.SVTrongDotId, x => x.Id);

        foreach (var (hd, cauHinh, dsSV) in new[] { (hdA, HdA, svA), (hdB, HdB, svB) })
        {
            await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IMoPhienService>().MoPhienAsync(hd.Id,
                new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), ct));

            foreach (var maSV in dsSV)
            {
                var kb = kichBan[maSV];
                var lichId = lichTheoSV[hoSo[maSV]];
                for (var p = 0; p < kb.SoPhieuDaNop(); p++)
                {
                    var member = await NguoiGvAsync(cauHinh[p], ct);
                    var diem = DiemPhieu(kb == KB.KhongDat, p, dsSV.IndexOf(maSV));
                    await _dong.ChayAsync(member, coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(lichId,
                        new LuuPhieuDiemRequest(diem, "Trình bày rõ ràng, mạch lạc, trả lời câu hỏi của hội đồng đầy đủ."), ct));
                    await _dong.ChayAsync(member, coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichId, ct));
                }
            }
        }

        // HĐ-A chốt: DAT / KHONG_DAT theo phiếu. HĐ-B giữ lại (phiên đang mở, chưa đủ phiếu).
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IChotDiemService>().ChotAsync(hdA.Id, ct));
    }

    /// <summary>Điểm phiếu: chênh lệch dưới 2,0 giữa các thành viên (không cần Chủ tịch xác nhận). Đạt 7,0–9,0; không đạt ~2.</summary>
    private static decimal DiemPhieu(bool khongDat, int p, int soTT)
    {
        decimal[] lech = [0m, -0.5m, 0.5m];
        var goc = khongDat ? 2.0m : 7.5m + 0.5m * (soTT % 4);
        return goc + lech[p];
    }

    private async Task<HoiDongItem> TaoHoiDongAsync(long coSoId, NguoiThucHien pdt, long khoaId, long dotId, string maHD, string soQD, string tenHD,
        string[] thanhVien, CancellationToken ct)
    {
        ChucDanhHoiDong[] chucDanh = [ChucDanhHoiDong.ChuTich, ChucDanhHoiDong.ThuKy, ChucDanhHoiDong.UyVien];
        var tvRequest = new List<ThanhVienHoiDongRequest>();
        for (var i = 0; i < thanhVien.Length; i++)
        {
            tvRequest.Add(new ThanhVienHoiDongRequest((await NguoiGvAsync(thanhVien[i], ct)).GiangVienId!.Value, chucDanh[i]));
        }

        // Lãnh đạo Khoa đề xuất; Phòng Đào tạo ghi nhận quyết định thành lập.
        var ldk = await TaiKhoanAsync("ldk.cntt", ct);
        var hd = await _dong.ChayAsync(ldk, coSoId, sp => sp.GetRequiredService<IHoiDongService>().TaoAsync(dotId,
            new HoiDongTaoRequest(khoaId, maHD, tenHD, HinhThucBaoVe.TrucTiep, null, tvRequest), ct));
        return await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IHoiDongService>().GhiNhanQuyetDinhAsync(hd.Id,
            new GhiNhanQuyetDinhHoiDongRequest(soQD, new DateOnly(2026, 11, 20), null, "Trưởng phòng Đào tạo"), ct));
    }

    // ------------------------------------------------------------------ Bản cuối, hồ sơ phụ

    private async Task BanCuoiAsync(long coSoId, IReadOnlyList<DuAnDemo> duAn, IReadOnlyDictionary<string, long> hoSo,
        Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        var thuVien = await TaiKhoanAsync("thuvien", ct);
        foreach (var (maSV, kb) in kichBan.Where(k => k.Value is KB.ChoBanCuoi or KB.HoanTat).OrderBy(k => k.Key, StringComparer.Ordinal))
        {
            var sinhVien = await TaiKhoanAsync(maSV, ct);
            var pb = await _dong.ChayAsync(sinhVien, coSoId, sp => sp.GetRequiredService<IQuyenService>().NopBanCuoiAsync(
                hoSo[maSV], new MemoryStream(PdfMau($"Bản cuối {maSV}")), "ban-cuoi.pdf", "application/pdf", ct));
            if (kb == KB.ChoBanCuoi)
            {
                continue; // nộp rồi, chờ GVHD xác nhận.
            }

            var gvhd = await NguoiGvAsync(duAn.Single(x => x.MaSV == maSV).MaGVHD, ct);
            await _dong.ThucHienAsync(gvhd, coSoId, sp => sp.GetRequiredService<IQuyenService>().BanCuoiGvhdXacNhanAsync(
                pb.Id, new BanCuoiXacNhanRequest(true, "Đạt yêu cầu bản cuối."), ct));
            await _dong.ChayAsync(thuVien, coSoId, sp => sp.GetRequiredService<IQuyenService>().ThuVienTiepNhanBanCuoiAsync(pb.Id, ct));
        }
    }

    /// <summary>Liêm chính (SV DaoVan trùng 40% &gt; ngưỡng 25%), đơn xin dừng và xin gia hạn đang chờ.</summary>
    private async Task HoSoPhuAsync(long coSoId, NguoiThucHien pdt, IReadOnlyDictionary<string, long> hoSo, Dictionary<string, KB> kichBan, CancellationToken ct)
    {
        var maDaoVan = kichBan.Single(k => k.Value == KB.DaoVan).Key;
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IQuyenService>().NhapTayDaoVanAsync(hoSo[maDaoVan],
            new NhapTayDaoVanRequest("Turnitin", 40m), ct));
        var lienChinhId = await db.HoSoLiemChinh.Where(x => x.SVTrongDotId == hoSo[maDaoVan]).Select(x => x.Id).SingleAsync(ct);
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().GhiNhanAsync(lienChinhId,
            new LiemChinhGhiNhanRequest("Tỉ lệ trùng 40%, đã mời sinh viên giải trình."), ct));

        var tien1 = kichBan.Where(k => k.Value == KB.Tien1).Select(k => k.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var svDung = await TaiKhoanAsync(tien1[0], ct);
        await _dong.ChayAsync(svDung, coSoId, sp => sp.GetRequiredService<ITienDoService>().TaoDonAsync(hoSo[tien1[0]],
            new DonTienDoTaoRequest(LoaiDon.XinDung, "Xin dừng thực hiện một thời gian vì lý do sức khỏe."), ct));
        var svGiaHan = await TaiKhoanAsync(tien1[1], ct);
        await _dong.ChayAsync(svGiaHan, coSoId, sp => sp.GetRequiredService<ITienDoService>().TaoDonAsync(hoSo[tien1[1]],
            new DonTienDoTaoRequest(LoaiDon.GiaHan, "Xin gia hạn nộp quyển thêm hai tuần do bổ sung thực nghiệm."), ct));
    }

    // ------------------------------------------------------------------ Tiện ích

    private static byte[] PdfMau(string noiDung) =>
        System.Text.Encoding.ASCII.GetBytes($"%PDF-1.4\n% {System.Text.RegularExpressions.Regex.Replace(noiDung, "[^\\x20-\\x7E]", "?")}\n%%EOF\n");

    private async Task<NguoiThucHien> TaiKhoanAsync(string tenDangNhap, CancellationToken ct)
    {
        var tk = await db.TaiKhoan.Where(x => x.TenDangNhap == tenDangNhap)
            .Select(x => new { x.Id, x.TenDangNhap, x.GiangVienId, x.SinhVienId }).SingleAsync(ct);
        return new NguoiThucHien(tk.Id, tk.TenDangNhap, tk.GiangVienId, tk.SinhVienId);
    }

    /// <summary>Tài khoản của giảng viên theo mã GV (tên đăng nhập là mã tài khoản thật như ttdung, tpnha…).</summary>
    private async Task<NguoiThucHien> NguoiGvAsync(string maGV, CancellationToken ct)
    {
        var gvId = await db.GiangVien.Where(g => g.MaGV == maGV || g.MaGV == "CNTT-" + maGV).Select(g => g.Id).SingleAsync(ct);
        var tk = await db.TaiKhoan.Where(t => t.GiangVienId == gvId && t.LoaiTK == LoaiTaiKhoan.GV)
            .Select(t => new { t.Id, t.TenDangNhap, t.GiangVienId }).SingleAsync(ct);
        return new NguoiThucHien(tk.Id, tk.TenDangNhap, tk.GiangVienId);
    }

    private async Task<int> QuotaAsync(string maGV, CancellationToken ct) =>
        await db.GiangVien.Where(g => g.MaGV == maGV || g.MaGV == "CNTT-" + maGV).Select(g => g.QuotaToiDa).SingleAsync(ct);

    internal static Dictionary<string, KB> DacBietMaSV() => new()
    {
        ["6051071100"] = KB.QuaHanToiDa, // K60: hết thời gian đào tạo tối đa (A12)
        ["6051071146"] = KB.QuaHanToiDa,
        ["6251071044"] = KB.HoanChuaTTTN, // K62 chưa học TTTN → K6
        ["6251071073"] = KB.HoanNoTinChi, // K62 nợ 6 TC (đủ giao, phải trả nợ) → K4
        ["6251071106"] = KB.HoanGpaThap, // K62 GPA < 1,90 → K5
    };

    internal static List<DuAnDemo> PoolSapXep(IReadOnlyList<DuAnDemo> duAn)
    {
        var dacBiet = DacBietMaSV();
        return duAn.Where(d => !dacBiet.ContainsKey(d.MaSV)).OrderBy(d => d.MaSV, StringComparer.Ordinal).ToList();
    }

    internal static IReadOnlyList<DuAnDemo> PoolChoDotCu(IReadOnlyList<DuAnDemo> duAn) =>
        PoolSapXep(duAn).Skip(18).Take(25).ToList();

    internal static IReadOnlyList<DuAnDemo> PoolChoDotKe(IReadOnlyList<DuAnDemo> duAn) =>
        PoolSapXep(duAn).Skip(43).ToList();

    internal static IReadOnlyList<DuAnDemo> DocDuAn()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Không tìm thấy tài nguyên nhúng '{ResourceName}'.");
        return JsonSerializer.Deserialize<DuAnPayload>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })?.DuAn
            ?? throw new InvalidOperationException("Dữ liệu dự án rỗng.");
    }
}

internal sealed record DuAnPayload(IReadOnlyList<DuAnDemo> DuAn);

internal sealed record DuAnDemo(string MaSV, string HoTen, int KhoaHoc, string Lop, string MaGVHD, string TenDeTai);

/// <summary>Kịch bản (trạng thái đích khi bộ demo kết thúc).</summary>
internal enum KB
{
    KhongDuDk,
    QuaHanToiDa,
    ChoXetDuDk,
    ChoXetSau,
    DaGiao,
    Tien1,
    Tien2,
    Tien3,
    ChoGvdd,
    DaoVan,
    SuaGap,
    KhongDongY,
    HoanChuaTTTN,
    HoanNoTinChi,
    HoanGpaThap,
    DuocBaoVe,
    HdB3Phieu,
    HdB2Phieu,
    HdB1Phieu,
    HdB0Phieu,
    Dat,
    KhongDat,
    ChoBanCuoi,
    HoanTat,
}

internal static class KBExt
{
    /// <summary>Có đề tài + phân công + nằm trong QĐ giao.</summary>
    public static bool CoDeTai(this KB k) => k is not (KB.KhongDuDk or KB.QuaHanToiDa or KB.ChoXetDuDk or KB.ChoXetSau);

    /// <summary>Đã qua T04 (đang thực hiện hoặc xa hơn).</summary>
    public static bool DaBatDau(this KB k) => k.CoDeTai() && k != KB.DaGiao;

    public static int SoMocDaNop(this KB k) => k switch
    {
        KB.Tien1 => 1,
        KB.Tien2 => 2,
        _ => 3,
    };

    public static bool DaNopQuyen(this KB k) => k.DaBatDau() && k is not (KB.Tien1 or KB.Tien2 or KB.Tien3);

    public static bool TrongHdA(this KB k) => k is KB.Dat or KB.KhongDat or KB.ChoBanCuoi or KB.HoanTat;

    public static bool TrongHdB(this KB k) => k is KB.HdB3Phieu or KB.HdB2Phieu or KB.HdB1Phieu or KB.HdB0Phieu;

    public static int SoPhieuDaNop(this KB k) => k switch
    {
        KB.HdB3Phieu => 3,
        KB.HdB2Phieu => 2,
        KB.HdB1Phieu => 1,
        KB.HdB0Phieu => 0,
        _ => 3,
    };
}
