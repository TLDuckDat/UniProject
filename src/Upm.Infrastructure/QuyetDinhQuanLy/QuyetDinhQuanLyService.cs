using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Common;
using Upm.Application.PhanQuyen;
using Upm.Application.QuyetDinhQuanLy;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.QuyetDinhQuanLy;

/// <summary>
/// Quản lý tập trung quyết định (Phần 13.5, P2.1c). Phạm vi theo cơ sở (CLAUDE.md §5.8: QuyetDinh có CoSoId, qua IScopeFilter);
/// ngoài phạm vi coi như không tìm thấy. Nháp sửa tự do; Ban hành (số + bản scan) đặt DaKhoaDuLieu = true (§5.6);
/// đã ban hành thì chỉ đổi qua quyết định điều chỉnh (liên kết QuyetDinhGocId).
/// </summary>
public sealed class QuyetDinhQuanLyService(UpmDbContext db, IQuyenHienTai quyen, IScopeFilter scope) : IQuyetDinhQuanLyService
{
    private static readonly Expression<Func<QuyetDinh, QuyetDinhItem>> ChieuItem = x => new QuyetDinhItem(
        x.Id, x.CoSoId, x.SoQuyetDinh, x.NgayKy, x.LoaiQD, x.NguoiKy, x.FileScanId, x.DaKhoaDuLieu, x.GhiChu, x.DoiTuongs.Count,
        x.TrangThai, x.QuyetDinhGocId);

    public async Task<PagedResult<QuyetDinhItem>> DanhSachAsync(LoaiQuyetDinh? loai, TrangThaiQuyetDinh? trangThai, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = await scope.LocAsync(db.QuyetDinh.AsNoTracking(), ct: ct);
        if (loai is { } loaiQd) query = query.Where(x => x.LoaiQD == loaiQd);
        if (trangThai is { } trangThaiQd) query = query.Where(x => x.TrangThai == trangThaiQd);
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
        var dieuChinh = await (await scope.LocAsync(db.QuyetDinh.AsNoTracking(), ct: ct))
            .Where(x => x.QuyetDinhGocId == id)
            .OrderBy(x => x.NgayKy).ThenBy(x => x.Id)
            .Select(ChieuItem)
            .ToListAsync(ct);
        return new QuyetDinhChiTietItem(qd, doiTuong, dieuChinh);
    }

    /// <summary>
    /// P2.4: gắn đúng một đối tượng vào nháp. Đối tượng phải thuộc cơ sở của quyết định (SV trong đợt, hội đồng, phân công,
    /// bản ghi điểm), không trùng với đối tượng đã gắn. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.
    /// </summary>
    public async Task<QuyetDinhChiTietItem> GanDoiTuongAsync(long id, QuyetDinhGanDoiTuongRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var qd = await TaiTrongPhamViAsync(id, ct);
        if (!QuyetDinhRules.CoTheSua(qd.TrangThai)) throw Loi("UPM_QD_DA_BAN_HANH", DaBanHanhMsg);
        var soLuong = new[] { request.SVTrongDotId, request.HoiDongId, request.PhanCongId, request.DiemDATNId }.Count(x => x is not null);
        if (soLuong != 1) throw Loi("UPM_QD_DOI_TUONG_KHONG_HOP_LE", "Mỗi lần gắn đúng một đối tượng.");

        var dt = new QuyetDinhDoiTuong { QuyetDinhId = qd.Id };
        if (request.SVTrongDotId is { } svId)
        {
            if (!await db.SVTrongDot.AsNoTracking().AnyAsync(x => x.Id == svId && x.CoSoId == qd.CoSoId, ct))
                throw Loi("UPM_QD_DOI_TUONG_NOT_FOUND", "Không tìm thấy sinh viên trong đợt thuộc cơ sở của quyết định.");
            dt.SVTrongDotId = svId;
        }
        else if (request.HoiDongId is { } hdId)
        {
            if (!await db.HoiDong.AsNoTracking().AnyAsync(x => x.Id == hdId && x.CoSoId == qd.CoSoId, ct))
                throw Loi("UPM_QD_DOI_TUONG_NOT_FOUND", "Không tìm thấy hội đồng thuộc cơ sở của quyết định.");
            dt.HoiDongId = hdId;
        }
        else if (request.PhanCongId is { } pcId)
        {
            if (!await db.PhanCong.AsNoTracking().AnyAsync(x => x.Id == pcId && x.SVTrongDot.CoSoId == qd.CoSoId, ct))
                throw Loi("UPM_QD_DOI_TUONG_NOT_FOUND", "Không tìm thấy phân công thuộc cơ sở của quyết định.");
            dt.PhanCongId = pcId;
        }
        else if (request.DiemDATNId is { } diemId)
        {
            if (!await db.DiemDATN.AsNoTracking().AnyAsync(x => x.Id == diemId && x.SVTrongDot.CoSoId == qd.CoSoId, ct))
                throw Loi("UPM_QD_DOI_TUONG_NOT_FOUND", "Không tìm thấy bản ghi điểm thuộc cơ sở của quyết định.");
            dt.DiemDATNId = diemId;
        }

        if (await db.QuyetDinhDoiTuong.AnyAsync(x => x.QuyetDinhId == qd.Id && x.SVTrongDotId == dt.SVTrongDotId
                && x.HoiDongId == dt.HoiDongId && x.PhanCongId == dt.PhanCongId && x.DiemDATNId == dt.DiemDATNId, ct))
            throw Loi("UPM_QD_DOI_TUONG_DA_GAN", "Đối tượng này đã được gắn vào quyết định.");
        db.QuyetDinhDoiTuong.Add(dt);
        await db.SaveChangesAsync(ct);
        return await ChiTietAsync(id, ct);
    }

    /// <summary>P2.4: bỏ một đối tượng khỏi nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    public async Task<QuyetDinhChiTietItem> BoDoiTuongAsync(long id, long doiTuongId, CancellationToken ct = default)
    {
        var qd = await TaiTrongPhamViAsync(id, ct);
        if (!QuyetDinhRules.CoTheSua(qd.TrangThai)) throw Loi("UPM_QD_DA_BAN_HANH", DaBanHanhMsg);
        var dt = await db.QuyetDinhDoiTuong.SingleOrDefaultAsync(x => x.Id == doiTuongId && x.QuyetDinhId == qd.Id, ct)
            ?? throw Loi("UPM_QD_DOI_TUONG_NOT_FOUND", "Không tìm thấy đối tượng trong quyết định này.");
        db.QuyetDinhDoiTuong.Remove(dt);
        await db.SaveChangesAsync(ct);
        return await ChiTietAsync(id, ct);
    }

    /// <summary>Tạo NHÁP (chưa khóa dữ liệu). Bản scan có thể gắn ngay hoặc gắn sau.</summary>
    public async Task<QuyetDinhItem> TaoAsync(QuyetDinhTaoRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var q = await quyen.LayAsync(ct);
        if (!q.CoSoDuocPhep.Contains(request.CoSoId))
            throw Loi("UPM_PERMISSION_DENIED", "Chỉ tạo quyết định cho cơ sở của bạn.");
        var soQd = await KiemSoQuyetDinhAsync(request.CoSoId, request.SoQuyetDinh, null, ct);
        if (request.FileScanId is { } fileId) await KiemTraTepAsync(fileId, ct);

        var entity = new QuyetDinh
        {
            CoSoId = request.CoSoId,
            SoQuyetDinh = soQd,
            NgayKy = request.NgayKy,
            LoaiQD = request.LoaiQD,
            NguoiKy = Cat(request.NguoiKy?.Trim(), 100),
            FileScanId = request.FileScanId,
            DaKhoaDuLieu = false,
            TrangThai = TrangThaiQuyetDinh.Nhap,
            GhiChu = Cat(request.GhiChu?.Trim(), 300),
        };
        db.QuyetDinh.Add(entity);
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(entity.Id, ct)).QuyetDinh;
    }

    /// <summary>Sửa nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH (thay đổi qua quyết định điều chỉnh).</summary>
    public async Task<QuyetDinhItem> CapNhatAsync(long id, QuyetDinhCapNhatRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var qd = await TaiTrongPhamViAsync(id, ct);
        if (!QuyetDinhRules.CoTheSua(qd.TrangThai)) throw Loi("UPM_QD_DA_BAN_HANH", DaBanHanhMsg);
        qd.SoQuyetDinh = await KiemSoQuyetDinhAsync(qd.CoSoId, request.SoQuyetDinh, qd.Id, ct);
        qd.NgayKy = request.NgayKy;
        qd.LoaiQD = request.LoaiQD;
        qd.NguoiKy = Cat(request.NguoiKy?.Trim(), 100);
        qd.GhiChu = Cat(request.GhiChu?.Trim(), 300);
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).QuyetDinh;
    }

    /// <summary>Gắn hoặc thay bản scan khi còn là nháp. Đã ban hành: 422 UPM_QD_DA_BAN_HANH.</summary>
    public async Task<QuyetDinhItem> GanFileScanAsync(long id, long fileId, CancellationToken ct = default)
    {
        var qd = await TaiTrongPhamViAsync(id, ct);
        if (!QuyetDinhRules.CoTheSua(qd.TrangThai)) throw Loi("UPM_QD_DA_BAN_HANH", DaBanHanhMsg);
        await KiemTraTepAsync(fileId, ct);
        qd.FileScanId = fileId;
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).QuyetDinh;
    }

    /// <summary>
    /// Ban hành: cần nháp, có số quyết định và bản scan. Khi đó DaKhoaDuLieu = true và dữ liệu liên quan bị khóa (§5.6).
    /// </summary>
    public async Task<QuyetDinhItem> BanHanhAsync(long id, CancellationToken ct = default)
    {
        var qd = await TaiTrongPhamViAsync(id, ct);
        if (!QuyetDinhRules.CoTheSua(qd.TrangThai)) throw Loi("UPM_QD_DA_BAN_HANH", DaBanHanhMsg);
        if (!QuyetDinhRules.CoTheBanHanh(qd.TrangThai, qd.SoQuyetDinh, qd.FileScanId))
            throw Loi("UPM_QD_CHUA_DU_DE_BAN_HANH", "Ban hành cần số quyết định và bản scan đã tải lên.");
        qd.TrangThai = TrangThaiQuyetDinh.BanHanh;
        qd.DaKhoaDuLieu = true;
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(id, ct)).QuyetDinh;
    }

    /// <summary>Quyết định điều chỉnh cho quyết định gốc đã ban hành: tạo nháp loại DieuChinh liên kết tới gốc.</summary>
    public async Task<QuyetDinhItem> DieuChinhAsync(long idGoc, QuyetDinhDieuChinhRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var goc = await TaiTrongPhamViAsync(idGoc, ct);
        if (!QuyetDinhRules.CoTheDieuChinh(goc.TrangThai))
            throw Loi("UPM_QD_GOC_CHUA_BAN_HANH", "Chỉ lập quyết định điều chỉnh cho quyết định đã ban hành.");
        var soQd = await KiemSoQuyetDinhAsync(goc.CoSoId, request.SoQuyetDinh, null, ct);
        var entity = new QuyetDinh
        {
            CoSoId = goc.CoSoId,
            SoQuyetDinh = soQd,
            NgayKy = request.NgayKy,
            LoaiQD = LoaiQuyetDinh.DieuChinh,
            NguoiKy = Cat(request.NguoiKy?.Trim(), 100),
            DaKhoaDuLieu = false,
            TrangThai = TrangThaiQuyetDinh.Nhap,
            QuyetDinhGocId = goc.Id,
            GhiChu = Cat(request.GhiChu?.Trim(), 300),
        };
        db.QuyetDinh.Add(entity);
        await db.SaveChangesAsync(ct);
        return (await ChiTietAsync(entity.Id, ct)).QuyetDinh;
    }

    /// <summary>Quyết định trong phạm vi quyền (IScopeFilter theo cơ sở); ngoài phạm vi: 422 UPM_QD_NOT_FOUND.</summary>
    private async Task<QuyetDinh> TaiTrongPhamViAsync(long id, CancellationToken ct) =>
        await (await scope.LocAsync(db.QuyetDinh, ct: ct)).SingleOrDefaultAsync(x => x.Id == id, ct)
        ?? throw Loi("UPM_QD_NOT_FOUND", "Không tìm thấy quyết định trong phạm vi được phép.");

    /// <summary>Số quyết định: 1–50 ký tự, không trùng trong cơ sở (trừ chính quyết định đang sửa).</summary>
    private async Task<string> KiemSoQuyetDinhAsync(long coSoId, string? so, long? boQua, CancellationToken ct)
    {
        var soQd = (so ?? string.Empty).Trim();
        if (soQd.Length == 0 && boQua is null)
        {
            return await Upm.Infrastructure.Common.MaTuTangHelper.SinhMaTiepTheoAsync(
                db.QuyetDinh.AsNoTracking().Where(x => x.CoSoId == coSoId).Select(x => x.SoQuyetDinh),
                "QD", 3, ct);
        }
        if (soQd.Length is 0 or > 50) throw Loi("UPM_QD_SO_KHONG_HOP_LE", "Số quyết định từ 1 đến 50 ký tự.");
        var trung = db.QuyetDinh.Where(x => x.CoSoId == coSoId && x.SoQuyetDinh == soQd);
        if (boQua is { } bq) trung = trung.Where(x => x.Id != bq);
        if (await trung.AnyAsync(ct)) throw Loi("UPM_QD_TRUNG_SO", "Số quyết định đã tồn tại trong cơ sở này.");
        return soQd;
    }

    private async Task KiemTraTepAsync(long fileId, CancellationToken ct)
    {
        if (!await db.TepDinhKem.AnyAsync(x => x.Id == fileId, ct))
            throw Loi("UPM_QD_FILE_KHONG_TON_TAI", "Không tìm thấy tệp scan đã tải lên.");
    }

    private const string DaBanHanhMsg = "Quyết định đã ban hành; chỉ thay đổi qua quyết định điều chỉnh.";

    private static string? Cat(string? value, int max) =>
        string.IsNullOrEmpty(value) ? null : value.Length <= max ? value : value[..(max - 1)] + "…";

    private static DomainException Loi(string code, string message) => new(code, message);
}
