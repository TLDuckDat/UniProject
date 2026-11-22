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

namespace Upm.Infrastructure.Persistence.Seed.Demo;

/// <summary>
/// Bộ dữ liệu demo (chỉ Development, bật bằng <c>Seed:Demo = true</c>): mỗi cơ sở một đợt
/// «Đợt demo HK1 2026–2027» với 20 sinh viên ở các trạng thái đầu đợt.
/// <para>
/// Quy tắc: danh mục, sinh viên và bảng điểm (dữ liệu nguồn) ghi thẳng như seed mẫu; MỌI thay đổi trạng thái hồ sơ
/// đi qua service và workflow với tài khoản thật (<see cref="SeedActor"/>), nên kiểm quyền và luật chạy như khi dùng thật.
/// Idempotent: đã có đợt demo thì bỏ qua.
/// </para>
/// </summary>
public sealed class DemoDataSeeder(
    UpmDbContext db,
    IServiceScopeFactory scopes,
    IHttpContextAccessor accessor,
    IClock clock,
    IPasswordHasher<TaiKhoan> hasher,
    ILogger<DemoDataSeeder> logger)
{
    /// <summary>Mã gốc của đợt demo; mỗi cơ sở thêm hậu tố «-HN» / «-HCM». Mã đợt tối đa 20 ký tự (DotDATNService).</summary>
    public const string MaDotGoc = "DEMO-HK1-26-27";

    public const string TenDot = "Đợt demo HK1 2026–2027";

    /// <summary>Đợt mở HK2 để làm lại (cùng cơ sở); mã tối đa 20 ký tự.</summary>
    public const string MaDotLamLai = "DEMO-HK2-26-27";

    public const string TenDotLamLai = "Đợt demo HK2 2026–2027 (làm lại)";

    /// <summary>Số quyết định nháp cuối cùng của bộ demo (cơ sở HCM): đánh dấu bộ đã hoàn tất.</summary>
    internal const string DauHoanTat = "DEMO-NHAP-HCM-01";

    /// <summary>Đợt bắt đầu trước hôm nay để T04 áp dụng được; hạn nộp quyển sau hôm nay.</summary>
    internal static readonly DateOnly NgayBatDau = new(2026, 9, 1);

    internal static readonly DateOnly HanNopQuyen = new(2026, 12, 31);

    /// <summary>Số SV demo mỗi cơ sở.</summary>
    internal const int SoSVMoiCoSo = 20;

    private static readonly decimal[] Offsets = [0m, 0.5m, -0.5m, 1.0m, -1.0m];

    private static readonly string[] HoDem =
        ["Nguyễn Văn", "Trần Thị", "Lê Minh", "Phạm Thu", "Hoàng Đức", "Vũ Thị", "Đặng Quốc", "Bùi Thanh", "Ngô Gia", "Đỗ Ngọc"];

    private static readonly string[] Ten =
        ["Anh", "Bảo", "Châu", "Dũng", "Giang", "Hà", "Khang", "Linh", "Minh", "Nam", "Phúc", "Quân", "Sơn", "Thảo", "Uyên", "Vinh", "Yến", "Hạnh", "Khoa", "Tuấn"];

    private readonly SeedActor _dong = new(accessor, scopes);

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.Khoa.AnyAsync(ct))
        {
            throw new InvalidOperationException("Bộ dữ liệu demo cần danh mục và sinh viên mẫu: bật Database:SeedSampleData trước.");
        }

        // Bước cuối của bộ demo là quyết định nháp của HCM: có nó thì bộ đã hoàn tất.
        if (await db.QuyetDinh.AnyAsync(x => x.SoQuyetDinh == DauHoanTat, ct))
        {
            logger.LogInformation("Đã có bộ dữ liệu demo đầy đủ – bỏ qua.");
            return;
        }

        if (await db.DotDATN.AnyAsync(x => x.MaDot.StartsWith(MaDotGoc), ct))
        {
            throw new InvalidOperationException("Bộ dữ liệu demo đang dở dang (lần chạy trước bị lỗi giữa chừng). " +
                "Tạo lại CSDL dev (docker compose down -v; docker compose up -d) rồi bật Seed:Demo.");
        }

        await BatKiemDaoVanDemoAsync(ct);
        await DamBaoTaiKhoanGiangVienAsync(ct);
        await DamBaoGiangVienBoSungAsync(ct);
        await DamBaoLanhDaoKhoaAsync(ct);
        await DamBaoGiaoVuHcmAsync(ct);
        foreach (var co in CoSoDemo.TatCa)
        {
            await SeedCoSoAsync(co, ct);
        }

        logger.LogInformation("Đã seed bộ dữ liệu demo: {SoCoSo} cơ sở, {SoSV} sinh viên.",
            CoSoDemo.TatCa.Count, CoSoDemo.TatCa.Count * SoSVMoiCoSo);
    }

    // ------------------------------------------------------------------ Tài khoản bổ sung

    /// <summary>GV005 (HCM) cần tài khoản để đóng vai GVĐD ở demo; các GV khác đã có trong seed mẫu.</summary>
    private async Task DamBaoTaiKhoanGiangVienAsync(CancellationToken ct)
    {
        if (await db.TaiKhoan.AnyAsync(x => x.TenDangNhap == "gv005", ct))
        {
            return;
        }

        var gvId = await db.GiangVien.Where(x => x.MaGV == "GV005").Select(x => x.Id).SingleAsync(ct);
        var khoaId = await db.Khoa.Where(k => k.CoSo.MaCoSo == "HCM" && k.MaKhoa == "KT").Select(k => k.Id).SingleAsync(ct);
        var vaiTroId = await db.VaiTro.Where(v => v.MaVaiTro == "GiangVien").Select(v => v.Id).SingleAsync(ct);

        var tk = new TaiKhoan
        {
            TenDangNhap = "gv005",
            Email = "gv005@utc.edu.vn",
            GiangVienId = gvId,
            LoaiTK = LoaiTaiKhoan.GV,
            ConHoatDong = true,
        };
        tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
        db.TaiKhoan.Add(tk);
        await db.SaveChangesAsync(ct);
        db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroId, KhoaId = khoaId });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Dữ liệu dev: bật kiểm đạo văn cho khoa CT đại trà (seed mẫu để tắt cho Kỹ thuật) để demo hồ sơ liêm chính (D11/G06).
    /// Ngưỡng 25% (như cấu hình mẫu của khoa đại trà). Ghi trong docs/DEMO.md.
    /// </summary>
    private async Task BatKiemDaoVanDemoAsync(CancellationToken ct)
    {
        var khoaCT = await db.Khoa.Where(k => k.MaKhoa == "CT").Select(k => k.Id).ToListAsync(ct);
        var thamSo = await db.ThamSoDaoVan.Where(x => khoaCT.Contains(x.KhoaId) && x.ChuongTrinh == LoaiChuongTrinh.DaiTra).ToListAsync(ct);
        foreach (var ts in thamSo)
        {
            ts.Bat = true;
            ts.NguongPhanTram = 25.0m;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>Lãnh đạo Khoa CT từng cơ sở đề xuất hội đồng: HN đã có «ldk.ct.hn» trong seed mẫu; HCM tạo «ldk.ct.hcm».</summary>
    private async Task DamBaoLanhDaoKhoaAsync(CancellationToken ct)
    {
        const string ten = "ldk.ct.hcm";
        if (await db.TaiKhoan.AnyAsync(x => x.TenDangNhap == ten, ct))
        {
            return;
        }

        var coSoId = await db.CoSo.Where(c => c.MaCoSo == "HCM").Select(c => c.Id).SingleAsync(ct);
        var khoaId = await db.Khoa.Where(k => k.CoSoId == coSoId && k.MaKhoa == "CT").Select(k => k.Id).SingleAsync(ct);
        var vaiTroId = await db.VaiTro.Where(v => v.MaVaiTro == "LanhDaoKhoa").Select(v => v.Id).SingleAsync(ct);
        var tk = new TaiKhoan { TenDangNhap = ten, Email = $"{ten}@utc.edu.vn", LoaiTK = LoaiTaiKhoan.NoiBo, ConHoatDong = true };
        tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
        db.TaiKhoan.Add(tk);
        await db.SaveChangesAsync(ct);
        db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroId, KhoaId = khoaId });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Giáo vụ CT HCM xếp lịch bảo vệ: HN đã có «giaovu.ct.hn» trong seed mẫu; HCM tạo «giaovu.ct.hcm».</summary>
    private async Task DamBaoGiaoVuHcmAsync(CancellationToken ct)
    {
        const string ten = "giaovu.ct.hcm";
        if (await db.TaiKhoan.AnyAsync(x => x.TenDangNhap == ten, ct))
        {
            return;
        }

        var coSoId = await db.CoSo.Where(c => c.MaCoSo == "HCM").Select(c => c.Id).SingleAsync(ct);
        var khoaId = await db.Khoa.Where(k => k.CoSoId == coSoId && k.MaKhoa == "CT").Select(k => k.Id).SingleAsync(ct);
        var vaiTroId = await db.VaiTro.Where(v => v.MaVaiTro == "GiaoVu").Select(v => v.Id).SingleAsync(ct);
        var tk = new TaiKhoan { TenDangNhap = ten, Email = $"{ten}@utc.edu.vn", LoaiTK = LoaiTaiKhoan.NoiBo, ConHoatDong = true };
        tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
        db.TaiKhoan.Add(tk);
        await db.SaveChangesAsync(ct);
        db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroId, KhoaId = khoaId });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>GV bổ sung cho hội đồng demo (không là GVHD của SV trong hội đồng): GV + tài khoản, quyền GiangVien theo khoa.</summary>
    private async Task DamBaoGiangVienBoSungAsync(CancellationToken ct)
    {
        var vaiTroId = await db.VaiTro.Where(v => v.MaVaiTro == "GiangVien").Select(v => v.Id).SingleAsync(ct);
        foreach (var (maGV, hoTen, ma, maKhoa, maBM, quota) in CoSoDemo.GiangVienBoSung)
        {
            if (await db.GiangVien.AnyAsync(x => x.MaGV == maGV, ct))
            {
                continue;
            }

            var coSoId = await db.CoSo.Where(c => c.MaCoSo == ma).Select(c => c.Id).SingleAsync(ct);
            var khoaId = await db.Khoa.Where(k => k.CoSoId == coSoId && k.MaKhoa == maKhoa).Select(k => k.Id).SingleAsync(ct);
            var boMonId = await db.BoMon.Where(b => b.KhoaId == khoaId && b.MaBM == maBM).Select(b => b.Id).SingleAsync(ct);
            var email = $"{maGV.ToLowerInvariant()}@utc.edu.vn";
            var gv = new GiangVien
            {
                MaGV = maGV, HoTen = hoTen, LoaiGV = LoaiGiangVien.CoHuu, QuotaToiDa = quota,
                BoMonId = boMonId, CoSoId = coSoId, Email = email, ConHoatDong = true,
            };
            db.GiangVien.Add(gv);
            await db.SaveChangesAsync(ct);

            var tk = new TaiKhoan
            {
                TenDangNhap = maGV.ToLowerInvariant(), Email = email, GiangVienId = gv.Id, LoaiTK = LoaiTaiKhoan.GV, ConHoatDong = true,
            };
            tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
            db.TaiKhoan.Add(tk);
            await db.SaveChangesAsync(ct);
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroId, KhoaId = khoaId });
            await db.SaveChangesAsync(ct);
        }
    }

    // ------------------------------------------------------------------ Một cơ sở

    private async Task SeedCoSoAsync(CoSoDemo co, CancellationToken ct)
    {
        var coSoId = await db.CoSo.Where(c => c.MaCoSo == co.Ma).Select(c => c.Id).SingleAsync(ct);
        var ctdtId = await db.ChuongTrinhDaoTao.Where(c => c.MaCTDT == $"7580205-{co.Ma}").Select(c => c.Id).SingleAsync(ct);
        var pdt = await TaiKhoanAsync(co.TaiKhoanPdt, ct);

        var svs = await TaoSinhVienAsync(co, coSoId, ctdtId, ct);
        await DamBaoTaiKhoanSinhVienAsync(coSoId, svs, ct);
        var dotId = await TaoDotAsync(co, coSoId, pdt, ct);

        // Đầu đợt: mọi SV trừ SV «chờ xét» (thêm sau khi đã xét giao).
        var dauDot = svs.Where(s => s.KichBan != KichBanDemo.ChoXet).ToList();
        await ThemHoSoAsync(dotId, coSoId, pdt, ctdtId, dauDot, ct);
        await XetGiaoAsync(dotId, coSoId, pdt, ct);

        var hoSo = await HoSoTheoMaSVAsync(dotId, ct);
        await DeTaiVaPhanCongAsync(co, dotId, coSoId, hoSo, dauDot, ct);
        await GhiQuyetDinhGiaoAsync(co, dotId, coSoId, pdt, hoSo, dauDot, ct);
        await BatDauDotAsync(coSoId, pdt, hoSo, dauDot, ct);
        await QuyenVaDocDuyetAsync(co, dotId, coSoId, pdt, hoSo, dauDot, ct);
        await XetBaoVeAsync(dotId, coSoId, pdt, ct);
        await BaoVeAsync(co, dotId, coSoId, pdt, svs, hoSo, ct);
        await BanCuoiAsync(co, coSoId, pdt, dauDot, hoSo, ct);
        await HoSoPhuAsync(co, dotId, coSoId, pdt, dauDot, hoSo, ct);

        // SV «chờ xét»: thêm sau khi đã xét giao nên chưa có kết quả xét.
        var choXet = svs.Where(s => s.KichBan == KichBanDemo.ChoXet).ToList();
        await ThemHoSoAsync(dotId, coSoId, pdt, ctdtId, choXet, ct);

        // Đợt mở cho đăng ký làm lại: SV PHAI_LAM_LAI/KHONG_DU_DK của bộ demo đăng ký vào đây.
        await TaoDotLamLaiDemoAsync(co, coSoId, pdt, ct);

        logger.LogInformation("Đã seed đợt demo cơ sở {Co} (id {DotId}).", co.Ma, dotId);
    }

    /// <summary>Mỗi SV demo có tài khoản «sv.{mã}» (mật khẩu chung dev) để tự nộp quyển, xin đơn như sinh viên thật.</summary>
    private async Task DamBaoTaiKhoanSinhVienAsync(long coSoId, IReadOnlyList<SVDemo> svs, CancellationToken ct)
    {
        var vaiTroId = await db.VaiTro.Where(v => v.MaVaiTro == "SinhVien").Select(v => v.Id).SingleAsync(ct);
        foreach (var sv in svs)
        {
            var ten = $"sv.{sv.MaSV.ToLowerInvariant()}";
            if (await db.TaiKhoan.AnyAsync(x => x.TenDangNhap == ten, ct))
            {
                continue;
            }

            var tk = new TaiKhoan
            {
                TenDangNhap = ten,
                Email = $"{sv.MaSV.ToLowerInvariant()}@st.utc.edu.vn",
                SinhVienId = sv.SinhVienId,
                LoaiTK = LoaiTaiKhoan.SV,
                ConHoatDong = true,
            };
            tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
            db.TaiKhoan.Add(tk);
            await db.SaveChangesAsync(ct);
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroId, CoSoId = coSoId });
            await db.SaveChangesAsync(ct);
        }
    }

    // ------------------------------------------------------------------ Sinh viên và bảng điểm (dữ liệu nguồn)

    private async Task<List<SVDemo>> TaoSinhVienAsync(CoSoDemo co, long coSoId, long ctdtId, CancellationToken ct)
    {
        var hocPhan = await db.HocPhan.ToDictionaryAsync(h => h.MaHP, h => h.Id, ct);
        var plan = HocPhanCatalog.KeHoachKyThuat;
        var kyCuoi = plan.Max(p => p.HocKy);
        var nhapHoc = new DateOnly(2024, 9, 1);
        var now = clock.Now.UtcDateTime;
        var ketQua = new List<SVDemo>();

        for (var i = 0; i < SoSVMoiCoSo; i++)
        {
            var kich = KichBanDemoRules.Cua(i);
            var maSV = $"65{co.Ma}{101 + i:D3}";
            var da = await db.SinhVien.Where(s => s.MaSV == maSV).Select(s => (long?)s.Id).FirstOrDefaultAsync(ct);
            if (da is { } daId)
            {
                ketQua.Add(new SVDemo(maSV, daId, kich));
                continue;
            }

            var sv = new SinhVien
            {
                MaSV = maSV,
                HoTen = TenSV(co, i),
                NgaySinh = new DateOnly(2003, 1 + i % 12, 10 + i % 15),
                KhoaHoc = 65,
                CTDTId = ctdtId,
                CoSoId = coSoId,
                TrangThaiHocTap = TrangThaiHocTap.DangHoc,
                NgayNhapHoc = nhapHoc,
                Email = $"{maSV.ToLowerInvariant()}@st.utc.edu.vn",
            };
            db.SinhVien.Add(sv);
            await db.SaveChangesAsync(ct);

            db.ThongTinTienDoSV.Add(new ThongTinTienDoSV
            {
                SinhVienId = sv.Id,
                KyCuoiKeHoach = DevDataSeeder.TenHocKy(nhapHoc.Year, kyCuoi),
                HanToiDa = nhapHoc.AddYears(10),
                DungTienDo = true,
                DongBoLuc = now,
            });

            var stt = 0;
            foreach (var p in plan.Where(p => !p.ThayTheDATN && p.MaHP != "KTH-DATN"))
            {
                // SV chưa học TTTN: bỏ học phần TTTN (K6 không đạt). SV GPA thấp: mọi học phần đạt sát ngưỡng dưới.
                if (p.MaHP == "KTH-TTTN" && KichBanDemoRules.ChuaTTTN(i))
                {
                    continue;
                }

                var hocKy = DevDataSeeder.TenHocKy(nhapHoc.Year, p.HocKy);
                var diem = KichBanDemoRules.GpaThap(i) ? 4.5m : Math.Clamp(7.5m + Offsets[stt++ % Offsets.Length], 4.0m, 10.0m);
                db.BangDiem.Add(KichBanDemoRules.NoHocPhan(kich, p.MaHP)
                    ? BangDiemRot(sv.Id, hocPhan[p.MaHP], hocKy, now)
                    : BangDiemDat(sv.Id, hocPhan[p.MaHP], hocKy, diem, now));
            }

            await db.SaveChangesAsync(ct);
            ketQua.Add(new SVDemo(maSV, sv.Id, kich));
        }

        return ketQua;
    }

    private static string TenSV(CoSoDemo co, int i) =>
        $"{HoDem[(i + (co.Ma == "HCM" ? 5 : 0)) % HoDem.Length]} {Ten[i % Ten.Length]}";

    private static BangDiem BangDiemDat(long svId, long hpId, string hocKy, decimal diem10, DateTime now)
    {
        var (chu, he4) = ThangDiem.Quy(diem10);
        return new BangDiem
        {
            SinhVienId = svId, HocPhanId = hpId, HocKy = hocKy, LanHoc = 1, Diem10 = diem10,
            DiemChu = chu, Diem4 = he4, TrangThaiDiem = TrangThaiDiem.Dat, NguonDongBo = "DEMO", DongBoLuc = now,
        };
    }

    private static BangDiem BangDiemRot(long svId, long hpId, string hocKy, DateTime now)
    {
        var (chu, he4) = ThangDiem.Quy(3.0m);
        return new BangDiem
        {
            SinhVienId = svId, HocPhanId = hpId, HocKy = hocKy, LanHoc = 1, Diem10 = 3.0m,
            DiemChu = chu, Diem4 = he4, TrangThaiDiem = TrangThaiDiem.Rot, NguonDongBo = "DEMO", DongBoLuc = now,
        };
    }

    // ------------------------------------------------------------------ Đợt, hồ sơ, xét giao (qua service)

    /// <summary>Đợt mở HK2 cùng cơ sở để SV làm lại đăng ký vào (không có hồ sơ nào lúc tạo).</summary>
    private async Task TaoDotLamLaiDemoAsync(CoSoDemo co, long coSoId, NguoiThucHien pdt, CancellationToken ct) =>
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoDotAsync(
            new DotDATNRequest(coSoId, $"{MaDotLamLai}-{co.Ma}", TenDotLamLai, "2026-2027", 2,
                new DateOnly(2027, 2, 8), 12, new DateOnly(2027, 6, 30)), ct));

    private async Task<long> TaoDotAsync(CoSoDemo co, long coSoId, NguoiThucHien pdt, CancellationToken ct)
    {
        var item = await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoDotAsync(
            new DotDATNRequest(coSoId, $"{MaDotGoc}-{co.Ma}", TenDot, "2026-2027", 1, NgayBatDau, 12, HanNopQuyen), ct));
        return item.Id;
    }

    private async Task ThemHoSoAsync(long dotId, long coSoId, NguoiThucHien pdt, long ctdtId, IReadOnlyList<SVDemo> svs, CancellationToken ct)
    {
        if (svs.Count == 0)
        {
            return;
        }

        var ketQua = await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(
            dotId, svs.Select(s => new HoSoTrongDotRequest(s.SinhVienId, ctdtId)).ToList(), ct));
        if (ketQua.SoDaThem != svs.Count)
        {
            var lyDo = string.Join("; ", ketQua.BoQua.Select(b => $"{b.MaSV}: {b.LyDo}"));
            throw new InvalidOperationException($"Demo: chỉ thêm {ketQua.SoDaThem}/{svs.Count} hồ sơ. {lyDo}");
        }
    }

    /// <summary>Xét giao cả đợt. Không bỏ qua kết quả lô: hồ sơ nào lỗi thì dừng seed và nêu lý do.</summary>
    private async Task XetGiaoAsync(long dotId, long coSoId, NguoiThucHien pdt, CancellationToken ct)
    {
        var ketQua = await _dong.ChayAsync(pdt, coSoId,
            sp => sp.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotId, pdt.TaiKhoanId, null, ct));
        if (ketQua.Loi.Count > 0)
        {
            throw new InvalidOperationException("Demo: xét giao có hồ sơ không được xét: "
                + string.Join("; ", ketQua.Loi.Select(l => $"{l.MaSV} {l.Code}: {l.Message}")));
        }
    }

    private async Task<IReadOnlyDictionary<string, long>> HoSoTheoMaSVAsync(long dotId, CancellationToken ct) =>
        await db.SVTrongDot.Where(x => x.DotId == dotId)
            .Select(x => new { x.Id, x.SinhVien.MaSV })
            .ToDictionaryAsync(x => x.MaSV, x => x.Id, ct);

    // ------------------------------------------------------------------ Đề tài, phân công, quyết định giao

    private async Task DeTaiVaPhanCongAsync(CoSoDemo co, long dotId, long coSoId, IReadOnlyDictionary<string, long> hoSo,
        IReadOnlyList<SVDemo> svs, CancellationToken ct)
    {
        var dangLam = svs.Where(s => s.KichBan is KichBanDemo.DaGiao or KichBanDemo.DangThucHien).ToList();
        // Quota đếm cả vai GVHD và GVĐD; vượt quota thì Trưởng BM xác nhận ngoại lệ (B03), như khi dùng thật.
        var soGan = new Dictionary<string, int>();
        var gvdd = await GiangVienAsync(co.MaGVDD, ct);
        var gvddNguoi = await NguoiGiangVienAsync(co.MaGVDD, ct);
        for (var i = 0; i < dangLam.Count; i++)
        {
            var sv = dangLam[i];
            var bm = co.BoMon[i % co.BoMon.Count];
            var gvhd = await NguoiGiangVienAsync(bm.MaGVHD, ct);
            var tbm = await TaiKhoanAsync(bm.TaiKhoanTBM, ct);
            var boMonId = await BoMonAsync(coSoId, bm.MaBM, ct);

            var deTai = await _dong.ChayAsync(gvhd, coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
                new DeTaiTaoRequest(dotId, boMonId, $"Đề tài demo {co.Ma}-{sv.MaSV}: nghiên cứu công trình giao thông",
                    "Đề tài mẫu phục vụ bộ dữ liệu demo.", LoaiDeTai.CheTao), ct));
            await _dong.ChayAsync(tbm, coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(deTai.Id, true, ct));

            soGan[bm.MaGVHD] = soGan.GetValueOrDefault(bm.MaGVHD) + 1;
            soGan[co.MaGVDD] = soGan.GetValueOrDefault(co.MaGVDD) + 1;
            var vuotQuota = soGan[bm.MaGVHD] > await QuotaAsync(bm.MaGVHD, ct) || soGan[co.MaGVDD] > gvdd.QuotaToiDa;
            await _dong.ChayAsync(tbm, coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
                new PhanCongRequest(hoSo[sv.MaSV], gvhd.GiangVienId!.Value, gvddNguoi.GiangVienId, [], deTai.Id, vuotQuota), ct));
        }
    }

    private async Task GhiQuyetDinhGiaoAsync(CoSoDemo co, long dotId, long coSoId, NguoiThucHien pdt,
        IReadOnlyDictionary<string, long> hoSo, IReadOnlyList<SVDemo> svs, CancellationToken ct)
    {
        var ids = svs.Where(s => s.KichBan is KichBanDemo.DaGiao or KichBanDemo.DangThucHien).Select(s => hoSo[s.MaSV]).ToList();
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotId, new QuyetDinhGiaoRequest($"DEMO-QD-GIAO-{co.Ma}-01", new DateOnly(2026, 11, 10), null, ids,
                "Trưởng phòng Đào tạo"), ct));
    }

    /// <summary>
    /// Đợt đã bắt đầu: chuyển T04 (DA_GIAO → DANG_THUC_HIEN) đúng cơ chế job hằng ngày
    /// (<c>NhacViecService.ChuyenT04Async</c>). SV kịch bản <see cref="KichBanDemo.DaGiao"/> không chuyển: đợt đã bắt đầu
    /// nhưng job chưa chạy, nên hồ sơ còn DA_GIAO cho tới lần chạy job kế tiếp.
    /// </summary>
    private async Task BatDauDotAsync(long coSoId, NguoiThucHien pdt, IReadOnlyDictionary<string, long> hoSo,
        IReadOnlyList<SVDemo> svs, CancellationToken ct)
    {
        foreach (var sv in svs.Where(s => s.KichBan == KichBanDemo.DangThucHien))
        {
            var id = hoSo[sv.MaSV];
            var rv = Convert.ToBase64String(await db.SVTrongDot.Where(x => x.Id == id).Select(x => x.RowVersion).SingleAsync(ct));
            await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IWorkflowService>().TransitionHeThongAsync(
                id, new WorkflowTransitionRequest(rv, MaChuyen: "T04", LyDo: "Đến ngày bắt đầu đợt."), ct));
        }
    }

    // ------------------------------------------------------------------ Báo cáo mốc, quyển, đọc duyệt (qua service)

    /// <summary>
    /// Mỗi SV đang thực hiện: SV đầu (DTH[0..1]) mới nộp báo cáo mốc đầu; SV DTH[2] nộp quyển rồi bị GVĐD yêu cầu sửa gấp;
    /// các SV còn lại nộp đủ báo cáo mọi mốc, quyển, GVHD đồng ý, GVĐD đọc duyệt đạt → DA_NOP_QUYEN.
    /// </summary>
    private async Task QuyenVaDocDuyetAsync(CoSoDemo co, long dotId, long coSoId, NguoiThucHien pdt,
        IReadOnlyDictionary<string, long> hoSo, IReadOnlyList<SVDemo> svs, CancellationToken ct)
    {
        var mocIds = (await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<ITienDoService>().DanhSachMocAsync(dotId, ct)))
            .Select(m => m.Id).ToList();
        var gvdd = await NguoiGiangVienAsync(co.MaGVDD, ct);

        var dangLam = svs.Where(s => s.KichBan is KichBanDemo.DaGiao or KichBanDemo.DangThucHien).ToList();
        var dth = svs.Where(s => s.KichBan == KichBanDemo.DangThucHien).ToList();
        for (var r = 0; r < dth.Count; r++)
        {
            var sv = dth[r];
            var viTri = dangLam.FindIndex(x => x.MaSV == sv.MaSV);
            var gvhd = await NguoiGiangVienAsync(co.BoMon[viTri % co.BoMon.Count].MaGVHD, ct);
            var sinhVien = await TaiKhoanAsync($"sv.{sv.MaSV.ToLowerInvariant()}", ct);
            var id = hoSo[sv.MaSV];

            var mocNop = r <= 1 ? mocIds.Take(1) : mocIds;
            foreach (var mocId in mocNop)
            {
                var baoCao = await _dong.ChayAsync(sinhVien, coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
                    id, mocId, new MemoryStream(PdfMau($"Báo cáo tiến độ {sv.MaSV}")), "bao-cao.pdf", "application/pdf",
                    new NopBaoCaoRequest(60m + 10m * (mocIds.IndexOf(mocId)), true), ct));
                await _dong.ChayAsync(gvhd, coSoId, sp => sp.GetRequiredService<ITienDoService>().NhanXetBaoCaoAsync(
                    baoCao.Id, new NhanXetBaoCaoRequest(8.0m, "Tiến độ đúng kế hoạch."), ct));
            }

            if (r <= 1)
            {
                continue;
            }

            await _dong.ChayAsync(sinhVien, coSoId, sp => sp.GetRequiredService<IQuyenService>().NopQuyenAsync(
                id, new MemoryStream(PdfMau($"Quyển ĐATN {sv.MaSV}")), "quyen.pdf", "application/pdf", ct: ct));
            await _dong.ChayAsync(gvhd, coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
                id, new YKienGvhdRequest(true, null, 8.0m, null), ct));

            // r = 13: GVĐD chưa đọc duyệt → vẫn DA_NOP_QUYEN sau xét bảo vệ (thiếu K3).
            if (r == 13)
            {
                continue;
            }

            if (r == 2)
            {
                // Ca sửa gấp: GVĐD yêu cầu sửa, hạn sửa trong SoNgaySuaGapToiDa của bộ môn.
                await _dong.ChayAsync(gvdd, coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
                    id, new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "Cần sửa phần kết luận.", 6.5m, clock.Today.AddDays(3)), ct));
            }
            else if (r == 5)
            {
                // GVĐD không đồng ý (lỗi bản chất) → K3 ✘ → PHAI_LAM_LAI.
                await _dong.ChayAsync(gvdd, coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
                    id, new DocDuyetRequest(KetQuaDocDuyetLoai.KhongDongY, "Phương pháp nghiên cứu không phù hợp.", null, null), ct));
            }
            else
            {
                await _dong.ChayAsync(gvdd, coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
                    id, new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đạt yêu cầu.", 8.0m, null), ct));
            }
        }
    }

    // ------------------------------------------------------------------ Bảo vệ: hội đồng, lịch, chấm điểm, chốt (qua service)

    /// <summary>
    /// Hai hội đồng mỗi cơ sở. HĐ-A chấm 6 SV (5 đạt, 1 không đạt) rồi chốt; HĐ-B chấm 1 SV và dừng trước chốt.
    /// Lịch xếp theo kịch bản (không dùng gợi ý), lưu bằng API lưu lịch. Thành viên chấm phiếu bằng tài khoản của chính họ.
    /// </summary>
    private async Task BaoVeAsync(CoSoDemo co, long dotId, long coSoId, NguoiThucHien pdt, IReadOnlyList<SVDemo> svs,
        IReadOnlyDictionary<string, long> hoSo, CancellationToken ct)
    {
        var khoaId = await db.Khoa.Where(k => k.CoSoId == coSoId && k.MaKhoa == "CT").Select(k => k.Id).SingleAsync(ct);
        var phongId = (await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IPhongBaoVeService>()
            .TaoAsync(new PhongBaoVeRequest(coSoId, $"Phòng demo {co.Ma}", 30), ct))).Id;

        var hdA = await TaoHoiDongAsync(co, coSoId, pdt, khoaId, dotId, "A", "Hội đồng demo A (chấm và chốt)", co.HoiDongA, ct);
        var hdB = await TaoHoiDongAsync(co, coSoId, pdt, khoaId, dotId, "B", "Hội đồng demo B (chấm, chưa chốt)", co.HoiDongB, ct);

        // (chỉ số SV trong danh sách demo, hội đồng, ca). HĐ-A: 6 SV; HĐ-B: 1 SV (DA_BAO_VE sau khi đủ phiếu).
        var xepLich = new (int Index, HoiDongItem Hd, byte Ca)[]
        {
            (11, hdA, 1), (12, hdA, 1), (13, hdA, 1), (14, hdA, 2), (15, hdA, 2), (17, hdA, 2), (10, hdB, 3),
        };
        var ngay = clock.Today.AddDays(7);
        var suats = xepLich.Select((x, k) => new SuatLichRequest(x.Hd.Id, hoSo[svs[x.Index].MaSV], phongId, ngay, x.Ca, k + 1)).ToList();
        // Giáo vụ xếp lịch (LichBaoVe.Xep); PĐT mở phiên và chốt điểm.
        var giaoVu = await TaiKhoanAsync($"giaovu.ct.{co.Ma.ToLowerInvariant()}", ct);
        var lich = await _dong.ChayAsync(giaoVu, coSoId, sp => sp.GetRequiredService<ILichBaoVeService>().LuuAsync(dotId,
            new LuuLichBaoVeRequest(suats), ct));
        var lichTheoSV = lich.ToDictionary(x => x.SVTrongDotId, x => x.Id);

        foreach (var (hd, cauHinh) in new[] { (hdA, co.HoiDongA), (hdB, co.HoiDongB) })
        {
            await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IMoPhienService>().MoPhienAsync(hd.Id,
                new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), ct));

            foreach (var (index, _, _) in xepLich.Where(x => x.Hd.Id == hd.Id))
            {
                var svId = hoSo[svs[index].MaSV];
                var lichId = lichTheoSV[svId];
                var khongDat = svs[index].MaSV == svs[13].MaSV;
                for (var p = 0; p < cauHinh.Count; p++)
                {
                    var member = await NguoiGiangVienAsync(cauHinh[p].MaGV, ct);
                    var diem = DiemPhieu(khongDat, p);
                    await _dong.ChayAsync(member, coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(lichId,
                        new LuuPhieuDiemRequest(diem, "Nhận xét đầy đủ về nội dung và trình bày."), ct));
                    await _dong.ChayAsync(member, coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichId, ct));
                }
            }
        }

        // HĐ-A chốt điểm: DAT/KHONG_DAT theo phiếu; HĐ-B giữ lại (chưa chốt).
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IChotDiemService>().ChotAsync(hdA.Id, ct));
    }

    /// <summary>
    /// Hồ sơ phụ: liêm chính (SV i16 có tỉ lệ trùng 40% &gt; ngưỡng → mở hồ sơ, PĐT ghi nhận), hai đơn từ đang chờ
    /// (SV i3 xin dừng học tập; SV i4 xin gia hạn), và một quyết định ở trạng thái nháp.
    /// </summary>
    private async Task HoSoPhuAsync(CoSoDemo co, long dotId, long coSoId, NguoiThucHien pdt, IReadOnlyList<SVDemo> dauDot,
        IReadOnlyDictionary<string, long> hoSo, CancellationToken ct)
    {
        var svDaoVan = dauDot[16];
        var idDaoVan = hoSo[svDaoVan.MaSV];
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IQuyenService>().NhapTayDaoVanAsync(idDaoVan,
            new NhapTayDaoVanRequest("Phần mềm quét (demo)", 40m), ct));
        var lienChinhId = await db.HoSoLiemChinh.Where(x => x.SVTrongDotId == idDaoVan).Select(x => x.Id).SingleAsync(ct);
        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().GhiNhanAsync(lienChinhId,
            new LiemChinhGhiNhanRequest("Tỉ lệ trùng 40%, đã mời sinh viên giải trình (dữ liệu demo)."), ct));

        var svTamDung = dauDot[3];
        var svGiaHan = dauDot[4];
        var sinhVienTamDung = await TaiKhoanAsync($"sv.{svTamDung.MaSV.ToLowerInvariant()}", ct);
        await _dong.ChayAsync(sinhVienTamDung, coSoId, sp => sp.GetRequiredService<ITienDoService>().TaoDonAsync(hoSo[svTamDung.MaSV],
            new DonTienDoTaoRequest(LoaiDon.XinDung, "Xin dừng học tập một học kỳ vì lý do sức khỏe (dữ liệu demo)."), ct));
        var sinhVienGiaHan = await TaiKhoanAsync($"sv.{svGiaHan.MaSV.ToLowerInvariant()}", ct);
        await _dong.ChayAsync(sinhVienGiaHan, coSoId, sp => sp.GetRequiredService<ITienDoService>().TaoDonAsync(hoSo[svGiaHan.MaSV],
            new DonTienDoTaoRequest(LoaiDon.GiaHan, "Xin gia hạn nộp quyển thêm hai tuần (dữ liệu demo)."), ct));

        await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().TaoAsync(new QuyetDinhTaoRequest(
            coSoId, $"DEMO-NHAP-{co.Ma}-01", new DateOnly(2026, 11, 16), LoaiQuyetDinh.Khac, "Trưởng phòng Đào tạo", null,
            "Quyết định nháp của bộ dữ liệu demo, chưa ban hành."), ct));
    }

    /// <summary>
    /// Bản cuối sau bảo vệ đạt: SV i14 nộp và dừng ở CHO_BAN_CUOI (chờ GVHD và Thư viện); SV i15 đi hết:
    /// GVHD xác nhận, Thư viện tiếp nhận → HOAN_TAT (T22).
    /// </summary>
    private async Task BanCuoiAsync(CoSoDemo co, long coSoId, NguoiThucHien pdt, IReadOnlyList<SVDemo> dauDot,
        IReadOnlyDictionary<string, long> hoSo, CancellationToken ct)
    {
        var thuVien = await DamBaoThuVienAsync(co, coSoId, ct);
        var dangLam = dauDot.Where(s => s.KichBan is KichBanDemo.DaGiao or KichBanDemo.DangThucHien).ToList();

        // i14: nộp bản cuối, chưa có GVHD xác nhận.
        var svCho = dauDot[14];
        var idCho = hoSo[svCho.MaSV];
        await NopBanCuoiAsync(svCho, idCho, coSoId, ct);

        // i15: nộp bản cuối → GVHD đồng ý → Thư viện tiếp nhận.
        var sv = dauDot[15];
        var id = hoSo[sv.MaSV];
        var phienBan = await NopBanCuoiAsync(sv, id, coSoId, ct);
        var gvhd = await NguoiGiangVienAsync(co.BoMon[dangLam.FindIndex(x => x.MaSV == sv.MaSV) % co.BoMon.Count].MaGVHD, ct);
        await _dong.ThucHienAsync(gvhd, coSoId, sp => sp.GetRequiredService<IQuyenService>().BanCuoiGvhdXacNhanAsync(
            phienBan, new BanCuoiXacNhanRequest(true, "Đạt yêu cầu bản cuối."), ct));
        await _dong.ChayAsync(thuVien, coSoId, sp => sp.GetRequiredService<IQuyenService>().ThuVienTiepNhanBanCuoiAsync(phienBan, ct));
    }

    private async Task<long> NopBanCuoiAsync(SVDemo sv, long svTrongDotId, long coSoId, CancellationToken ct)
    {
        var sinhVien = await TaiKhoanAsync($"sv.{sv.MaSV.ToLowerInvariant()}", ct);
        var pb = await _dong.ChayAsync(sinhVien, coSoId, sp => sp.GetRequiredService<IQuyenService>().NopBanCuoiAsync(
            svTrongDotId, new MemoryStream(PdfMau($"Bản cuối {sv.MaSV}")), "ban-cuoi.pdf", "application/pdf", ct));
        return pb.Id;
    }

    /// <summary>Thư viện tiếp nhận bản cuối của cơ sở: HN dùng «thuvien.hn» trong seed mẫu; HCM tạo «thuvien.hcm».</summary>
    private async Task<NguoiThucHien> DamBaoThuVienAsync(CoSoDemo co, long coSoId, CancellationToken ct)
    {
        var ten = $"thuvien.{co.Ma.ToLowerInvariant()}";
        if (!await db.TaiKhoan.AnyAsync(x => x.TenDangNhap == ten, ct))
        {
            var vaiTroId = await db.VaiTro.Where(v => v.MaVaiTro == "ThuVien").Select(v => v.Id).SingleAsync(ct);
            var tk = new TaiKhoan { TenDangNhap = ten, Email = $"{ten}@utc.edu.vn", LoaiTK = LoaiTaiKhoan.NoiBo, ConHoatDong = true };
            tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
            db.TaiKhoan.Add(tk);
            await db.SaveChangesAsync(ct);
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = vaiTroId, CoSoId = coSoId });
            await db.SaveChangesAsync(ct);
        }

        return await TaiKhoanAsync(ten, ct);
    }

    /// <summary>Điểm phiếu theo vị trí thành viên: chênh lệch dưới 2,0 (không cần Chủ tịch xác nhận). Đạt ~8; không đạt ~2.</summary>
    private static decimal DiemPhieu(bool khongDat, int p)
    {
        decimal[] lechDat = [0m, -0.5m, 0.5m];
        decimal[] lechKhongDat = [0m, 0.5m, -0.5m];
        return khongDat ? 2.0m + lechKhongDat[p] : 8.0m + lechDat[p];
    }

    private async Task<HoiDongItem> TaoHoiDongAsync(CoSoDemo co, long coSoId, NguoiThucHien pdt, long khoaId, long dotId,
        string nhan, string tenHD, IReadOnlyList<ThanhVienDemo> thanhVien, CancellationToken ct)
    {
        var tvRequest = new List<ThanhVienHoiDongRequest>();
        foreach (var t in thanhVien)
        {
            var gvId = await db.GiangVien.Where(x => x.MaGV == t.MaGV).Select(x => x.Id).SingleAsync(ct);
            tvRequest.Add(new ThanhVienHoiDongRequest(gvId, t.ChucDanh));
        }

        // Lãnh đạo Khoa đề xuất hội đồng (HoiDongService.TaoAsync); Phòng ĐT ghi nhận quyết định thành lập.
        var ldk = await TaiKhoanAsync($"ldk.ct.{co.Ma.ToLowerInvariant()}", ct);
        var hd = await _dong.ChayAsync(ldk, coSoId, sp => sp.GetRequiredService<IHoiDongService>().TaoAsync(dotId,
            new HoiDongTaoRequest(khoaId, $"DEMO-HD{nhan}-{co.Ma}", tenHD, HinhThucBaoVe.TrucTiep, null, tvRequest), ct));
        return await _dong.ChayAsync(pdt, coSoId, sp => sp.GetRequiredService<IHoiDongService>().GhiNhanQuyetDinhAsync(hd.Id,
            new GhiNhanQuyetDinhHoiDongRequest($"DEMO-QD-HD{nhan}-{co.Ma}", new DateOnly(2026, 11, 12), null, "Trưởng phòng Đào tạo"), ct));
    }

    /// <summary>Xét bảo vệ cả đợt (job hằng đợt): K1–K6 chuyển DA_NOP_QUYEN sang DUOC_BAO_VE / HOAN_BAO_VE / PHAI_LAM_LAI.</summary>
    /// <remarks>
    /// Không bỏ qua kết quả lô (nguyên nhân 65HN107/108 kẹt DA_NOP_QUYEN trước đây: lô báo UPM_LICH_HOC_KY_THIEU nhưng seeder
    /// bỏ qua). Chỉ chấp nhận đúng ca thiết kế: hồ sơ GVĐD chưa đọc duyệt (UPM_BAO_VE_THIEU_DOC_DUYET); lỗi khác dừng seed.
    /// </remarks>
    private async Task XetBaoVeAsync(long dotId, long coSoId, NguoiThucHien pdt, CancellationToken ct)
    {
        var ketQua = await _dong.ChayAsync(pdt, coSoId,
            sp => sp.GetRequiredService<IXetBaoVeBatchRunner>().ChayAsync(dotId, pdt.TaiKhoanId, null, ct));
        var ngoaiDuKien = ketQua.Loi.Where(l => l.Code != "UPM_BAO_VE_THIEU_DOC_DUYET").ToList();
        if (ngoaiDuKien.Count > 0)
        {
            throw new InvalidOperationException("Demo: xét bảo vệ có hồ sơ không được xét: "
                + string.Join("; ", ngoaiDuKien.Select(l => $"{l.MaSV} {l.Code}: {l.Message}")));
        }
    }

    /// <summary>PDF tối thiểu (đủ chữ ký %PDF- để qua kiểm định dạng). Dữ liệu demo, không phải tài liệu thật.</summary>
    private static byte[] PdfMau(string noiDung) =>
        System.Text.Encoding.ASCII.GetBytes($"%PDF-1.4\n% {noiDung}\n%%EOF\n");

    // ------------------------------------------------------------------ Tra cứu

    private async Task<NguoiThucHien> TaiKhoanAsync(string tenDangNhap, CancellationToken ct)
    {
        var tk = await db.TaiKhoan.Where(x => x.TenDangNhap == tenDangNhap)
            .Select(x => new { x.Id, x.TenDangNhap, x.GiangVienId, x.SinhVienId }).SingleAsync(ct);
        return new NguoiThucHien(tk.Id, tk.TenDangNhap, tk.GiangVienId, tk.SinhVienId);
    }

    /// <summary>Tài khoản đúng của GV (tên đăng nhập = mã GV), tránh tài khoản TBM cùng GiangVienId.</summary>
    private async Task<NguoiThucHien> NguoiGiangVienAsync(string maGV, CancellationToken ct) =>
        await TaiKhoanAsync(maGV.ToLowerInvariant(), ct);

    private async Task<int> QuotaAsync(string maGV, CancellationToken ct) =>
        await db.GiangVien.Where(x => x.MaGV == maGV).Select(x => x.QuotaToiDa).SingleAsync(ct);

    private async Task<(long? GiangVienId, int QuotaToiDa)> GiangVienAsync(string maGV, CancellationToken ct)
    {
        var gv = await db.GiangVien.Where(x => x.MaGV == maGV).Select(x => new { x.Id, x.QuotaToiDa }).SingleAsync(ct);
        return (gv.Id, gv.QuotaToiDa);
    }

    private async Task<long> BoMonAsync(long coSoId, string maBM, CancellationToken ct)
    {
        var khoaId = await db.Khoa.Where(k => k.CoSoId == coSoId && k.MaKhoa == "CT").Select(k => k.Id).SingleAsync(ct);
        return await db.BoMon.Where(b => b.KhoaId == khoaId && b.MaBM == maBM).Select(b => b.Id).SingleAsync(ct);
    }
}
