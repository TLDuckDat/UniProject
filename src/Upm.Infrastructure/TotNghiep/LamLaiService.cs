using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.TotNghiep;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.TotNghiep;

/// <summary>
/// Làm lại ĐATN (Phần 13.3): từ PHAI_LAM_LAI hoặc KHONG_DU_DK, SV chính chủ đăng ký ở đợt đang mở; hồ sơ mới có
/// LanLamLai + 1 và HoSoTruocId trỏ về hồ sơ cũ. G04: không quá thời gian học tối đa (ThongTinTienDoSV.HanToiDa).
/// </summary>
public sealed class LamLaiService(UpmDbContext db, ICurrentUser currentUser, IClock clock) : ILamLaiService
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

    private static DomainException Loi(string code, string message) => new(code, message);
}
