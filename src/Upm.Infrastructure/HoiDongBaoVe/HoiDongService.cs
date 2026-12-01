using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.PhanQuyen;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// UC-4 · Hội đồng bảo vệ (Phần 11.3): Lãnh đạo Khoa đề xuất (Nhap) → cấu hình trực tuyến (E08) → Phòng ĐT ghi nhận QĐ
/// thành lập (DaDuyet, E01 chặn khi ghi nhận) → thay thành viên phút chót (E04, cần QĐ thay thế khi đã có QĐ).
/// Thành viên bị thay thế giữ lại dòng cũ (lịch sử); "còn hiệu lực" = không có dòng nào thay thế nó.
/// </summary>
public sealed class HoiDongService(
    UpmDbContext db,
    IScopeFilter scope,
    IQuyenHienTai quyen,
    Upm.Application.Files.ITruyCapTepService truyCapTep,
    ICurrentUser currentUser) : IHoiDongService
{
    private const int DoDaiLyDoToiDa = 300;

    /// <summary>
    /// Phạm vi theo VAI TRÒ TRÊN HỘI ĐỒNG (ThanhVienHoiDong), không theo phạm vi cơ sở/khoa: giảng viên thấy đúng các Hội đồng
    /// mình là thành viên còn hiệu lực – thành viên đã bị thay (E04) không thấy nữa, người thay thấy ngay.
    /// </summary>
    public async Task<IReadOnlyList<HoiDongCuaToiItem>> CuaToiAsync(CancellationToken ct = default)
    {
        if (currentUser.GiangVienId is not { } gv) return [];
        var cuaToi = await db.ThanhVienHoiDong.AsNoTracking()
            .Where(t => t.GiangVienId == gv && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id))
            .Select(t => new { t.Id, t.HoiDongId, t.ChucDanh, t.CoMat })
            .ToListAsync(ct);
        if (cuaToi.Count == 0) return [];

        var hdIds = cuaToi.Select(x => x.HoiDongId).Distinct().ToList();
        var hds = await db.HoiDong.AsNoTracking().Where(x => hdIds.Contains(x.Id))
            .OrderByDescending(x => x.DotId).ThenBy(x => x.MaHD).ToListAsync(ct);
        var dotIds = hds.Select(x => x.DotId).Distinct().ToList();
        var tenDot = await db.DotDATN.AsNoTracking().Where(x => dotIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.TenDot, ct);
        var items = await DungItemsAsync(hds, ct);

        return items.Select(hd =>
        {
            var toi = cuaToi.First(x => x.HoiDongId == hd.Id);
            return new HoiDongCuaToiItem(hd, tenDot.GetValueOrDefault(hd.DotId, ""), toi.Id, toi.ChucDanh, toi.CoMat);
        }).ToList();
    }

    public async Task<IReadOnlyList<HoiDongItem>> DanhSachAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await LayDotAsync(dotId, ct);
        var hds = await (await scope.LocAsync(db.HoiDong.AsNoTracking(), ct: ct))
            .Where(x => x.DotId == dot.Id).OrderBy(x => x.Id).ToListAsync(ct);
        return await DungItemsAsync(hds, ct);
    }

    public async Task<HoiDongItem> TaoAsync(long dotId, HoiDongTaoRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.HoiDongDeXuat, ct);
        var dot = await LayDotAsync(dotId, ct);
        if (dot.TrangThai == TrangThaiDot.Dong) throw Loi("UPM_DOT_DA_DONG", "Đợt đã đóng, không đề xuất Hội đồng.");

        var maHD = Cat(r.MaHD) ?? await Upm.Infrastructure.Common.MaTuTangHelper.SinhMaTiepTheoAsync(
            db.HoiDong.AsNoTracking().Where(x => x.DotId == dot.Id).Select(x => x.MaHD),
            "HD", 3, ct);
        var tenHD = Cat(r.TenHD);
        if (maHD.Length > 20) throw Loi("UPM_HOI_DONG_MA_KHONG_HOP_LE", "Mã Hội đồng phải có từ 1 đến 20 ký tự.");
        if (tenHD is null || tenHD.Length > 200) throw Loi("UPM_HOI_DONG_TEN_KHONG_HOP_LE", "Tên Hội đồng phải có từ 1 đến 200 ký tự.");
        if (r.ThanhViens is null || r.ThanhViens.Count == 0) throw Loi("UPM_E01_THANH_PHAN_HOI_DONG", "Hội đồng chưa có thành viên.");
        var linkGhiHinh = r.HinhThuc == HinhThucBaoVe.TrucTuyen ? Cat(r.LinkGhiHinh) : null;
        if (linkGhiHinh?.Length > 500) throw Loi("UPM_HOI_DONG_LINK_QUA_DAI", "Link ghi hình không quá 500 ký tự.");

        var khoa = await db.Khoa.AsNoTracking().SingleOrDefaultAsync(x => x.Id == r.KhoaId && x.CoSoId == dot.CoSoId, ct)
            ?? throw Loi("UPM_HOI_DONG_KHOA_KHONG_HOP_LE", "Khoa không thuộc cơ sở của đợt.");
        if (await db.HoiDong.AnyAsync(x => x.DotId == dot.Id && x.MaHD == maHD, ct))
            throw Loi("UPM_HOI_DONG_TRUNG_MA", $"Đợt đã có Hội đồng mã {maHD}.");

        var gvIds = r.ThanhViens.Select(x => x.GiangVienId).Distinct().ToList();
        var soGvTonTai = await db.GiangVien.AsNoTracking().CountAsync(x => gvIds.Contains(x.Id), ct);
        if (soGvTonTai != gvIds.Count) throw Loi("UPM_HOI_DONG_GIANG_VIEN_KHONG_TON_TAI", "Có giảng viên không tồn tại.");

        var thamSo = await ThamSoHoiDongAsync(ct);
        var e01 = HoiDongRules.KiemTraThanhPhan(r.ThanhViens.Select(x => (x.GiangVienId, x.ChucDanh)).ToList(), thamSo);
        if (!e01.Dat) throw Loi("UPM_E01_THANH_PHAN_HOI_DONG", e01.LyDo);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var hd = new HoiDong
        {
            DotId = dot.Id,
            CoSoId = dot.CoSoId,
            KhoaId = khoa.Id,
            MaHD = maHD,
            TenHD = tenHD,
            HinhThuc = r.HinhThuc,
            LinkGhiHinh = linkGhiHinh,
            TrangThai = TrangThaiHoiDong.Nhap,
        };
        foreach (var tv in r.ThanhViens)
        {
            hd.ThanhViens.Add(new ThanhVienHoiDong { GiangVienId = tv.GiangVienId, ChucDanh = tv.ChucDanh, CoMat = false });
        }
        db.HoiDong.Add(hd);
        await db.SaveChangesAsync(ct);
        await KiemTraHienThiAsync(hd.Id, ct); // phạm vi khoa: Hội đồng vừa tạo phải nằm trong phạm vi người dùng
        await tx.CommitAsync(ct);

        return (await DungItemsAsync([hd], ct)).Single();
    }

    /// <summary>Lãnh đạo Khoa sửa đề xuất Hội đồng còn NHÁP (trong phạm vi khoa); đã có QĐ thì không sửa.</summary>
    public async Task<HoiDongItem> SuaAsync(long hoiDongId, HoiDongSuaRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.HoiDongDeXuat, ct);
        var hd = await LayHoiDongAsync(hoiDongId, ct);
        if (hd.TrangThai != TrangThaiHoiDong.Nhap)
            throw Loi("UPM_HOI_DONG_DA_CO_QUYET_DINH", "Hội đồng đã có quyết định thành lập: không sửa đề xuất.");
        var maHD = Cat(r.MaHD) ?? hd.MaHD;
        var tenHD = Cat(r.TenHD);
        if (maHD.Length > 20) throw Loi("UPM_HOI_DONG_MA_KHONG_HOP_LE", "Mã Hội đồng phải có từ 1 đến 20 ký tự.");
        if (tenHD is null || tenHD.Length > 200) throw Loi("UPM_HOI_DONG_TEN_KHONG_HOP_LE", "Tên Hội đồng phải có từ 1 đến 200 ký tự.");
        if (await db.HoiDong.AnyAsync(x => x.DotId == hd.DotId && x.MaHD == maHD && x.Id != hd.Id, ct))
            throw Loi("UPM_HOI_DONG_TRUNG_MA", $"Đợt đã có Hội đồng mã {maHD}.");
        hd.MaHD = maHD;
        hd.TenHD = tenHD;
        await db.SaveChangesAsync(ct);
        return (await DungItemsAsync([hd], ct)).Single();
    }

    public async Task<HoiDongItem> CapNhatTrucTuyenAsync(long hoiDongId, HoiDongTrucTuyenRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.HoiDongDeXuat, ct);
        var hd = await LayHoiDongAsync(hoiDongId, ct);
        if (hd.TrangThai != TrangThaiHoiDong.Nhap)
            throw Loi("UPM_HOI_DONG_KHONG_SUA_CAU_HINH", "Chỉ sửa cấu hình bảo vệ trực tuyến khi Hội đồng còn ở trạng thái Nhập.");

        var hieuLuc = await ThanhVienHieuLucAsync(hd.Id, ct);
        var dongY = r.ThanhViens ?? [];
        foreach (var y in dongY)
        {
            if (!hieuLuc.Any(t => t.Id == y.ThanhVienId))
                throw Loi("UPM_HOI_DONG_THANH_VIEN_KHONG_HIEU_LUC", $"Thành viên {y.ThanhVienId} không còn hiệu lực trong Hội đồng.");
        }

        var linkGhiHinh = r.HinhThuc == HinhThucBaoVe.TrucTuyen ? Cat(r.LinkGhiHinh) : null;
        if (linkGhiHinh?.Length > 500) throw Loi("UPM_HOI_DONG_LINK_QUA_DAI", "Link ghi hình không quá 500 ký tự.");
        hd.HinhThuc = r.HinhThuc;
        hd.LinkGhiHinh = linkGhiHinh;
        foreach (var tv in hieuLuc)
        {
            tv.DongYTrucTuyen = r.HinhThuc == HinhThucBaoVe.TrucTuyen
                ? dongY.FirstOrDefault(y => y.ThanhVienId == tv.Id)?.DongY
                : null;
        }
        await db.SaveChangesAsync(ct);

        return (await DungItemsAsync([hd], ct)).Single();
    }

    public async Task<HoiDongItem> GhiNhanQuyetDinhAsync(long hoiDongId, GhiNhanQuyetDinhHoiDongRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.QuyetDinhGhiNhan, ct);
        var hd = await LayHoiDongAsync(hoiDongId, ct);
        if (hd.TrangThai != TrangThaiHoiDong.Nhap)
            throw Loi("UPM_HOI_DONG_DA_CO_QUYET_DINH", "Hội đồng đã có quyết định thành lập. Muốn đổi thành viên, dùng thay thành viên kèm QĐ thay thế.");

        var soQD = Cat(r.SoQuyetDinh) ?? await Upm.Infrastructure.Common.MaTuTangHelper.SinhMaTiepTheoAsync(
            db.QuyetDinh.AsNoTracking().Where(x => x.CoSoId == hd.CoSoId).Select(x => x.SoQuyetDinh),
            "QD", 3, ct);
        if (soQD.Length > 50) throw Loi("UPM_QUYET_DINH_SO_KHONG_HOP_LE", "Số quyết định phải có từ 1 đến 50 ký tự.");
        if (await db.QuyetDinh.AnyAsync(x => x.CoSoId == hd.CoSoId && x.SoQuyetDinh == soQD, ct))
            throw Loi("UPM_QUYET_DINH_TRUNG_SO", $"Số quyết định {soQD} đã được ghi nhận tại cơ sở này.");
        if (Cat(r.NguoiKy)?.Length > 100) throw Loi("UPM_QUYET_DINH_NGUOI_KY_QUA_DAI", "Người ký không được vượt quá 100 ký tự.");

        await KiemTraE01Async(hd.Id, ct);
        await truyCapTep.KiemTraGanTepAsync(r.FileScanId, hd.CoSoId, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var qd = new QuyetDinh
        {
            CoSoId = hd.CoSoId,
            SoQuyetDinh = soQD,
            NgayKy = r.NgayKy,
            LoaiQD = LoaiQuyetDinh.ThanhLapHD,
            NguoiKy = Cat(r.NguoiKy),
            FileScanId = r.FileScanId,
            DaKhoaDuLieu = true,
            TrangThai = TrangThaiQuyetDinh.BanHanh,
        };
        qd.DoiTuongs.Add(new QuyetDinhDoiTuong { HoiDongId = hd.Id });
        hd.QuyetDinh = qd;
        hd.TrangThai = TrangThaiHoiDong.DaDuyet;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return (await DungItemsAsync([hd], ct)).Single();
    }

    public async Task<HoiDongItem> ThayThanhVienAsync(long hoiDongId, ThayThanhVienRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var hd = await LayHoiDongAsync(hoiDongId, ct);
        if (hd.TrangThai == TrangThaiHoiDong.DaChot) throw Loi("UPM_HOI_DONG_DA_CHOT", "Hội đồng đã chốt, không thay thành viên.");

        // Trước QĐ: đề xuất viên (Khoa). Sau QĐ: Phòng ĐT ghi nhận QĐ thay thế.
        var coQuyetDinh = hd.TrangThai != TrangThaiHoiDong.Nhap;
        await KiemTraQuyenAsync(coQuyetDinh ? Quyen.QuyetDinhGhiNhan : Quyen.HoiDongDeXuat, ct);

        var lyDo = Cat(r.LyDo);
        if (lyDo is null || lyDo.Length > DoDaiLyDoToiDa)
            throw Loi("UPM_E04_LY_DO_BAT_BUOC", $"Thay thành viên cần ghi lý do (từ 1 đến {DoDaiLyDoToiDa} ký tự).");

        var hieuLuc = await ThanhVienHieuLucAsync(hd.Id, ct);
        var cu = hieuLuc.SingleOrDefault(x => x.Id == r.ThanhVienId)
            ?? throw Loi("UPM_E04_THANH_VIEN_KHONG_HIEU_LUC", "Thành viên không còn hiệu lực trong Hội đồng.");
        if (hieuLuc.Any(x => x.GiangVienId == r.GiangVienMoiId))
            throw Loi("UPM_E04_GIANG_VIEN_DA_TRONG_HOI_DONG", "Giảng viên này đã là thành viên còn hiệu lực của Hội đồng.");
        if (!await db.GiangVien.AnyAsync(x => x.Id == r.GiangVienMoiId, ct))
            throw Loi("UPM_HOI_DONG_GIANG_VIEN_KHONG_TON_TAI", "Giảng viên thay thế không tồn tại.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (coQuyetDinh)
        {
            if (r.NgayKy is null)
                throw Loi("UPM_E04_CAN_QUYET_DINH_THAY_THE", "Hội đồng đã có quyết định: cần số và ngày ký QĐ thay thế.");
            var soQD = Cat(r.SoQuyetDinh) ?? await Upm.Infrastructure.Common.MaTuTangHelper.SinhMaTiepTheoAsync(
                db.QuyetDinh.AsNoTracking().Where(x => x.CoSoId == hd.CoSoId).Select(x => x.SoQuyetDinh),
                "QD", 3, ct);
            if (soQD.Length > 50)
                throw Loi("UPM_E04_CAN_QUYET_DINH_THAY_THE", "Hội đồng đã có quyết định: cần số và ngày ký QĐ thay thế.");
            if (await db.QuyetDinh.AnyAsync(x => x.CoSoId == hd.CoSoId && x.SoQuyetDinh == soQD, ct))
                throw Loi("UPM_QUYET_DINH_TRUNG_SO", $"Số quyết định {soQD} đã được ghi nhận tại cơ sở này.");

            var qd = new QuyetDinh
            {
                CoSoId = hd.CoSoId,
                SoQuyetDinh = soQD,
                NgayKy = r.NgayKy.Value,
                LoaiQD = LoaiQuyetDinh.DieuChinh,
                FileScanId = r.FileScanId,
                DaKhoaDuLieu = true,
                TrangThai = TrangThaiQuyetDinh.BanHanh,
                GhiChu = $"Thay thành viên HĐ {hd.MaHD}: {lyDo}",
            };
            qd.DoiTuongs.Add(new QuyetDinhDoiTuong { HoiDongId = hd.Id });
            hd.QuyetDinh = qd;
        }

        db.ThanhVienHoiDong.Add(new ThanhVienHoiDong
        {
            HoiDongId = hd.Id,
            GiangVienId = r.GiangVienMoiId,
            ChucDanh = cu.ChucDanh,
            CoMat = false,
            ThayTheChoId = cu.Id,
            LyDoThayThe = lyDo,
        });
        await db.SaveChangesAsync(ct);

        // Kiểm tra lại E01 trên thành phần sau thay thế (số lượng và cơ cấu không đổi, nhưng vẫn chốt bằng luật).
        await KiemTraE01Async(hd.Id, ct);
        await truyCapTep.KiemTraGanTepAsync(r.FileScanId, hd.CoSoId, ct);
        await tx.CommitAsync(ct);

        return (await DungItemsAsync([hd], ct)).Single();
    }

    // ------------------------------------------------------------------ Trợ giúp

    private async Task<IReadOnlyList<HoiDongItem>> DungItemsAsync(IReadOnlyList<HoiDong> hds, CancellationToken ct)
    {
        var hdIds = hds.Select(x => x.Id).ToList();
        var tvs = await db.ThanhVienHoiDong.AsNoTracking().Where(x => hdIds.Contains(x.HoiDongId)).OrderBy(x => x.Id)
            .Select(x => new TvRow(x.Id, x.HoiDongId, x.GiangVienId, x.GiangVien.HoTen, x.ChucDanh, x.CoMat, x.DongYTrucTuyen,
                x.ThayTheChoId, x.LyDoThayThe))
            .ToListAsync(ct);
        var qdIds = hds.Where(x => x.QuyetDinhId is not null).Select(x => x.QuyetDinhId!.Value).ToList();
        var soQd = await db.QuyetDinh.AsNoTracking().Where(x => qdIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.SoQuyetDinh, ct);
        var thamSo = await ThamSoHoiDongAsync(ct);
        var idThayThe = tvs.Where(x => x.ThayTheChoId is not null).Select(x => x.ThayTheChoId!.Value).ToHashSet();
        var gvIds = tvs.Select(x => x.GiangVienId).Distinct().ToList();
        var gvCoSo = await db.GiangVien.AsNoTracking().Where(x => gvIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.CoSoId, ct);

        return hds.Select(hd =>
        {
            var items = tvs.Where(x => x.HoiDongId == hd.Id)
                .Select(x => new ThanhVienHoiDongItem(x.Id, x.GiangVienId, x.HoTen, x.ChucDanh, x.CoMat, x.DongYTrucTuyen,
                    !idThayThe.Contains(x.Id), x.ThayTheChoId, x.LyDoThayThe))
                .ToList();
            var hieuLuc = items.Where(x => x.DangHieuLuc).ToList();
            // E: GV khác cơ sở với Hội đồng → CẢNH BÁO, không chặn. HĐ trực tuyến không cảnh báo.
            var canhBao = hd.HinhThuc == HinhThucBaoVe.TrucTuyen
                ? new List<string>()
                : hieuLuc.Where(x => gvCoSo.TryGetValue(x.GiangVienId, out var cs) && cs != hd.CoSoId)
                    .Select(x => $"Giảng viên {x.HoTen} thuộc cơ sở khác Hội đồng (cảnh báo, không chặn).").ToList();

            var kiemTra = new List<KiemTraHoiDongItem>
            {
                Map(HoiDongRules.KiemTraThanhPhan(hieuLuc.Select(x => (x.GiangVienId, x.ChucDanh)).ToList(), thamSo)),
            };
            if (hd.HinhThuc == HinhThucBaoVe.TrucTuyen)
            {
                kiemTra.Add(Map(HoiDongRules.KiemTraCauHinhTrucTuyen(hd.HinhThuc, hd.LinkGhiHinh,
                    hieuLuc.Select(x => x.DongYTrucTuyen).ToList())));
            }

            var soQuyetDinh = hd.QuyetDinhId is { } qd && soQd.TryGetValue(qd, out var so) ? so : null;
            return new HoiDongItem(hd.Id, hd.DotId, hd.KhoaId, hd.MaHD, hd.TenHD, hd.HinhThuc, hd.LinkGhiHinh, hd.TrangThai,
                hd.QuyetDinhId, soQuyetDinh, items, kiemTra, canhBao);
        }).ToList();
    }

    /// <summary>Thành viên còn hiệu lực (entity đang theo dõi, để ghi được khi cần).</summary>
    private async Task<List<ThanhVienHoiDong>> ThanhVienHieuLucAsync(long hoiDongId, CancellationToken ct)
    {
        var tvs = await db.ThanhVienHoiDong.Where(x => x.HoiDongId == hoiDongId).OrderBy(x => x.Id).ToListAsync(ct);
        var idThayThe = tvs.Where(x => x.ThayTheChoId is not null).Select(x => x.ThayTheChoId!.Value).ToHashSet();
        return tvs.Where(x => !idThayThe.Contains(x.Id)).ToList();
    }

    private async Task KiemTraE01Async(long hoiDongId, CancellationToken ct)
    {
        var hieuLuc = await ThanhVienHieuLucAsync(hoiDongId, ct);
        var e01 = HoiDongRules.KiemTraThanhPhan(hieuLuc.Select(x => (x.GiangVienId, x.ChucDanh)).ToList(), await ThamSoHoiDongAsync(ct));
        if (!e01.Dat) throw Loi("UPM_E01_THANH_PHAN_HOI_DONG", e01.LyDo);
    }

    /// <summary>
    /// Đợt lọc qua IScopeFilter (người có phạm vi khoa thấy đợt của cơ sở chứa khoa).
    /// Phạm vi khoa áp lên chính Hội đồng (<see cref="LayHoiDongAsync"/>).
    /// </summary>
    private async Task<DotDATN> LayDotAsync(long dotId, CancellationToken ct)
    {
        var query = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        return await query.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");
    }

    private async Task<HoiDong> LayHoiDongAsync(long hoiDongId, CancellationToken ct)
    {
        var query = await scope.LocAsync(db.HoiDong.AsQueryable(), ct: ct);
        return await query.SingleOrDefaultAsync(x => x.Id == hoiDongId, ct)
            ?? throw Loi("UPM_HOI_DONG_NOT_FOUND", "Không tìm thấy Hội đồng trong phạm vi được phép.");
    }

    /// <summary>
    /// Ngưỡng số thành viên (E01) lấy từ RuleSet của khóa mới nhất (RuleSetKhoaHoc.KhoaHocTu lớn nhất).
    /// Quyết định tạm: thành phần Hội đồng không gắn khóa; chờ BA xác nhận (PROGRESS, Câu hỏi cho BA).
    /// </summary>
    private async Task<ThamSoQuyChe> ThamSoHoiDongAsync(CancellationToken ct)
    {
        var ruleSet = await db.RuleSetKhoaHoc.AsNoTracking().OrderByDescending(x => x.KhoaHocTu)
            .Select(x => x.RuleSet).FirstOrDefaultAsync(ct)
            ?? throw Loi("UPM_RULESET_THIEU", "Chưa cấu hình RuleSet cho khóa học.");
        return ThamSoQuyChe.Tu(ruleSet);
    }

    /// <summary>Phạm vi khoa: Hội đồng vừa tạo phải lọt qua bộ lọc phạm vi; nếu không thì huỷ giao dịch.</summary>
    private async Task KiemTraHienThiAsync(long hoiDongId, CancellationToken ct)
    {
        var query = await scope.LocAsync(db.HoiDong.AsNoTracking(), ct: ct);
        if (!await query.AnyAsync(x => x.Id == hoiDongId, ct))
            throw Loi("UPM_PERMISSION_DENIED", "Hội đồng nằm ngoài phạm vi khoa của bạn.");
    }

    private async Task KiemTraQuyenAsync(string permission, CancellationToken ct)
    {
        var current = await quyen.LayAsync(ct);
        if (!current.CoQuyen(permission)) throw Loi("UPM_PERMISSION_DENIED", "Bạn không có quyền thực hiện thao tác này.");
    }

    private static KiemTraHoiDongItem Map(KetQuaLuat k) => new(k.MaLuat, k.Dat, k.LyDo, k.MaNgoaiLe);

    private static string? Cat(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DomainException Loi(string code, string message) => new(code, message);

    private sealed record TvRow(long Id, long HoiDongId, long GiangVienId, string HoTen, ChucDanhHoiDong ChucDanh, bool CoMat,
        bool? DongYTrucTuyen, long? ThayTheChoId, string? LyDoThayThe);
}
