using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.Common;
using Upm.Domain.Enums;
using Upm.Application.PhanQuyen;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>Tạo bù DiemDATN điểm 0 cho SV vắng không lý do đã có lịch nhưng thiếu bản ghi điểm (Phần 12.2). Đợt lấy qua IScopeFilter.</summary>
public sealed class DiemBuE07Service(
    UpmDbContext db,
    IScopeFilter scope,
    IClock clock,
    ILogger<DiemBuE07Service> log) : IDiemBuE07Service
{
    public async Task<TaoBuDiemE07Ket> TaoBuAsync(long dotId, CancellationToken ct = default)
    {
        var dotQuery = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        _ = await dotQuery.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

        var thieu = await db.LichBaoVe.AsNoTracking()
            .Where(x => x.HoiDong.DotId == dotId && x.TrangThai == TrangThaiLichBaoVe.VangKhongLyDo
                && !db.DiemDATN.Any(d => d.SVTrongDotId == x.SVTrongDotId))
            .Select(x => new { x.SVTrongDotId, x.SVTrongDot.SinhVien.MaSV })
            .Distinct()
            .ToListAsync(ct);

        var maTao = new List<string>();
        foreach (var sv in thieu)
        {
            if (!await DiemVangKhongLyDo.TaoNeuThieuAsync(db, clock, sv.SVTrongDotId, ct)) continue;
            maTao.Add(sv.MaSV);
            log.LogWarning("Tạo bù DiemDATN điểm bảo vệ 0 (E07) cho SV {MaSV}, SVTrongDot {SVTrongDotId}, đợt {DotId}",
                sv.MaSV, sv.SVTrongDotId, dotId);
        }
        if (maTao.Count > 0) await db.SaveChangesAsync(ct);
        return new TaoBuDiemE07Ket(maTao.Count, maTao);
    }
}
