using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.Infrastructure;

/// <summary>Tạo SV kiểm thử từ một SV mẫu trong seed (cùng CTĐT, cùng tiến độ); học phần trong danh sách truot → Rớt.</summary>
public static class SinhVienMau
{
    /// <summary>Tên đăng nhập của tài khoản SV kiểm thử gắn với SinhVienId (tạo cùng SV bởi TaoAsync).</summary>
    public static async Task<string> TenDangNhapAsync(UpmApiFactory factory, long sinhVienId, CancellationToken ct)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().TaiKhoan.AsNoTracking()
            .Where(x => x.SinhVienId == sinhVienId).Select(x => x.TenDangNhap).SingleAsync(ct);
    }

    public static async Task<long> TaoAsync(UpmApiFactory factory, string maMau, IReadOnlyCollection<string> truot, CancellationToken ct,
        int? khoaHoc = null)
    {
await factory.SeedAsync(ct);
        await using var scope = factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<UpmDbContext>();
        var mau = await db.SinhVien.AsNoTracking().SingleAsync(x => x.MaSV == maMau, ct);
        var sv = new SinhVien
        {
            MaSV = $"T7{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
            HoTen = "Sinh viên kiểm thử UC-1",
            NgaySinh = mau.NgaySinh,
            KhoaHoc = khoaHoc ?? mau.KhoaHoc,
            CTDTId = mau.CTDTId,
            CoSoId = mau.CoSoId,
            TrangThaiHocTap = TrangThaiHocTap.DangHoc,
            NgayNhapHoc = mau.NgayNhapHoc,
        };
        db.SinhVien.Add(sv);
        await db.SaveChangesAsync(ct);
        var tienDo = await db.ThongTinTienDoSV.AsNoTracking().SingleAsync(x => x.SinhVienId == mau.Id, ct);
        db.ThongTinTienDoSV.Add(new ThongTinTienDoSV
        {
            SinhVienId = sv.Id,
            KyCuoiKeHoach = tienDo.KyCuoiKeHoach,
            HanToiDa = tienDo.HanToiDa,
            DungTienDo = tienDo.DungTienDo,
            DongBoLuc = tienDo.DongBoLuc,
        });
        var hpTruot = await db.HocPhan.Where(x => truot.Contains(x.MaHP)).Select(x => x.Id).ToListAsync(ct);
        foreach (var d in await db.BangDiem.AsNoTracking().Where(x => x.SinhVienId == mau.Id).ToListAsync(ct))
        {
            var rot = hpTruot.Contains(d.HocPhanId);
            db.BangDiem.Add(new BangDiem
            {
                SinhVienId = sv.Id,
                HocPhanId = d.HocPhanId,
                HocKy = d.HocKy,
                LanHoc = d.LanHoc,
                Diem10 = rot ? 3.0m : d.Diem10,
                DiemChu = rot ? "F" : d.DiemChu,
                Diem4 = rot ? 0m : d.Diem4,
                TrangThaiDiem = rot ? TrangThaiDiem.Rot : d.TrangThaiDiem,
                NguonDongBo = "TEST",
                DongBoLuc = d.DongBoLuc,
            });
        }
        await db.SaveChangesAsync(ct);

        // Tài khoản đăng nhập của SV kiểm thử: cùng mật khẩu và vai trò với SV mẫu (để nộp quyển đúng chủ hồ sơ).
        // SV mẫu không có tài khoản (vd 6451029017) → SV kiểm thử cũng không có (chỉ dùng cho xét, không đăng nhập).
        var taiKhoanMau = await db.TaiKhoan.AsNoTracking().SingleOrDefaultAsync(x => x.SinhVienId == mau.Id, ct);
        if (taiKhoanMau is null) return sv.Id;
        var tkSv = new TaiKhoan
        {
            TenDangNhap = $"svkt{Guid.NewGuid():N}"[..14],
            SinhVienId = sv.Id,
            LoaiTK = LoaiTaiKhoan.SV,
            ConHoatDong = true,
            MatKhauHash = taiKhoanMau.MatKhauHash,
        };
        db.TaiKhoan.Add(tkSv);
        await db.SaveChangesAsync(ct);
        foreach (var vt in await db.TaiKhoanVaiTro.AsNoTracking().Where(x => x.TaiKhoanId == taiKhoanMau.Id).ToListAsync(ct))
        {
            db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro
            {
                TaiKhoanId = tkSv.Id, VaiTroId = vt.VaiTroId, CoSoId = vt.CoSoId, KhoaId = vt.KhoaId, BoMonId = vt.BoMonId,
            });
        }
        await db.SaveChangesAsync(ct);
        return sv.Id;
    }
}
