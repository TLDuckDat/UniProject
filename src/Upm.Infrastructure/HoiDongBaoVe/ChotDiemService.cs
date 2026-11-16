using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.PhanQuyen;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>Chốt điểm Hội đồng (Phần 12.5). Mọi điều kiện kiểm trước; nếu có SV chưa đủ thì không ghi gì.</summary>
public sealed class ChotDiemService(
    UpmDbContext db,
    IScopeFilter scope,
    IWorkflowService workflow,
    IClock clock,
    ICurrentUser currentUser) : IChotDiemService
{
    public async Task<ChotDiemKetQua> ChotAsync(long hoiDongId, CancellationToken ct = default)
    {
        var hdQuery = await scope.LocAsync(db.HoiDong.AsNoTracking(), ct: ct);
        var hd = await hdQuery.SingleOrDefaultAsync(x => x.Id == hoiDongId, ct)
            ?? throw Loi("UPM_HOI_DONG_NOT_FOUND", "Không tìm thấy Hội đồng trong phạm vi được phép.");
        if (hd.TrangThai == TrangThaiHoiDong.DaChot) throw Loi("UPM_HOI_DONG_DA_CHOT", "Hội đồng đã chốt điểm.");
        if (hd.TrangThai != TrangThaiHoiDong.DaMoPhien) throw Loi("UPM_HOI_DONG_CHUA_MO_PHIEN", "Hội đồng cần mở phiên trước khi chốt điểm.");

        var thanhViens = await db.ThanhVienHoiDong.AsNoTracking()
            .Where(t => t.HoiDongId == hoiDongId && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id))
            .ToListAsync(ct);
        var buoi = await db.LichBaoVe.AsNoTracking()
            .Where(x => x.HoiDongId == hoiDongId && x.TrangThai == TrangThaiLichBaoVe.DuKien)
            .Select(x => new { x.Id, x.SVTrongDotId, x.SVTrongDot.SinhVien.MaSV, x.SVTrongDot.SinhVien.KhoaHoc })
            .ToListAsync(ct);
        if (buoi.Count == 0) throw Loi("UPM_CHOT_KHONG_CO_BUOI", "Hội đồng không có buổi bảo vệ nào cần chốt.");

        var lichIds = buoi.Select(x => x.Id).ToList();
        var phieu = await db.PhieuDiem.AsNoTracking().Where(p => lichIds.Contains(p.LichBaoVeId) && p.DaNop).ToListAsync(ct);
        var bienBans = await db.BienBan.AsNoTracking().Where(b => lichIds.Contains(b.LichBaoVeId)).ToListAsync(ct);

        var chuanBi = new List<(long SvId, string MaSV, long LichId, KetQuaDiemDATN Kq, decimal GvHd, decimal GvDd, RuleSet RuleSet)>();
        var loi = new List<string>();
        foreach (var b in buoi)
        {
            var ruleSet = await RuleSetTheoKhoa.RuleSetAsync(db, b.KhoaHoc, ct);
            var ts = ThamSoQuyChe.Tu(ruleSet);
            var tsDiem = ThamSoTinhDiem.Tu(ruleSet, null);
            var bienBan = bienBans.SingleOrDefault(x => x.LichBaoVeId == b.Id);
            var thanhVienCham = thanhViens.Select(t => new ThanhVienChamDiem(t.Id, t.ChucDanh, t.CoMat,
                phieu.Where(p => p.LichBaoVeId == b.Id && p.ThanhVienHoiDongId == t.Id).Select(p => (decimal?)p.Diem).FirstOrDefault(),
                t.DongYTrucTuyen)).ToList();

            var kiem = TinhDiemDATN.KiemTraChotDiem(new HoiDongChamDiem(hd.HinhThuc, hd.LinkGhiHinh, thanhVienCham), ts, tsDiem,
                bienBan?.ChuTichXacNhan ?? false);
            if (!kiem.Dat)
            {
                loi.Add($"{b.MaSV}: {kiem.LyDo}");
                continue;
            }

            var gvHd = await db.YKienGVHD.AsNoTracking()
                .Where(x => x.SVTrongDotId == b.SVTrongDotId && x.DiemGVHD != null)
                .OrderByDescending(x => x.Id).Select(x => x.DiemGVHD).FirstOrDefaultAsync(ct);
            var gvDd = await db.KetQuaDocDuyet.AsNoTracking()
                .Where(x => x.SVTrongDotId == b.SVTrongDotId && x.DiemGVDD != null)
                .OrderByDescending(x => x.Id).Select(x => x.DiemGVDD).FirstOrDefaultAsync(ct);
            if (gvHd is null || gvDd is null)
            {
                loi.Add($"{b.MaSV}: thiếu điểm quá trình (GVHD hoặc GVĐD).");
                continue;
            }

            var kq = TinhDiemDATN.Tinh(new DiemThanhPhan(gvHd.Value, gvDd.Value), thanhVienCham, tsDiem);
            chuanBi.Add((b.SVTrongDotId, b.MaSV, b.Id, kq, gvHd.Value, gvDd.Value, ruleSet));
        }
        if (loi.Count > 0) throw Loi("UPM_CHOT_KHONG_DU_DIEU_KIEN", string.Join(" ", loi));

        foreach (var c in chuanBi)
        {
            if (await db.DiemDATN.AnyAsync(x => x.SVTrongDotId == c.SvId, ct)) throw Loi("UPM_DIEM_DA_CHOT", $"SV {c.MaSV} đã có điểm ĐATN.");
            db.DiemDATN.Add(new DiemDATN
            {
                SVTrongDotId = c.SvId,
                RuleSetId = c.RuleSet.Id,
                RuleVersion = c.RuleSet.MaRuleSet,
                DiemGVHD = c.GvHd,
                DiemGVDD = c.GvDd,
                DiemKhac = null,
                DiemQuaTrinh = c.Kq.DiemQuaTrinh,
                DiemBaoVe = c.Kq.DiemBaoVe,
                TrongSoQT = c.Kq.TrongSoQT,
                TrongSoHD = c.Kq.TrongSoHD,
                DiemTong = c.Kq.DiemDATN,
                DiemChu = c.Kq.DiemChu,
                DiemHe4 = c.Kq.DiemHe4,
                Dat = c.Kq.Dat,
                ChotLuc = clock.Now.UtcDateTime,
                ChotBoiId = currentUser.TaiKhoanId,
            });
            var lich = await db.LichBaoVe.SingleAsync(x => x.Id == c.LichId, ct);
            lich.TrangThai = TrangThaiLichBaoVe.DaBaoVe;
        }
        var hdEntity = await db.HoiDong.SingleAsync(x => x.Id == hoiDongId, ct);
        hdEntity.TrangThai = TrangThaiHoiDong.DaChot;
        await db.SaveChangesAsync(ct);

        // Chuyển trạng thái SV: T17 (bảo vệ hoàn tất) → T18 đạt / T19 không đạt → T20 tự động.
        foreach (var c in chuanBi)
        {
            var hs = await db.SVTrongDot.AsNoTracking().SingleAsync(x => x.Id == c.SvId, ct);
            if (hs.TrangThai == TrangThaiSVTrongDot.DUOC_BAO_VE)
            {
                await workflow.TransitionAsync(hs.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hs.RowVersion),
                    MaChuyen: "T17", LyDo: "Bảo vệ hoàn tất, đủ phiếu điểm."), ct);
                hs = await db.SVTrongDot.AsNoTracking().SingleAsync(x => x.Id == c.SvId, ct);
            }
            await workflow.TransitionAsync(hs.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hs.RowVersion),
                MaChuyen: c.Kq.Dat ? "T18" : "T19", LyDo: $"Chốt điểm ĐATN {c.Kq.DiemDATN:0.0}."), ct);
            if (!c.Kq.Dat)
            {
                hs = await db.SVTrongDot.AsNoTracking().SingleAsync(x => x.Id == c.SvId, ct);
                await workflow.TransitionHeThongAsync(hs.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hs.RowVersion),
                    MaChuyen: "T20", LyDo: "Tự động sau khi chốt không đạt."), ct);
            }
        }

        var ketQua = chuanBi.Select(c => new ChotDiemSvItem(c.SvId, c.MaSV, c.Kq.DiemQuaTrinh, c.Kq.DiemBaoVe, c.Kq.DiemDATN,
            c.Kq.DiemChu, c.Kq.DiemHe4, c.Kq.Dat)).ToList();
        return new ChotDiemKetQua(hoiDongId, ketQua);
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
