using Microsoft.EntityFrameworkCore;
using Upm.Application.PhanQuyen;
using Upm.Application.Workflow;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Workflow;

/// <summary>Đọc snapshot xét bảo vệ mới nhất của từng hồ sơ trong đợt (chỉ đọc, không đổi trạng thái).</summary>
public sealed class XetBaoVeHoSoQuery(UpmDbContext db, IScopeFilter scope) : IXetBaoVeHoSoQuery
{
    public async Task<IReadOnlyList<XetBaoVeHoSoItem>> DanhSachAsync(long dotId, CancellationToken ct = default)
    {
        var hsQuery = await scope.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct);
        var hoSo = await hsQuery.Where(x => x.DotId == dotId)
            .OrderBy(x => x.SinhVien.MaSV)
            .Select(x => new { x.Id, x.SinhVien.MaSV, x.SinhVien.HoTen, x.TrangThai, x.NgayHanHoanBaoVe })
            .ToListAsync(ct);
        var ids = hoSo.Select(x => x.Id).ToList();

        // Snapshot BaoVe mới nhất của mỗi hồ sơ (Id lớn nhất).
        var snap = await db.XetDieuKien.AsNoTracking()
            .Where(x => x.LoaiXet == LoaiXet.BaoVe && ids.Contains(x.SVTrongDotId))
            .OrderByDescending(x => x.Id)
            .ToListAsync(ct);
        var moiNhat = snap.GroupBy(x => x.SVTrongDotId).ToDictionary(g => g.Key, g => g.First());

        return hoSo.Select(h =>
        {
            moiNhat.TryGetValue(h.Id, out var s);
            return new XetBaoVeHoSoItem(
                h.Id, h.MaSV, h.HoTen, h.TrangThai.ToString(),
                s?.KetQua, s?.MaNgoaiLe, s?.LyDo, s?.CanhBaoGpa,
                s?.K1_KyLuat, s?.K2_GVHD, s?.K3_GVDD, s?.K4_DuTC, s?.K5_Gpa, s?.K6_TTTN,
                s?.TCChuaTichLuy, s?.GpaTichLuy, s?.GpaChinhThuc, s?.GpaTinhLai,
                s?.ThoiDiemXet, h.NgayHanHoanBaoVe);
        }).ToList();
    }
}
