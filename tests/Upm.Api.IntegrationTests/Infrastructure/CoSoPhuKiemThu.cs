using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Persistence.Seed;

namespace Upm.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Cơ sở PHỤ – CHỈ trong test. Sản phẩm chỉ còn một cơ sở (TP.HCM, bỏ phân chia HN/HCM 24/11/2026) nhưng cơ chế cách ly
/// theo <c>CoSoId</c> (ScopeFilter, CLAUDE.md §5.7–5.8) vẫn còn trong code, nên test vẫn kiểm «người cơ sở khác bị chặn»
/// bằng cơ sở này: khoa CT + bộ môn CAU, GV <see cref="MaGV"/>, lịch học kỳ 2024–2028 và các tài khoản:
/// <c>pdt.phu</c> (PĐT cơ sở phụ), <c>tbm.cau.phu</c> (Trưởng BM CAU cơ sở phụ), <c>gvp01</c> (GV khoa CT cơ sở phụ),
/// <c>pdt.2coso</c> (PĐT cả hai cơ sở).
/// </summary>
public static class CoSoPhuKiemThu
{
    public const string MaCoSo = "PHU";
    public const string MaGV = "GVP01";

    public static async Task<long> IdAsync(UpmApiFactory factory, CancellationToken ct)
    {
        await factory.SeedAsync(ct);
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().CoSo.Where(x => x.MaCoSo == MaCoSo).Select(x => x.Id).SingleAsync(ct);
    }

    internal static async Task SeedAsync(IServiceProvider services, CancellationToken ct)
    {
        var db = services.GetRequiredService<UpmDbContext>();
        if (await db.CoSo.AnyAsync(x => x.MaCoSo == MaCoSo, ct)) return;
        var hasher = services.GetRequiredService<IPasswordHasher<TaiKhoan>>();

        var coSo = new CoSo { MaCoSo = MaCoSo, TenCoSo = "Cơ sở phụ (chỉ dùng trong test cách ly cơ sở)", ConHoatDong = true };
        db.CoSo.Add(coSo);
        await db.SaveChangesAsync(ct);
        var khoa = new Khoa { CoSoId = coSo.Id, MaKhoa = "CT", TenKhoa = "Khoa Công trình (cơ sở phụ)", KhoiNganh = KhoiNganh.KyThuat };
        db.Khoa.Add(khoa);
        await db.SaveChangesAsync(ct);
        var boMon = new BoMon { KhoaId = khoa.Id, MaBM = "CAU", TenBM = "Bộ môn Cầu hầm (cơ sở phụ)" };
        db.BoMon.Add(boMon);
        await db.SaveChangesAsync(ct);
        var gv = new GiangVien
        {
            MaGV = MaGV, HoTen = "TS Giảng viên cơ sở phụ", LoaiGV = LoaiGiangVien.CoHuu, QuotaToiDa = 8, BoMonId = boMon.Id,
            CoSoId = coSo.Id, Email = "gvp01@utc.edu.vn", ConHoatDong = true,
        };
        db.GiangVien.Add(gv);
        for (var nam = 2024; nam <= 2028; nam++)
        {
            var namHoc = $"{nam}-{nam + 1}";
            db.LichHocKy.AddRange(
                new LichHocKy { CoSoId = coSo.Id, NamHoc = namHoc, HocKy = 1, NgayBatDau = new DateOnly(nam, 9, 1), NgayKetThuc = new DateOnly(nam + 1, 1, 31) },
                new LichHocKy { CoSoId = coSo.Id, NamHoc = namHoc, HocKy = 2, NgayBatDau = new DateOnly(nam + 1, 2, 1), NgayKetThuc = new DateOnly(nam + 1, 6, 30) },
                new LichHocKy { CoSoId = coSo.Id, NamHoc = namHoc, HocKy = 3, NgayBatDau = new DateOnly(nam + 1, 7, 1), NgayKetThuc = new DateOnly(nam + 1, 8, 31) });
        }
        await db.SaveChangesAsync(ct);

        var vaiTro = await db.VaiTro.ToDictionaryAsync(v => v.MaVaiTro, v => v.Id, ct);
        async Task TaoAsync(string ten, string maVaiTro, params TaiKhoanVaiTro[] phamVi)
        {
            var laGv = ten == "gvp01";
            var tk = new TaiKhoan { TenDangNhap = ten, Email = $"{ten}@utc.edu.vn", LoaiTK = laGv ? LoaiTaiKhoan.GV : LoaiTaiKhoan.NoiBo, GiangVienId = laGv ? gv.Id : null, ConHoatDong = true };
            tk.MatKhauHash = hasher.HashPassword(tk, DevDataSeeder.MatKhauDev);
            db.TaiKhoan.Add(tk);
            await db.SaveChangesAsync(ct);
            foreach (var pv in phamVi)
            {
                pv.TaiKhoanId = tk.Id;
                pv.VaiTroId = vaiTro[maVaiTro];
                db.TaiKhoanVaiTro.Add(pv);
            }
            await db.SaveChangesAsync(ct);
        }

        await TaoAsync("pdt.phu", "PhongDaoTao", new TaiKhoanVaiTro { CoSoId = coSo.Id });
        await TaoAsync("tbm.cau.phu", "TruongBoMon", new TaiKhoanVaiTro { BoMonId = boMon.Id });
        await TaoAsync("gvp01", "GiangVien", new TaiKhoanVaiTro { KhoaId = khoa.Id });
        await TaoAsync("pdt.2coso", "PhongDaoTao", new TaiKhoanVaiTro { CoSoId = 2 } /* HCM */, new TaiKhoanVaiTro { CoSoId = coSo.Id });
    }
}
