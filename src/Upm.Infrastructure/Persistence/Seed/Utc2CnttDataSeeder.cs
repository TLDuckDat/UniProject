using System.Globalization;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Upm.Application.Abstractions;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Infrastructure.Persistence.Seed;

/// <summary>
/// Nạp dữ liệu thực tế Bộ môn Công nghệ thông tin – Phân hiệu Trường ĐH GTVT tại TP.HCM (UTC2):
/// - Khoa Công nghệ thông tin (CNTT), Bộ môn Công nghệ thông tin (CNTT), CTĐT Cử nhân Công nghệ thông tin (7480201).
/// - Danh sách giảng viên Bộ môn CNTT từ https://dept.utc2.edu.vn/bomoncntt/about/gioi-thieu-chung.html
///   (kèm giảng viên thỉnh giảng hướng dẫn ĐATN theo thông báo phân công của Bộ môn).
/// - Danh sách 264 sinh viên K63 (81 SV), K64 (90 SV), K65 (93 SV) lớp Công nghệ thông tin và toàn bộ bảng điểm các môn học
///   từ https://gtvt2.vercel.app/.
/// - Tài khoản tương ứng cho từng sinh viên và giảng viên với mật khẩu mặc định <c>123@UTC2</c>.
/// Idempotent: có thể chạy trên CSDL trắng hoặc bổ sung vào CSDL đã có dữ liệu mẫu mà không nhân đôi.
/// </summary>
public sealed class Utc2CnttDataSeeder(
    UpmDbContext db,
    IClock clock,
    IPasswordHasher<TaiKhoan> hasher,
    ILogger<Utc2CnttDataSeeder> logger)
{
    public const string MatKhauMacDinh = "123@UTC2";
    public const string NguonDongBo = "UTC2_GTVT2";
    private const string ResourceName = "Upm.Data.utc2-cntt-seed.json";

    public async Task SeedAsync(CancellationToken ct = default)
    {
        var payload = DocDuLieuNhung();
        var now = clock.Now.UtcDateTime;
        var coSoId = ReferenceData.CoSoHcmId;

        await DamBaoLichHocKyAsync(coSoId, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // 1. Khoa CNTT, Bộ môn CNTT, CTĐT 7480201
        var khoaCntt = await db.Khoa.SingleOrDefaultAsync(k => k.CoSoId == coSoId && k.MaKhoa == "CNTT", ct);
        if (khoaCntt is null)
        {
            khoaCntt = new Khoa
            {
                CoSoId = coSoId,
                MaKhoa = "CNTT",
                TenKhoa = "Khoa Công nghệ thông tin",
                KhoiNganh = KhoiNganh.KyThuat,
            };
            db.Khoa.Add(khoaCntt);
            await db.SaveChangesAsync(ct);
        }

        var bmCntt = await db.BoMon.SingleOrDefaultAsync(b => b.KhoaId == khoaCntt.Id && b.MaBM == "CNTT", ct);
        if (bmCntt is null)
        {
            bmCntt = new BoMon
            {
                KhoaId = khoaCntt.Id,
                MaBM = "CNTT",
                TenBM = "Bộ môn Công nghệ thông tin",
            };
            db.BoMon.Add(bmCntt);
            await db.SaveChangesAsync(ct);
        }

        var ctdtCntt = await db.ChuongTrinhDaoTao.SingleOrDefaultAsync(c => c.KhoaId == khoaCntt.Id && c.MaCTDT == "7480201", ct);
        if (ctdtCntt is null)
        {
            ctdtCntt = new ChuongTrinhDaoTao
            {
                KhoaId = khoaCntt.Id,
                MaCTDT = "7480201",
                TenCTDT = "Cử nhân Công nghệ thông tin",
                Nganh = "Công nghệ thông tin",
                He = HeDaoTao.CuNhan,
                ChuongTrinh = LoaiChuongTrinh.DaiTra,
                TongTCYeuCau = 138,
                TCDATN = 10,
                TCTTTN = 3,
                CoHocPhanThayThe = false,
            };
            db.ChuongTrinhDaoTao.Add(ctdtCntt);
            await db.SaveChangesAsync(ct);
        }

        // Tham số Bộ môn CNTT & Đạo văn Khoa CNTT
        foreach (var ruleSetId in new[] { ReferenceData.RuleSetUtc2021Id, ReferenceData.RuleSetUtc2026Id })
        {
            if (!await db.ThamSoBoMon.AnyAsync(t => t.BoMonId == bmCntt.Id && t.RuleSetId == ruleSetId, ct))
            {
                db.ThamSoBoMon.Add(new ThamSoBoMon
                {
                    BoMonId = bmCntt.Id,
                    RuleSetId = ruleSetId,
                    TachDiemKhac = false,
                    SoNgaySuaGapToiDa = 3,
                    DungHanKhiNghiTamThoi = true,
                });
            }
        }
        if (!await db.ThamSoDaoVan.AnyAsync(t => t.KhoaId == khoaCntt.Id && t.ChuongTrinh == LoaiChuongTrinh.DaiTra, ct))
        {
            db.ThamSoDaoVan.Add(new ThamSoDaoVan
            {
                KhoaId = khoaCntt.Id,
                ChuongTrinh = LoaiChuongTrinh.DaiTra,
                Bat = true,
                NguongPhanTram = 25.0m,
            });
        }
        await db.SaveChangesAsync(ct);

        // 2. Học phần & CTDTHocPhan
        var hocPhanTheoMa = await db.HocPhan.ToDictionaryAsync(h => h.MaHP, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var hpDto in payload.HocPhan)
        {
            if (!hocPhanTheoMa.TryGetValue(hpDto.MaHP, out var hp))
            {
                hp = new HocPhan
                {
                    MaHP = hpDto.MaHP,
                    TenHP = hpDto.TenHP,
                    SoTC = hpDto.SoTC,
                    LoaiHP = Enum.Parse<LoaiHocPhan>(hpDto.LoaiHP, ignoreCase: true),
                    TinhDiem = hpDto.TinhDiem,
                };
                db.HocPhan.Add(hp);
                hocPhanTheoMa[hp.MaHP] = hp;
            }
            else
            {
                hp.TenHP = hpDto.TenHP;
                hp.SoTC = hpDto.SoTC;
                hp.LoaiHP = Enum.Parse<LoaiHocPhan>(hpDto.LoaiHP, ignoreCase: true);
                hp.TinhDiem = hpDto.TinhDiem;
            }
        }
        await db.SaveChangesAsync(ct);

        var daGanCtdt = (await db.CTDTHocPhan.Where(x => x.CTDTId == ctdtCntt.Id).Select(x => x.HocPhanId).ToListAsync(ct)).ToHashSet();
        foreach (var hpDto in payload.HocPhan.Where(x => x.GanCTDT))
        {
            var hp = hocPhanTheoMa[hpDto.MaHP];
            if (!daGanCtdt.Contains(hp.Id))
            {
                db.CTDTHocPhan.Add(new CTDTHocPhan
                {
                    CTDTId = ctdtCntt.Id,
                    HocPhanId = hp.Id,
                    HocKyKeHoach = hpDto.HocKyKeHoach,
                    LaHPThayTheDATN = false,
                });
                daGanCtdt.Add(hp.Id);
            }
        }
        await db.SaveChangesAsync(ct);

        // 3. Vai trò & hash mật khẩu dùng chung cho nhanh (264 SV + 14 GV + tài khoản quản lý)
        var vaiTro = await db.VaiTro.ToDictionaryAsync(v => v.MaVaiTro, v => v.Id, ct);
        var mauTk = new TaiKhoan { TenDangNhap = "seed" };
        var matKhauHashChung = hasher.HashPassword(mauTk, MatKhauMacDinh);

        // Tài khoản quản trị / PĐT / LĐK / Giáo vụ / Thư viện nếu chưa có
        await DamBaoTaiKhoanNoiBoAsync("admin", "QuanTri", null, null, null, matKhauHashChung, vaiTro, ct);
        await DamBaoTaiKhoanNoiBoAsync("pdt", "PhongDaoTao", coSoId, null, null, matKhauHashChung, vaiTro, ct);
        await DamBaoTaiKhoanNoiBoAsync("ldk.cntt", "LanhDaoKhoa", null, khoaCntt.Id, null, matKhauHashChung, vaiTro, ct);
        await DamBaoTaiKhoanNoiBoAsync("giaovu.cntt", "GiaoVu", null, khoaCntt.Id, null, matKhauHashChung, vaiTro, ct);
        await DamBaoTaiKhoanNoiBoAsync("thuvien", "ThuVien", coSoId, null, null, matKhauHashChung, vaiTro, ct);

        // 4. Giảng viên Bộ môn CNTT UTC2 (https://dept.utc2.edu.vn/bomoncntt/about/gioi-thieu-chung.html)
        var gvTheoMa = await db.GiangVien.ToDictionaryAsync(g => g.MaGV, StringComparer.OrdinalIgnoreCase, ct);
        foreach (var gvDto in payload.GiangVien)
        {
            var maGv = gvDto.MaGV;
            // Nếu đã có GV001..GV006 từ seed mẫu của khoa khác thì dùng mã CNTT riêng hoặc cập nhật nếu cùng BM
            if (gvTheoMa.TryGetValue(maGv, out var existingGv) && existingGv.BoMonId != bmCntt.Id)
            {
                maGv = $"CNTT-{gvDto.MaGV}";
            }

            if (!gvTheoMa.TryGetValue(maGv, out var gv))
            {
                gv = new GiangVien
                {
                    MaGV = maGv,
                    HoTen = gvDto.HoTen,
                    HocHam = gvDto.HocHam,
                    HocVi = gvDto.HocVi,
                    LoaiGV = Enum.Parse<LoaiGiangVien>(gvDto.LoaiGV, ignoreCase: true),
                    QuotaToiDa = gvDto.Quota,
                    BoMonId = bmCntt.Id,
                    CoSoId = coSoId,
                    Email = gvDto.Email,
                    ConHoatDong = true,
                };
                db.GiangVien.Add(gv);
                await db.SaveChangesAsync(ct);
                gvTheoMa[maGv] = gv;
            }
            else
            {
                gv.HoTen = gvDto.HoTen;
                gv.HocHam = gvDto.HocHam;
                gv.HocVi = gvDto.HocVi;
                gv.LoaiGV = Enum.Parse<LoaiGiangVien>(gvDto.LoaiGV, ignoreCase: true);
                gv.QuotaToiDa = gvDto.Quota;
                gv.Email = gvDto.Email;
                gv.ConHoatDong = true;
                await db.SaveChangesAsync(ct);
            }

            // Tạo tài khoản giảng viên (vd: ttdung, tpnha, ptmien, nvthai, ntduong, tqhbang, tqkhanh, ttmanh, tdanh...)
            await DamBaoTaiKhoanGiangVienAsync(gvDto.TenDangNhap, gv, khoaCntt.Id, bmCntt.Id, gvDto.LaTruongBM, matKhauHashChung, vaiTro, ct);
        }

        // 5. Sinh viên K63, K64, K65 Công nghệ thông tin + Tiến độ + Bảng điểm + Tài khoản (mật khẩu 123@UTC2)
        var svTheoMa = await db.SinhVien.ToDictionaryAsync(s => s.MaSV, StringComparer.OrdinalIgnoreCase, ct);
        var tkTheoTen = await db.TaiKhoan.ToDictionaryAsync(t => t.TenDangNhap, StringComparer.OrdinalIgnoreCase, ct);
        var tienDoSvIds = (await db.ThongTinTienDoSV.Select(t => t.SinhVienId).ToListAsync(ct)).ToHashSet();
        var svDaCoDiem = (await db.BangDiem.Select(b => b.SinhVienId).Distinct().ToListAsync(ct)).ToHashSet();

        var svMoi = new List<(SinhVien Sv, Utc2SinhVienSeed Dto)>();
        for (var idx = 0; idx < payload.SinhVien.Count; idx++)
        {
            var sDto = payload.SinhVien[idx];
            if (!svTheoMa.TryGetValue(sDto.MaSV, out var sv))
            {
                var namNhapHoc = 1959 + sDto.KhoaHoc; // K63 -> 2022, K64 -> 2023, K65 -> 2024
                sv = new SinhVien
                {
                    MaSV = sDto.MaSV,
                    HoTen = sDto.HoTen,
                    NgaySinh = new DateOnly(1941 + sDto.KhoaHoc, 1 + (idx % 12), 1 + (idx % 28)),
                    KhoaHoc = sDto.KhoaHoc,
                    CTDTId = ctdtCntt.Id,
                    CoSoId = coSoId,
                    TrangThaiHocTap = TrangThaiHocTap.DangHoc,
                    NgayNhapHoc = new DateOnly(namNhapHoc, 9, 1),
                    Email = $"{sDto.MaSV}@sv.utc2.edu.vn",
                    NguonDongBo = NguonDongBo,
                    DongBoLuc = now,
                };
                db.SinhVien.Add(sv);
                svTheoMa[sv.MaSV] = sv;
            }
            svMoi.Add((sv, sDto));
        }
        await db.SaveChangesAsync(ct);

        var taiKhoanSvMoi = new List<TaiKhoan>();
        foreach (var (sv, sDto) in svMoi)
        {
            var namNhapHoc = 1959 + sDto.KhoaHoc;
            var kyCuoi = $"{namNhapHoc + 3}.2"; // Cử nhân 4 năm (8 học kỳ): K63 -> 2025.2, K64 -> 2026.2, K65 -> 2027.2
            if (!tienDoSvIds.Contains(sv.Id))
            {
                db.ThongTinTienDoSV.Add(new ThongTinTienDoSV
                {
                    SinhVienId = sv.Id,
                    KyCuoiKeHoach = kyCuoi,
                    HanToiDa = new DateOnly(namNhapHoc + 8, 8, 31),
                    DungTienDo = true,
                    ChungChiGDQP = true,
                    ChungChiGDTC = true,
                    ChungChiNgoaiNgu = true,
                    NguonDongBo = NguonDongBo,
                    DongBoLuc = now,
                });
                tienDoSvIds.Add(sv.Id);
            }

            if (!svDaCoDiem.Contains(sv.Id) && sDto.Diem.Count > 0)
            {
                foreach (var d in sDto.Diem)
                {
                    var hp = hocPhanTheoMa[d.MaHP];
                    var diem10 = decimal.Parse(d.Diem10, CultureInfo.InvariantCulture);
                    var diem4 = decimal.Parse(d.Diem4, CultureInfo.InvariantCulture);
                    var (chu, _) = ThangDiem.Quy(diem10);
                    var trangThai = diem10 >= 4.0m ? TrangThaiDiem.Dat : TrangThaiDiem.Rot;
                    db.BangDiem.Add(new BangDiem
                    {
                        SinhVienId = sv.Id,
                        HocPhanId = hp.Id,
                        HocKy = d.HocKy,
                        LanHoc = 1,
                        Diem10 = diem10,
                        DiemChu = chu,
                        Diem4 = diem4,
                        TrangThaiDiem = trangThai,
                        NguonDongBo = NguonDongBo,
                        DongBoLuc = now,
                    });
                }
                svDaCoDiem.Add(sv.Id);
            }

            // Tạo tài khoản bằng MSSV (vd: 6551071021) với mật khẩu mặc định 123@UTC2
            if (!tkTheoTen.ContainsKey(sv.MaSV))
            {
                var tk = new TaiKhoan
                {
                    TenDangNhap = sv.MaSV,
                    Email = sv.Email,
                    SinhVienId = sv.Id,
                    LoaiTK = LoaiTaiKhoan.SV,
                    ConHoatDong = true,
                    MatKhauHash = matKhauHashChung,
                };
                db.TaiKhoan.Add(tk);
                tkTheoTen[tk.TenDangNhap] = tk;
                taiKhoanSvMoi.Add(tk);
            }
        }
        await db.SaveChangesAsync(ct);

        var vaiTroSvId = vaiTro["SinhVien"];
        foreach (var tk in taiKhoanSvMoi)
        {
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro
            {
                TaiKhoanId = tk.Id,
                VaiTroId = vaiTroSvId,
                CoSoId = coSoId,
            });
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        logger.LogInformation(
            "Đã nạp dữ liệu Bộ môn CNTT UTC2: {SoGV} giảng viên, {SoSV} sinh viên K63-K64-K65, mật khẩu mặc định {MatKhau}.",
            payload.GiangVien.Count, payload.SinhVien.Count, MatKhauMacDinh);
    }

    private async Task DamBaoLichHocKyAsync(long coSoId, CancellationToken ct)
    {
        for (var nam = 2022; nam <= 2028; nam++)
        {
            var namHoc = $"{nam}-{nam + 1}";
            for (byte hk = 1; hk <= 3; hk++)
            {
                if (await db.LichHocKy.AnyAsync(x => x.CoSoId == coSoId && x.NamHoc == namHoc && x.HocKy == hk, ct))
                {
                    continue;
                }

                var (bd, kt) = hk switch
                {
                    1 => (new DateOnly(nam, 9, 1), new DateOnly(nam + 1, 1, 31)),
                    2 => (new DateOnly(nam + 1, 2, 1), new DateOnly(nam + 1, 6, 30)),
                    _ => (new DateOnly(nam + 1, 7, 1), new DateOnly(nam + 1, 8, 31)),
                };
                db.LichHocKy.Add(new LichHocKy
                {
                    CoSoId = coSoId,
                    NamHoc = namHoc,
                    HocKy = hk,
                    NgayBatDau = bd,
                    NgayKetThuc = kt,
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task DamBaoTaiKhoanNoiBoAsync(
        string tenDangNhap,
        string maVaiTro,
        long? coSoId,
        long? khoaId,
        long? boMonId,
        string matKhauHash,
        IReadOnlyDictionary<string, long> vaiTro,
        CancellationToken ct)
    {
        if (await db.TaiKhoan.AnyAsync(t => t.TenDangNhap == tenDangNhap, ct))
        {
            return;
        }

        var tk = new TaiKhoan
        {
            TenDangNhap = tenDangNhap,
            Email = $"{tenDangNhap}@utc2.edu.vn",
            LoaiTK = LoaiTaiKhoan.NoiBo,
            ConHoatDong = true,
            MatKhauHash = matKhauHash,
        };
        db.TaiKhoan.Add(tk);
        await db.SaveChangesAsync(ct);

        db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro
        {
            TaiKhoanId = tk.Id,
            VaiTroId = vaiTro[maVaiTro],
            CoSoId = coSoId,
            KhoaId = khoaId,
            BoMonId = boMonId,
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task DamBaoTaiKhoanGiangVienAsync(
        string tenDangNhap,
        GiangVien gv,
        long khoaId,
        long boMonId,
        bool laTruongBm,
        string matKhauHash,
        IReadOnlyDictionary<string, long> vaiTro,
        CancellationToken ct)
    {
        if (await db.TaiKhoan.AnyAsync(t => t.TenDangNhap == tenDangNhap, ct))
        {
            return;
        }

        var tk = new TaiKhoan
        {
            TenDangNhap = tenDangNhap,
            Email = gv.Email ?? $"{tenDangNhap}@utc2.edu.vn",
            GiangVienId = gv.Id,
            LoaiTK = LoaiTaiKhoan.GV,
            ConHoatDong = true,
            MatKhauHash = matKhauHash,
        };
        db.TaiKhoan.Add(tk);
        await db.SaveChangesAsync(ct);

        db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro
        {
            TaiKhoanId = tk.Id,
            VaiTroId = vaiTro["GiangVien"],
            KhoaId = khoaId,
        });
        if (laTruongBm)
        {
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro
            {
                TaiKhoanId = tk.Id,
                VaiTroId = vaiTro["TruongBoMon"],
                BoMonId = boMonId,
            });
        }
        await db.SaveChangesAsync(ct);
    }

    private static Utc2CnttSeedPayload DocDuLieuNhung()
    {
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Không tìm thấy tài nguyên nhúng '{ResourceName}'.");
        return JsonSerializer.Deserialize<Utc2CnttSeedPayload>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        }) ?? throw new InvalidOperationException("Dữ liệu seed CNTT UTC2 rỗng.");
    }
}

internal sealed record Utc2CnttSeedPayload(
    IReadOnlyList<Utc2HocPhanSeed> HocPhan,
    IReadOnlyList<Utc2GiangVienSeed> GiangVien,
    IReadOnlyList<Utc2SinhVienSeed> SinhVien);

internal sealed record Utc2HocPhanSeed(
    string MaHP,
    string TenHP,
    int SoTC,
    string LoaiHP,
    bool TinhDiem,
    int HocKyKeHoach,
    bool GanCTDT);

internal sealed record Utc2GiangVienSeed(
    string MaGV,
    string TenDangNhap,
    string HoTen,
    string? HocHam,
    string? HocVi,
    string LoaiGV,
    int Quota,
    string? Email,
    bool LaTruongBM,
    string? ChucVu);

internal sealed record Utc2SinhVienSeed(
    string MaSV,
    string HoTen,
    int KhoaHoc,
    string TenLop,
    IReadOnlyList<Utc2DiemSeed> Diem);

internal sealed record Utc2DiemSeed(
    string MaHP,
    string HocKy,
    string Diem10,
    string Diem4);
