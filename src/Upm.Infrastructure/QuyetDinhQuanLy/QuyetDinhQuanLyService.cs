using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Common;
using Upm.Application.PhanQuyen;
using Upm.Application.QuyetDinhQuanLy;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.QuyetDinhQuanLy;

/// <summary>
/// Quản lý tập trung quyết định (Phần 13.5). Phạm vi theo cơ sở (CLAUDE.md §5.8: QuyetDinh có CoSoId, qua IScopeFilter);
/// ngoài phạm vi coi như không tìm thấy. Quyết định tạo ở đây đã gắn số → DaKhoaDuLieu = true (§5.6).
/// </summary>
public sealed class QuyetDinhQuanLyService(UpmDbContext db, IQuyenHienTai quyen, IScopeFilter scope) : IQuyetDinhQuanLyService
{
    private static readonly Expression<Func<QuyetDinh, QuyetDinhItem>> ChieuItem = x => new QuyetDinhItem(
        x.Id, x.CoSoId, x.SoQuyetDinh, x.NgayKy, x.LoaiQD, x.NguoiKy, x.FileScanId, x.DaKhoaDuLieu, x.GhiChu, x.DoiTuongs.Count);

    public async Task<PagedResult<QuyetDinhItem>> DanhSachAsync(LoaiQuyetDinh? loai, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = await scope.LocAsync(db.QuyetDinh.AsNoTracking(), ct: ct);
        if (loai is { } loaiQd) query = query.Where(x => x.LoaiQD == loaiQd);
        var tong = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.NgayKy).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ChieuItem)
            .ToListAsync(ct);
        return new PagedResult<QuyetDinhItem>(items, page, pageSize, tong);
    }

    public async Task<QuyetDinhChiTietItem> ChiTietAsync(long id, CancellationToken ct = default)
    {
        var qd = await (await scope.LocAsync(db.QuyetDinh.AsNoTracking(), ct: ct))
            .Where(x => x.Id == id)
            .Select(ChieuItem)
            .SingleOrDefaultAsync(ct)
            ?? throw Loi("UPM_QD_NOT_FOUND", "Không tìm thấy quyết định trong phạm vi được phép.");
        var doiTuong = await db.QuyetDinhDoiTuong.AsNoTracking()
            .Where(x => x.QuyetDinhId == id)
            .OrderBy(x => x.Id)
            .Select(x => new QuyetDinhDoiTuongItem(x.Id, x.SVTrongDotId, x.SVTrongDot!.SinhVien.MaSV, x.HoiDongId, x.PhanCongId, x.DiemDATNId))
            .ToListAsync(ct);
        return new QuyetDinhChiTietItem(qd, doiTuong);
    }

    public async Task<QuyetDinhItem> TaoAsync(QuyetDinhTaoRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var q = await quyen.LayAsync(ct);
        if (!q.CoSoDuocPhep.Contains(request.CoSoId))
            throw Loi("UPM_PERMISSION_DENIED", "Chỉ tạo quyết định cho cơ sở của bạn.");
        var soQd = (request.SoQuyetDinh ?? string.Empty).Trim();
        if (soQd.Length is 0 or > 50) throw Loi("UPM_QD_SO_KHONG_HOP_LE", "Số quyết định từ 1 đến 50 ký tự.");
        if (await db.QuyetDinh.AnyAsync(x => x.CoSoId == request.CoSoId && x.SoQuyetDinh == soQd, ct))
            throw Loi("UPM_QD_TRUNG_SO", "Số quyết định đã tồn tại trong cơ sở này.");
        if (request.FileScanId is { } fileId) await KiemTraTepAsync(fileId, ct);

        var entity = new QuyetDinh
        {
            CoSoId = request.CoSoId,
            SoQuyetDinh = soQd,
            NgayKy = request.NgayKy,
            LoaiQD = request.LoaiQD,
            NguoiKy = Cat(request.NguoiKy?.Trim(), 100),
            FileScanId = request.FileScanId,
            DaKhoaDuLieu = true,
            GhiChu = Cat(request.GhiChu?.Trim(), 300),
        };
        db.QuyetDinh.Add(entity);
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(entity.Id, ct)).QuyetDinh;
    }

    public async Task<QuyetDinhItem> GanFileScanAsync(long id, long fileId, CancellationToken ct = default)
    {
        var qd = await (await scope.LocAsync(db.QuyetDinh, ct: ct)).SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw Loi("UPM_QD_NOT_FOUND", "Không tìm thấy quyết định trong phạm vi được phép.");
        if (qd.FileScanId is not null)
            throw Loi("UPM_QD_DA_CO_SCAN", "Quyết định đã có bản scan; không thay đổi tại đây (sửa sau chốt cần quy trình riêng).");
        await KiemTraTepAsync(fileId, ct);
        qd.FileScanId = fileId;
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).QuyetDinh;
    }

    private async Task KiemTraTepAsync(long fileId, CancellationToken ct)
    {
        if (!await db.TepDinhKem.AnyAsync(x => x.Id == fileId, ct))
            throw Loi("UPM_QD_FILE_KHONG_TON_TAI", "Không tìm thấy tệp scan đã tải lên.");
    }

    private static string? Cat(string? value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..(max - 1)] + "…";

    private static DomainException Loi(string code, string message) => new(code, message);
}
