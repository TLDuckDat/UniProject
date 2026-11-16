using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// Phúc khảo điểm (Phần 12.6 · F05): SV chính chủ chỉ TẠO ĐƠN LoaiDon.PhucKhao (chờ xử lý). Không tự sửa điểm;
/// việc sửa điểm đi qua quyết định sau chốt của PĐT.
/// </summary>
public sealed class PhucKhaoService(UpmDbContext db, ICurrentUser currentUser, IClock clock) : IPhucKhaoService
{
    /// <summary>Tạo đơn phúc khảo; trả Id đơn.</summary>
    public async Task<long> TaoAsync(long svTrongDotId, string noiDung, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(noiDung)) throw Loi("UPM_PHUC_KHAO_THIEU_NOI_DUNG", "Đơn phúc khảo cần nêu nội dung.");
        var sv = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == svTrongDotId)
            .Select(x => new { x.SinhVienId, x.Id })
            .SingleOrDefaultAsync(ct) ?? throw Loi("UPM_SV_KHONG_TON_TAI", "Không tìm thấy hồ sơ sinh viên trong đợt.");
        if (currentUser.SinhVienId != sv.SinhVienId) throw Loi("UPM_PERMISSION_DENIED", "Chỉ sinh viên chính chủ được gửi đơn phúc khảo.");
        if (!await db.DiemDATN.AnyAsync(x => x.SVTrongDotId == svTrongDotId, ct))
            throw Loi("UPM_DIEM_CHUA_CHOT", "Chưa có điểm đã chốt để phúc khảo.");
        if (await db.DonTu.AnyAsync(x => x.SVTrongDotId == svTrongDotId && x.LoaiDon == LoaiDon.PhucKhao
                && x.TrangThai == TrangThaiDonTu.ChoXuLy, ct))
            throw Loi("UPM_PHUC_KHAO_DANG_CHO_XU_LY", "Đã có đơn phúc khảo đang chờ xử lý.");

        var don = new DonTu
        {
            SVTrongDotId = svTrongDotId,
            LoaiDon = LoaiDon.PhucKhao,
            NoiDung = noiDung.Trim(),
            NgayGui = clock.Now.UtcDateTime,
            TrangThai = TrangThaiDonTu.ChoXuLy,
        };
        db.DonTu.Add(don);
        await db.SaveChangesAsync(ct);
        return don.Id;
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
