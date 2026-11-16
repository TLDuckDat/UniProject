using Microsoft.EntityFrameworkCore;
using Upm.Application.PhanQuyen;
using Upm.Application.TotNghiep;
using Upm.Domain.Common;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.HoiDongBaoVe;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.TotNghiep;

/// <summary>
/// Danh sách SV đủ điều kiện đẩy xét tốt nghiệp (Phần 13.2 · G01, G02). GPA: GPA chính thức của QLĐT (ThongTinTienDoSV) nếu có,
/// không thì GPA tích lũy của bản chụp xét gần nhất. Đợt lấy qua IScopeFilter.
/// </summary>
public sealed class XetTotNghiepService(UpmDbContext db, IScopeFilter scope) : IXetTotNghiepService
{
    private static readonly TrangThaiSVTrongDot[] DaDatDeAn = [TrangThaiSVTrongDot.DAT, TrangThaiSVTrongDot.CHO_BAN_CUOI, TrangThaiSVTrongDot.HOAN_TAT];

    public async Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSachAsync(long dotId, CancellationToken ct = default)
    {
        var dotQuery = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        _ = await dotQuery.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

        var svs = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && DaDatDeAn.Contains(x.TrangThai))
            .Select(x => new { x.Id, x.SinhVienId, x.SinhVien.MaSV, x.SinhVien.HoTen, x.SinhVien.KhoaHoc })
            .ToListAsync(ct);
        var svIds = svs.Select(x => x.Id).ToList();
        var svSinhVienIds = svs.Select(x => x.SinhVienId).ToList();

        var gpaChinhThuc = await db.ThongTinTienDoSV.AsNoTracking()
            .Where(x => svSinhVienIds.Contains(x.SinhVienId) && x.GpaChinhThuc != null)
            .Select(x => new { x.SinhVienId, Gpa = x.GpaChinhThuc!.Value })
            .ToDictionaryAsync(x => x.SinhVienId, x => x.Gpa, ct);
        var gpaSnapshot = (await db.XetDieuKien.AsNoTracking()
            .Where(x => svIds.Contains(x.SVTrongDotId))
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.SVTrongDotId, x.GpaTichLuy })
            .ToListAsync(ct))
            .GroupBy(x => x.SVTrongDotId)
            .ToDictionary(g => g.Key, g => g.First().GpaTichLuy);
        var coBanCuoi = (await db.LuuTruThuVien.AsNoTracking()
            .Where(l => l.PhienBanQuyen.LoaiBan == LoaiBanQuyen.BanCuoi && svIds.Contains(l.PhienBanQuyen.SVTrongDotId))
            .Select(l => l.PhienBanQuyen.SVTrongDotId).ToListAsync(ct)).ToHashSet();

        var ketQua = new List<DuKienTotNghiepItem>();
        foreach (var sv in svs.OrderBy(x => x.MaSV))
        {
            var ruleSet = await RuleSetTheoKhoa.RuleSetAsync(db, sv.KhoaHoc, ct);
            var gpa = gpaChinhThuc.TryGetValue(sv.SinhVienId, out var chinhThuc) ? chinhThuc
                : gpaSnapshot.TryGetValue(sv.Id, out var tichLuy) ? tichLuy : 0m;
            var gpaKq = XetTotNghiep.KiemTraGpa(gpa, ThamSoQuyChe.Tu(ruleSet));
            var daNop = coBanCuoi.Contains(sv.Id);

            var lyDo = new List<string>();
            if (!gpaKq.Dat) lyDo.Add(gpaKq.LyDo);
            if (!daNop) lyDo.Add("Chưa có bản cuối được Thư viện tiếp nhận (G01: chặn đẩy xét tốt nghiệp).");
            ketQua.Add(new DuKienTotNghiepItem(sv.Id, sv.MaSV, sv.HoTen, LamTron.Gpa(gpa), gpaKq.Dat, daNop, lyDo.Count == 0, lyDo));
        }
        return ketQua;
    }
}
