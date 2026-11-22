using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.PhanQuyen;
using Upm.Application.TotNghiep;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.TotNghiep;

/// <summary>
/// Làm lại ĐATN (Phần 13.3): từ PHAI_LAM_LAI hoặc KHONG_DU_DK, SV chính chủ đăng ký ở đợt đang mở CÙNG CƠ SỞ với hồ sơ cũ;
/// hồ sơ mới có LanLamLai + 1 và HoSoTruocId trỏ về hồ sơ cũ. G04: không quá thời gian học tối đa (ThongTinTienDoSV.HanToiDa).
/// </summary>
public sealed class LamLaiService(UpmDbContext db, ICurrentUser currentUser, IClock clock, IQuyenHienTai quyen) : ILamLaiService
{
    private static readonly TrangThaiSVTrongDot[] CoTheLamLai = [TrangThaiSVTrongDot.PHAI_LAM_LAI, TrangThaiSVTrongDot.KHONG_DU_DK];

    public async Task<long> DangKyAsync(long svTrongDotCuId, DangKyLamLaiRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var cu = await db.SVTrongDot.SingleOrDefaultAsync(x => x.Id == svTrongDotCuId, ct)
            ?? throw Loi("UPM_HO_SO_KHONG_TON_TAI", "Không tìm thấy hồ sơ ĐATN.");
        if (currentUser.SinhVienId != cu.SinhVienId) throw Loi("UPM_PERMISSION_DENIED", "Chỉ sinh viên chính chủ đăng ký làm lại.");
        if (!CoTheLamLai.Contains(cu.TrangThai))
            throw Loi("UPM_LAM_LAI_TRANG_THAI_KHONG_HOP_LE", "Chỉ làm lại từ trạng thái PHAI_LAM_LAI hoặc KHONG_DU_DK.");
        if (cu.DotId == r.DotId) throw Loi("UPM_LAM_LAI_CUNG_DOT", "Phải đăng ký làm lại ở đợt khác.");

        var dot = await db.DotDATN.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.DotId, ct)
            ?? throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt đăng ký.");
        if (dot.CoSoId != cu.CoSoId) throw Loi("UPM_LAM_LAI_KHAC_CO_SO", "Đợt làm lại phải cùng cơ sở với hồ sơ cũ.");
        if (dot.TrangThai != TrangThaiDot.Mo) throw Loi("UPM_DOT_KHONG_MO", "Đợt đăng ký làm lại không còn mở.");

        var daCo = await db.SVTrongDot.AnyAsync(x => x.DotId == r.DotId && x.SinhVienId == cu.SinhVienId, ct);
        if (daCo) throw Loi("UPM_LAM_LAI_DA_DANG_KY", "Sinh viên đã có hồ sơ trong đợt này.");

        // G04: thời gian học tối đa (2 × thời gian chuẩn). Thiếu thông tin tiến độ thì chặn, không đoán.
        var hanToiDa = await db.ThongTinTienDoSV.AsNoTracking().Where(x => x.SinhVienId == cu.SinhVienId)
            .Select(x => (DateOnly?)x.HanToiDa).FirstOrDefaultAsync(ct)
            ?? throw Loi("UPM_LAM_LAI_THIEU_THONG_TIN", "Chưa có thông tin thời gian học tối đa của sinh viên.");
        var homNay = DateOnly.FromDateTime(clock.Now.Date);
        if (homNay > hanToiDa) throw Loi("UPM_LAM_LAI_QUA_THOI_GIAN_TOI_DA", "Đã quá thời gian học tối đa (G04), không được làm lại.");

        var moi = new SVTrongDot
        {
            DotId = r.DotId,
            SinhVienId = cu.SinhVienId,
            CTDTId = cu.CTDTId,
            CoSoId = cu.CoSoId,
            LanLamLai = cu.LanLamLai + 1,
            HoSoTruocId = cu.Id,
        };
        db.SVTrongDot.Add(moi);
        await db.SaveChangesAsync(ct);
        return moi.Id;
    }

    /// <summary>
    /// Điều kiện làm lại cho SV chính chủ, để màn hình hiện lý do khi không được và danh sách đợt mở có thể chọn.
    /// Cùng luật với <see cref="DangKyAsync"/>, nhưng trả lý do tiếng Việt thay vì ném lỗi.
    /// </summary>
    public async Task<LamLaiKiemTraItem> KiemTraAsync(long svTrongDotCuId, CancellationToken ct = default)
    {
        var cu = await db.SVTrongDot.AsNoTracking().SingleOrDefaultAsync(x => x.Id == svTrongDotCuId, ct)
            ?? throw Loi("UPM_HO_SO_KHONG_TON_TAI", "Không tìm thấy hồ sơ ĐATN.");
        if (currentUser.SinhVienId != cu.SinhVienId) throw Loi("UPM_PERMISSION_DENIED", "Chỉ sinh viên chính chủ xem điều kiện làm lại.");

        var hanToiDa = await db.ThongTinTienDoSV.AsNoTracking().Where(x => x.SinhVienId == cu.SinhVienId)
            .Select(x => (DateOnly?)x.HanToiDa).FirstOrDefaultAsync(ct);
        var homNay = DateOnly.FromDateTime(clock.Now.Date);

        string? lyDo = null;
        if (!CoTheLamLai.Contains(cu.TrangThai))
            lyDo = $"Chỉ làm lại khi hồ sơ là PHAI_LAM_LAI hoặc KHONG_DU_DK (hiện: {cu.TrangThai}).";
        else if (hanToiDa is null)
            lyDo = "Chưa có thông tin thời gian học tối đa của bạn, không xét được (G04).";
        else if (homNay > hanToiDa)
            lyDo = $"Đã quá thời gian học tối đa ({hanToiDa:dd/MM/yyyy}), không được làm lại (G04).";

        var dotMo = await db.DotDATN.AsNoTracking()
            .Where(d => d.CoSoId == cu.CoSoId && d.TrangThai == TrangThaiDot.Mo && d.Id != cu.DotId
                && !db.SVTrongDot.Any(x => x.DotId == d.Id && x.SinhVienId == cu.SinhVienId))
            .OrderBy(d => d.NgayBatDau).ThenBy(d => d.Id)
            .Select(d => new LamLaiDotItem(d.Id, d.MaDot, d.TenDot, d.NamHoc, d.HocKy))
            .ToListAsync(ct);
        if (lyDo is null && dotMo.Count == 0) lyDo = "Chưa có đợt đang mở ở cơ sở của bạn.";

        return new LamLaiKiemTraItem(lyDo is null, lyDo, hanToiDa, dotMo);
    }

    /// <summary>Hồ sơ làm lại trong một đợt (PĐT): mỗi dòng nêu hồ sơ cũ (HoSoTruocId, đợt cũ) và lần làm lại.</summary>
    public async Task<IReadOnlyList<HoSoLamLaiItem>> HoSoLamLaiTrongDotAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await db.DotDATN.AsNoTracking().SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt.");
        var q = await quyen.LayAsync(ct);
        if (!q.CoSoDuocPhep.Contains(dot.CoSoId)) throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt.");

        return await (from x in db.SVTrongDot.AsNoTracking()
                      join t in db.SVTrongDot.AsNoTracking() on x.HoSoTruocId equals (long?)t.Id
                      join d in db.DotDATN.AsNoTracking() on t.DotId equals d.Id
                      join sv in db.SinhVien.AsNoTracking() on x.SinhVienId equals sv.Id
                      where x.DotId == dotId
                      orderby sv.MaSV
                      select new HoSoLamLaiItem(x.Id, x.SinhVienId, sv.MaSV, sv.HoTen, x.LanLamLai, x.TrangThai, t.Id, d.Id, d.MaDot))
            .ToListAsync(ct);
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
