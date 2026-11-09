using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.Files;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Files;

/// <summary>
/// Xác định tệp thuộc đối tượng nào rồi áp quy tắc của đối tượng đó:
/// <list type="bullet">
/// <item>Báo cáo tiến độ: SV chính chủ, GVHD/đồng HD còn hiệu lực, PĐT hoặc Trưởng BM trong cơ sở.</item>
/// <item>Phiếu giao nhiệm vụ, minh chứng đơn: SV chính chủ, GVHD, PĐT/Trưởng BM trong cơ sở.</item>
/// <item>Phiên bản quyển, báo cáo kiểm tra đạo văn: SV chính chủ, GVHD/GVĐD, PĐT/Trưởng BM trong cơ sở.</item>
/// <item>Biên bản, quyết định: chỉ PĐT hoặc Trưởng BM trong cơ sở của đối tượng.</item>
/// </list>
/// </summary>
internal sealed class TruyCapTepService(
    UpmDbContext db,
    ICurrentUser currentUser,
    IQuyenHienTai quyen) : ITruyCapTepService
{
    private enum LoaiTep
    {
        BaoCaoTienDo,
        PhieuGiaoNhiemVu,
        PhienBanQuyen,
        KetQuaDaoVan,
        MinhChungDon,
        BienBan,
        QuyetDinh,
    }

    /// <summary>Đối tượng sở hữu tệp: hồ sơ SV (nếu có) hoặc cơ sở (biên bản, quyết định).</summary>
    private sealed record NguonTep(LoaiTep Loai, long? SVTrongDotId, long? CoSoId);

    public async Task<TepDinhKem> KiemTraTruyCapAsync(long tepId, CancellationToken ct = default)
    {
        var tep = await db.TepDinhKem.AsNoTracking().SingleOrDefaultAsync(x => x.Id == tepId, ct)
            ?? throw new DomainException("UPM_TEP_NOT_FOUND", "Không tìm thấy tệp.");
        var nguon = await TimNguonAsync(tepId, ct)
            ?? throw new DomainException("UPM_TEP_NOT_FOUND", "Tệp không gắn với hồ sơ nào.");

        var duoc = nguon.SVTrongDotId is { } hoSoId
            ? await CoQuyenTrenHoSoAsync(hoSoId, nguon.Loai, ct)
            : await CoQuyenCoSoAsync(nguon.CoSoId!.Value, ct);
        if (!duoc) throw new DomainException("UPM_PERMISSION_DENIED", "Bạn không có quyền xem tệp này.");
        return tep;
    }

    private async Task<NguonTep?> TimNguonAsync(long tepId, CancellationToken ct)
    {
        var bao = await db.BaoCaoTienDo.AsNoTracking().Where(x => x.FileId == tepId)
            .Select(x => (long?)x.SVTrongDotId).FirstOrDefaultAsync(ct);
        if (bao is not null) return new NguonTep(LoaiTep.BaoCaoTienDo, bao, null);

        var phieu = await db.PhieuGiaoNhiemVu.AsNoTracking().Where(x => x.FileId == tepId)
            .Select(x => (long?)x.SVTrongDotId).FirstOrDefaultAsync(ct);
        if (phieu is not null) return new NguonTep(LoaiTep.PhieuGiaoNhiemVu, phieu, null);

        var pb = await db.PhienBanQuyen.AsNoTracking().Where(x => x.FileId == tepId)
            .Select(x => (long?)x.SVTrongDotId).FirstOrDefaultAsync(ct);
        if (pb is not null) return new NguonTep(LoaiTep.PhienBanQuyen, pb, null);

        var daoVan = await db.KetQuaKiemTraDaoVan.AsNoTracking().Where(x => x.FileBaoCaoId == tepId)
            .Select(x => (long?)x.PhienBanQuyen.SVTrongDotId).FirstOrDefaultAsync(ct);
        if (daoVan is not null) return new NguonTep(LoaiTep.KetQuaDaoVan, daoVan, null);

        var don = await db.DonTu.AsNoTracking().Where(x => x.FileMinhChungId == tepId)
            .Select(x => (long?)x.SVTrongDotId).FirstOrDefaultAsync(ct);
        if (don is not null) return new NguonTep(LoaiTep.MinhChungDon, don, null);

        var bienBan = await db.BienBan.AsNoTracking().Where(x => x.FileId == tepId)
            .Select(x => (long?)x.LichBaoVe.HoiDong.CoSoId).FirstOrDefaultAsync(ct);
        if (bienBan is not null) return new NguonTep(LoaiTep.BienBan, null, bienBan);

        var qd = await db.QuyetDinh.AsNoTracking().Where(x => x.FileScanId == tepId)
            .Select(x => (long?)x.CoSoId).FirstOrDefaultAsync(ct);
        if (qd is not null) return new NguonTep(LoaiTep.QuyetDinh, null, qd);

        return null;
    }

    /// <summary>Vai trò GV (trên hồ sơ) được xem tệp loại này. SV chính chủ và PĐT/BM trong cơ sở luôn được xem.</summary>
    private static VaiTroPhanCong[] VaiTroGvDuocXem(LoaiTep loai) => loai switch
    {
        LoaiTep.BaoCaoTienDo => [VaiTroPhanCong.GVHD, VaiTroPhanCong.DongHD],
        LoaiTep.PhieuGiaoNhiemVu => [VaiTroPhanCong.GVHD],
        LoaiTep.MinhChungDon => [VaiTroPhanCong.GVHD],
        LoaiTep.PhienBanQuyen => [VaiTroPhanCong.GVHD, VaiTroPhanCong.GVDD],
        LoaiTep.KetQuaDaoVan => [VaiTroPhanCong.GVHD, VaiTroPhanCong.GVDD],
        _ => [],
    };

    private async Task<bool> CoQuyenTrenHoSoAsync(long hoSoId, LoaiTep loai, CancellationToken ct)
    {
        var hoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == hoSoId)
            .Select(x => new { x.SinhVienId, x.CoSoId }).SingleAsync(ct);
        if (currentUser.SinhVienId == hoSo.SinhVienId) return true;

        if (currentUser.GiangVienId is { } gv)
        {
            var vaiTro = VaiTroGvDuocXem(loai);
            if (vaiTro.Length > 0 && await db.PhanCong.AnyAsync(p => p.SVTrongDotId == hoSoId && p.GiangVienId == gv
                    && p.NgayKetThuc == null && vaiTro.Contains(p.VaiTro), ct))
                return true;
        }
        return await CoQuyenCoSoAsync(hoSo.CoSoId, ct);
    }

    /// <summary>PĐT (DotQuanLy) hoặc Trưởng BM (PhanCongQuanLy) trong phạm vi cơ sở.</summary>
    private async Task<bool> CoQuyenCoSoAsync(long coSoId, CancellationToken ct)
    {
        var q = await quyen.LayAsync(ct);
        return (q.CoQuyen(Quyen.DotQuanLy) || q.CoQuyen(Quyen.PhanCongQuanLy)) && q.CoSoDuocPhep.Contains(coSoId);
    }
}
