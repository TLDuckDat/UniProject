using Microsoft.EntityFrameworkCore;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// Sửa điểm sau chốt (Phần 12.6 · F06): tạo QĐ sửa điểm (số QĐ + lý do bắt buộc), tính lại điểm qua TinhDiemDATN.
/// Từ chối nếu thay đổi làm đổi kết quả đạt/không đạt (cần quy trình chuyển trạng thái riêng, chưa hỗ trợ).
/// </summary>
public sealed class SuaDiemSauChotService(UpmDbContext db, IScopeFilter scope) : ISuaDiemSauChotService
{
    public async Task<DiemDATNItem> SuaAsync(long dotId, long svTrongDotId, SuaDiemSauChotRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        if (string.IsNullOrWhiteSpace(r.LyDo)) throw Loi("UPM_F06_THIEU_LY_DO", "Sửa điểm sau chốt cần lý do.");

        var dotQuery = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        var dot = await dotQuery.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");
        var soQd = string.IsNullOrWhiteSpace(r.SoQuyetDinh)
            ? await Upm.Infrastructure.Common.MaTuTangHelper.SinhMaTiepTheoAsync(
                db.QuyetDinh.AsNoTracking().Where(x => x.CoSoId == dot.CoSoId).Select(x => x.SoQuyetDinh),
                "QD", 3, ct)
            : r.SoQuyetDinh.Trim();
        if (soQd.Length > 50) throw Loi("UPM_F06_THIEU_SO_QD", "Số quyết định không được vượt quá 50 ký tự.");
        var coDot = await db.SVTrongDot.AsNoTracking().AnyAsync(x => x.Id == svTrongDotId && x.DotId == dot.Id, ct);
        if (!coDot) throw Loi("UPM_LICH_SV_KHONG_THUOC_DOT", "Sinh viên không thuộc đợt.");

        var diem = await db.DiemDATN.SingleOrDefaultAsync(x => x.SVTrongDotId == svTrongDotId, ct)
            ?? throw Loi("UPM_DIEM_CHUA_CHOT", "Sinh viên chưa có điểm đã chốt.");
        var rs = await db.RuleSet.AsNoTracking().SingleAsync(x => x.Id == diem.RuleSetId, ct);
        var tsDiem = ThamSoTinhDiem.Tu(rs, null);

        var gvhd = r.DiemGVHD ?? diem.DiemGVHD;
        var gvdd = r.DiemGVDD ?? diem.DiemGVDD;
        var bv = r.DiemBaoVe ?? diem.DiemBaoVe;
        // Công thức chung: thành viên giả định mang điểm bảo vệ đã sửa.
        var kq = TinhDiemDATN.Tinh(new DiemThanhPhan(gvhd, gvdd), [new ThanhVienChamDiem(0, Upm.Domain.Enums.ChucDanhHoiDong.UyVien, true, bv)], tsDiem);
        if (kq.Dat != diem.Dat)
            throw Loi("UPM_SUA_DIEM_DOI_KET_QUA", "Sửa điểm làm đổi kết quả đạt/không đạt: cần quy trình chuyển trạng thái riêng (chưa hỗ trợ).");

        var qd = new QuyetDinh
        {
            CoSoId = dot.CoSoId,
            SoQuyetDinh = soQd,
            NgayKy = r.NgayKy,
            LoaiQD = LoaiQuyetDinh.SuaDiem,
            DaKhoaDuLieu = true,
            TrangThai = TrangThaiQuyetDinh.BanHanh,
            GhiChu = r.LyDo.Trim(),
        };
        db.QuyetDinh.Add(qd);

        var tracked = await db.DiemDATN.SingleAsync(x => x.Id == diem.Id, ct);
        tracked.DiemGVHD = gvhd;
        tracked.DiemGVDD = gvdd;
        tracked.DiemQuaTrinh = kq.DiemQuaTrinh;
        tracked.DiemBaoVe = kq.DiemBaoVe;
        tracked.TrongSoQT = kq.TrongSoQT;
        tracked.TrongSoHD = kq.TrongSoHD;
        tracked.DiemTong = kq.DiemDATN;
        tracked.DiemChu = kq.DiemChu;
        tracked.DiemHe4 = kq.DiemHe4;
        tracked.QuyetDinhSuaDiem = qd;
        await db.SaveChangesAsync(ct);

        return new DiemDATNItem(svTrongDotId, tracked.DiemQuaTrinh, tracked.DiemBaoVe, tracked.DiemTong, tracked.DiemChu,
            tracked.DiemHe4, tracked.Dat, qd.Id);
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
