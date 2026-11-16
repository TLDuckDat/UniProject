using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// Điểm ĐATN của SV vắng không lý do (E07, Phần 12.2): điểm bảo vệ 0 đủ thành phần, tính qua <see cref="TinhDiemDATN"/>.
/// Điểm quá trình (GVHD/GVĐD) chưa có trong dữ liệu này nên ghi 0; kết quả KHÔNG ĐẠT vẫn đúng vì điểm quá trình tối đa
/// (10 × trọng số QT ≤ 4) cộng điểm bảo vệ 0 không đạt được ngưỡng 5,5. Không tạo lại nếu đã có DiemDATN.
/// </summary>
internal static class DiemVangKhongLyDo
{
    /// <returns>true nếu vừa thêm bản ghi DiemDATN (người gọi lưu thay đổi).</returns>
    public static async Task<bool> TaoNeuThieuAsync(UpmDbContext db, IClock clock, long svTrongDotId, CancellationToken ct)
    {
        if (await db.DiemDATN.AnyAsync(x => x.SVTrongDotId == svTrongDotId, ct)) return false;

        var khoaHoc = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == svTrongDotId)
            .Select(x => x.SinhVien.KhoaHoc).SingleAsync(ct);
        var ruleSet = await RuleSetTheoKhoa.RuleSetAsync(db, khoaHoc, ct);
        var thamSo = ThamSoTinhDiem.Tu(ruleSet, null);

        // Không có phiếu nào (vắng): điểm bảo vệ = 0 qua công thức chung; thành viên giả định chỉ mang điểm 0.
        var kq = TinhDiemDATN.Tinh(new DiemThanhPhan(0m, 0m),
            [new ThanhVienChamDiem(0, ChucDanhHoiDong.UyVien, true, 0m)], thamSo);

        db.DiemDATN.Add(new DiemDATN
        {
            SVTrongDotId = svTrongDotId,
            RuleSetId = ruleSet.Id,
            RuleVersion = ruleSet.MaRuleSet,
            DiemGVHD = 0m,
            DiemGVDD = 0m,
            DiemKhac = null,
            DiemQuaTrinh = kq.DiemQuaTrinh,
            DiemBaoVe = kq.DiemBaoVe,
            TrongSoQT = kq.TrongSoQT,
            TrongSoHD = kq.TrongSoHD,
            DiemTong = kq.DiemDATN,
            DiemChu = kq.DiemChu,
            DiemHe4 = kq.DiemHe4,
            Dat = kq.Dat,
            ChotLuc = clock.Now.UtcDateTime,
        });
        return true;
    }
}
