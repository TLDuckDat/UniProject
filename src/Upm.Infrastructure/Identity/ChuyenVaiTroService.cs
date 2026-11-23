using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Upm.Application.Abstractions;
using Upm.Application.XacThuc;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Identity;

/// <summary>Chuyển vai trò cho Quản trị kiểm thử chức năng (xem <see cref="IChuyenVaiTroService"/>).</summary>
public sealed class ChuyenVaiTroService(
    UpmDbContext db,
    TokenService tokens,
    IXacThucService xacThuc,
    ICurrentUser currentUser,
    IClock clock,
    IConfiguration configuration,
    ILogger<ChuyenVaiTroService> logger) : IChuyenVaiTroService
{
    public const string LoaiDoiTuongAudit = "ChuyenVaiTro";
    private const int SoUngVienToiDa = 50;

    public bool DuocBat => configuration.GetValue("QuanTri:ChoPhepChuyenVaiTro", false);

    public async Task<IReadOnlyList<ChuyenVaiTroUngVienItem>> UngVienAsync(string? maVaiTro, string? q, CancellationToken ct = default)
    {
        KiemBat();
        var tuKhoa = q?.Trim();
        var query = db.TaiKhoan.AsNoTracking()
            .Where(t => t.ConHoatDong && t.Id != currentUser.TaiKhoanId)
            .Where(t => !db.TaiKhoanVaiTro.Any(v => v.TaiKhoanId == t.Id && v.VaiTro.MaVaiTro == VaiTroMa.QuanTri));
        if (!string.IsNullOrEmpty(maVaiTro))
            query = query.Where(t => db.TaiKhoanVaiTro.Any(v => v.TaiKhoanId == t.Id && v.VaiTro.MaVaiTro == maVaiTro));
        if (!string.IsNullOrEmpty(tuKhoa))
            query = query.Where(t => t.TenDangNhap.Contains(tuKhoa)
                || (t.GiangVien != null && t.GiangVien.HoTen.Contains(tuKhoa))
                || (t.SinhVien != null && t.SinhVien.HoTen.Contains(tuKhoa)));
        var ids = await query.OrderBy(t => t.TenDangNhap).Select(t => t.Id).Take(SoUngVienToiDa).ToListAsync(ct);

        var ketQua = new List<ChuyenVaiTroUngVienItem>(ids.Count);
        foreach (var id in ids)
        {
            var nd = await xacThuc.ThongTinAsync(id, ct);
            ketQua.Add(new ChuyenVaiTroUngVienItem(nd.Id, nd.TenDangNhap, nd.HoTen, nd.VaiTro));
        }
        return ketQua;
    }

    public async Task<TokenResponse> BatDauAsync(long taiKhoanId, bool dangDongVai, CancellationToken ct = default)
    {
        KiemBat();
        if (dangDongVai)
            throw new DomainException("UPM_CHUYEN_VAI_TRO_LONG", "Đang đóng vai một tài khoản khác: quay về Quản trị trước khi chuyển tiếp.");
        if (currentUser.TaiKhoanId is not { } quanTriId)
            throw new DomainException("UPM_PERMISSION_DENIED", "Cần đăng nhập bằng tài khoản Quản trị.");
        if (taiKhoanId == quanTriId)
            throw new DomainException("UPM_CHUYEN_VAI_TRO_CHINH_MINH", "Không đóng vai chính tài khoản đang dùng.");

        var dich = await db.TaiKhoan.SingleOrDefaultAsync(t => t.Id == taiKhoanId, ct)
            ?? throw new DomainException("UPM_TAI_KHOAN_NOT_FOUND", "Không tìm thấy tài khoản.");
        if (!dich.ConHoatDong)
            throw new DomainException("UPM_CHUYEN_VAI_TRO_TAI_KHOAN_KHOA", "Tài khoản đang bị khóa, không đóng vai được.");
        if (await db.TaiKhoanVaiTro.AnyAsync(v => v.TaiKhoanId == taiKhoanId && v.VaiTro.MaVaiTro == VaiTroMa.QuanTri, ct))
            throw new DomainException("UPM_CHUYEN_VAI_TRO_QUAN_TRI", "Không đóng vai một tài khoản Quản trị khác.");

        var (access, hetHan) = tokens.TaoAccessToken(dich, chuyenTuTaiKhoanId: quanTriId);
        var nguoiDung = await xacThuc.ThongTinAsync(dich.Id, ct);
        await GhiAuditAsync(quanTriId, dich.Id, "BatDau", dich.TenDangNhap, ct);
        logger.LogWarning("Quản trị {QuanTriId} bắt đầu đóng vai tài khoản {TaiKhoanId} ({TenDangNhap})", quanTriId, dich.Id, dich.TenDangNhap);
        return new TokenResponse(access, hetHan, nguoiDung);
    }

    public async Task KetThucAsync(long? chuyenTuTaiKhoanId, CancellationToken ct = default)
    {
        if (chuyenTuTaiKhoanId is not { } quanTriId || currentUser.TaiKhoanId is not { } dichId) return;
        var ten = await db.TaiKhoan.Where(t => t.Id == dichId).Select(t => t.TenDangNhap).FirstOrDefaultAsync(ct);
        await GhiAuditAsync(quanTriId, dichId, "KetThuc", ten, ct);
        logger.LogWarning("Quản trị {QuanTriId} kết thúc đóng vai tài khoản {TaiKhoanId}", quanTriId, dichId);
    }

    private void KiemBat()
    {
        if (!DuocBat)
            throw new DomainException("UPM_CHUYEN_VAI_TRO_TAT",
                "Chức năng chuyển vai trò đang tắt (QuanTri:ChoPhepChuyenVaiTro). Chỉ bật ở môi trường kiểm thử.");
    }

    private async Task GhiAuditAsync(long quanTriId, long dichId, string suKien, string? tenDangNhapDich, CancellationToken ct)
    {
        db.AuditLog.Add(new AuditLog
        {
            ThoiDiem = clock.Now.UtcDateTime,
            NguoiDungId = quanTriId,
            LoaiDoiTuong = LoaiDoiTuongAudit,
            DoiTuongId = dichId,
            HanhDong = suKien == "BatDau" ? HanhDongAudit.Insert : HanhDongAudit.Delete,
            GiaTriMoi = JsonSerializer.Serialize(new { suKien, quanTriId, taiKhoanDichId = dichId, tenDangNhapDich }),
            IpAddress = currentUser.IpAddress,
        });
        await db.SaveChangesAsync(ct);
    }
}
