using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.PhanQuyen;
using Upm.Application.TienDo;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// UC-4 · Lịch bảo vệ (Phần 11.4): gợi ý xếp (không lưu), lưu lịch sau khi kiểm E05 (trùng phòng/GV/SV),
/// danh sách lịch của đợt và PDF lịch theo Hội đồng (IPdfRenderer). Chỉ SV DUOC_BAO_VE, Hội đồng đã có QĐ.
/// </summary>
public sealed class LichBaoVeService(
    UpmDbContext db,
    IScopeFilter scope,
    IQuyenHienTai quyen,
    IPdfRenderer pdf,
    ICurrentUser currentUser) : ILichBaoVeService
{
    public async Task<IReadOnlyList<LichBaoVeItem>> DanhSachCuaToiAsync(CancellationToken ct = default)
    {
        if (currentUser.GiangVienId is not { } gv) return [];
        var hoiDongIds = await db.ThanhVienHoiDong.AsNoTracking()
            .Where(t => t.GiangVienId == gv && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id))
            .Select(t => t.HoiDongId).Distinct().ToListAsync(ct);
        return await db.LichBaoVe.AsNoTracking().Where(x => hoiDongIds.Contains(x.HoiDongId))
            .OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.HoiDongId).ThenBy(x => x.ThuTu)
            .Select(x => new LichBaoVeItem(x.Id, x.HoiDongId, x.HoiDong.MaHD, x.SVTrongDotId, x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen, x.PhongBaoVeId, x.PhongBaoVe.TenPhong, x.NgayBaoVe, x.Ca, x.ThuTu, x.TrangThai,
                x.MinhChungVangFileId != null && x.TrangThai == TrangThaiLichBaoVe.DuKien))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LichBaoVeItem>> DanhSachCuaSvAsync(CancellationToken ct = default)
    {
        if (currentUser.SinhVienId is not { } sv) return [];
        return await db.LichBaoVe.AsNoTracking().Where(x => x.SVTrongDot.SinhVienId == sv)
            .OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.ThuTu)
            .Select(x => new LichBaoVeItem(x.Id, x.HoiDongId, x.HoiDong.MaHD, x.SVTrongDotId, x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen, x.PhongBaoVeId, x.PhongBaoVe.TenPhong, x.NgayBaoVe, x.Ca, x.ThuTu, x.TrangThai,
                x.MinhChungVangFileId != null && x.TrangThai == TrangThaiLichBaoVe.DuKien))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<LichBaoVeItem>> DanhSachAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await LayDotAsync(dotId, ct);
        var query = await scope.LocAsync(db.LichBaoVe.AsNoTracking(), ct: ct);
        return await query.Where(x => x.HoiDong.DotId == dot.Id)
            .OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.HoiDongId).ThenBy(x => x.ThuTu)
            .Select(x => new LichBaoVeItem(x.Id, x.HoiDongId, x.HoiDong.MaHD, x.SVTrongDotId, x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen, x.PhongBaoVeId, x.PhongBaoVe.TenPhong, x.NgayBaoVe, x.Ca, x.ThuTu, x.TrangThai,
                x.MinhChungVangFileId != null && x.TrangThai == TrangThaiLichBaoVe.DuKien))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SVChoXepLichItem>> SinhVienDuocBaoVeAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await LayDotAsync(dotId, ct);
        var query = await scope.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct);
        return await query.Where(x => x.DotId == dot.Id && x.TrangThai == TrangThaiSVTrongDot.DUOC_BAO_VE)
            .OrderBy(x => x.SinhVien.MaSV)
            .Select(x => new SVChoXepLichItem(x.Id, x.SinhVien.MaSV, x.SinhVien.HoTen))
            .ToListAsync(ct);
    }

    public async Task<LichGoiYKetQua> GoiYAsync(long dotId, CauHinhGoiYRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.LichBaoVeXep, ct);
        var dot = await LayDotAsync(dotId, ct);
        var cauHinh = new CauHinhLichBaoVe(r.NgayBatDau, r.SoNgay, r.SoCaMoiNgay, r.SoSVMoiCa);
        cauHinh.KiemTra();

        var hds = await HoiDongSanSangAsync(dot, r.HoiDongIds, ct);
        var phong = await PhongSanSangAsync(dot, r.PhongBaoVeIds, ct);
        if (hds.Count == 0 || phong.Count == 0)
            throw Loi("UPM_LICH_THIEU_HOI_DONG_HOAC_PHONG", "Cần ít nhất một Hội đồng đã có QĐ và một phòng đang sử dụng.");

        var svs = await SVChoXepAsync(dot.Id, ct);
        var suats = LichBaoVeRules.GoiYXep(svs, hds.Select(x => new HoiDongChoXepLich(x.Id, x.BoMonChuTichId, x.GiangVienIds)).ToList(),
            phong.Select(x => x.Id).ToList(), cauHinh);

        var maSv = svs.ToDictionary(x => x.SVTrongDotId, x => x);
        var svIdsDuocXep = suats.Select(s => s.SVTrongDotId).ToList();
        var svInfo = await db.SVTrongDot.AsNoTracking().Where(x => svIdsDuocXep.Contains(x.Id))
            .Select(x => new { x.Id, x.SinhVien.MaSV, x.SinhVien.HoTen }).ToDictionaryAsync(x => x.Id, ct);
        var hdInfo = hds.ToDictionary(x => x.Id, x => x.MaHD);
        var phongInfo = phong.ToDictionary(x => x.Id, x => x.Ten);

        var items = suats.Select(s => new LichBaoVeItem(0, s.HoiDongId, hdInfo[s.HoiDongId], s.SVTrongDotId,
            svInfo[s.SVTrongDotId].MaSV, svInfo[s.SVTrongDotId].HoTen, s.PhongBaoVeId, phongInfo[s.PhongBaoVeId],
            s.Ngay, s.Ca, s.ThuTu, TrangThaiLichBaoVe.DuKien)).ToList();
        var daXep = suats.Select(s => s.SVTrongDotId).ToHashSet();
        var chuaXep = maSv.Values.Where(x => !daXep.Contains(x.SVTrongDotId)).Select(x => x.MaSV).ToList();
        return new LichGoiYKetQua(items, chuaXep);
    }

    public async Task<IReadOnlyList<LichBaoVeItem>> LuuAsync(long dotId, LuuLichBaoVeRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.LichBaoVeXep, ct);
        var dot = await LayDotAsync(dotId, ct);
        if (dot.TrangThai == TrangThaiDot.Dong) throw Loi("UPM_DOT_DA_DONG", "Đợt đã đóng, không xếp lịch.");
        if (r.Suats is null || r.Suats.Count == 0) throw Loi("UPM_LICH_RONG", "Lịch cần lưu không được rỗng.");
        if (r.Suats.Select(x => x.SVTrongDotId).Distinct().Count() != r.Suats.Count)
            throw Loi("UPM_LICH_SV_TRUNG", "Một sinh viên chỉ được xếp một buổi bảo vệ.");

        var hdIds = r.Suats.Select(x => x.HoiDongId).Distinct().ToList();
        var hds = (await HoiDongSanSangAsync(dot, hdIds, ct)).ToDictionary(x => x.Id);
        if (hds.Count != hdIds.Count)
            throw Loi("UPM_LICH_HOI_DONG_CHUA_SAN_SANG", "Có Hội đồng không thuộc đợt, chưa có QĐ hoặc không trong phạm vi.");

        var phongIds = r.Suats.Select(x => x.PhongBaoVeId).Distinct().ToList();
        var phong = (await PhongSanSangAsync(dot, phongIds, ct)).ToDictionary(x => x.Id);
        if (phong.Count != phongIds.Count) throw Loi("UPM_LICH_PHONG_KHONG_HOP_LE", "Có phòng không thuộc cơ sở của đợt hoặc không còn sử dụng.");

        var svIds = r.Suats.Select(x => x.SVTrongDotId).ToList();
        var svRows = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dot.Id && svIds.Contains(x.Id))
            .Select(x => new { x.Id, x.TrangThai, x.SinhVien.MaSV, x.SinhVien.KhoaHoc }).ToListAsync(ct);
        if (svRows.Count != svIds.Count) throw Loi("UPM_LICH_SV_KHONG_THUOC_DOT", "Có sinh viên không thuộc đợt.");
        var sai = svRows.FirstOrDefault(x => x.TrangThai != TrangThaiSVTrongDot.DUOC_BAO_VE);
        if (sai is not null) throw Loi("UPM_LICH_SV_CHUA_DU_DIEU_KIEN", $"Sinh viên {sai.MaSV} chưa ở trạng thái đủ điều kiện bảo vệ.");
        var daCoLich = await db.LichBaoVe.AsNoTracking().Where(x => svIds.Contains(x.SVTrongDotId)).Select(x => x.SVTrongDotId).ToListAsync(ct);
        if (daCoLich.Count > 0) throw Loi("UPM_LICH_SV_DA_CO_LICH", "Có sinh viên đã có lịch bảo vệ.");

        // E05 theo buổi: lịch đã có của đợt + các suất trong yêu cầu.
        var gvTheoHd = await GiangVienTheoHoiDongAsync(dot.Id, ct);
        var thanhVienTheo = await ThanhVienChucDanhTheoHoiDongAsync(dot.Id, ct);
        var svTheoId = svRows.ToDictionary(x => x.Id);
        var thamSoTheoKhoa = new Dictionary<int, ThamSoQuyChe>();
        var dangCo =(await db.LichBaoVe.AsNoTracking().Where(x => x.HoiDong.DotId == dot.Id)
                .Select(x => new { x.HoiDongId, x.PhongBaoVeId, x.NgayBaoVe, x.Ca }).Distinct().ToListAsync(ct))
            .Select(x => new SlotBaoVe(x.HoiDongId, x.PhongBaoVeId, x.NgayBaoVe, x.Ca, gvTheoHd[x.HoiDongId]))
            .ToList();

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var s in r.Suats.OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.HoiDongId).ThenBy(x => x.ThuTu))
        {
            if (s.Ca < 1 || s.ThuTu < 1) throw Loi("UPM_LICH_CA_KHONG_HOP_LE", "Ca và thứ tự phải từ 1 trở lên.");
            var buoiKhacPhong = dangCo.Any(x => x.HoiDongId == s.HoiDongId && x.Ngay == s.NgayBaoVe && x.Ca == s.Ca && x.PhongBaoVeId != s.PhongBaoVeId);
            if (buoiKhacPhong) throw Loi("UPM_E05_HOI_DONG_NHIEU_PHONG", $"Hội đồng {hds[s.HoiDongId].MaHD} đã có buổi khác phòng trong ca {s.Ca} ngày {s.NgayBaoVe:dd/MM/yyyy}.");

            // Quy chế theo KHÓA của từng SV (khóa khác có thể khác RuleSet): thành phần HĐ phải thỏa RuleSet của SV.
            var sv = svTheoId[s.SVTrongDotId];
            if (!thamSoTheoKhoa.TryGetValue(sv.KhoaHoc, out var thamSo))
            {
                thamSo = await ThamSoTheoKhoaAsync(sv.KhoaHoc, ct);
                thamSoTheoKhoa[sv.KhoaHoc] = thamSo;
            }
            var e01 = HoiDongRules.KiemTraThanhPhan(thanhVienTheo[s.HoiDongId], thamSo);
            if (!e01.Dat)
                throw Loi("UPM_E01_RULESET_SV", $"Hội đồng {hds[s.HoiDongId].MaHD} không đạt quy chế của sinh viên {sv.MaSV} (khóa {sv.KhoaHoc}): {e01.LyDo}");

            var moi = new SlotBaoVe(s.HoiDongId, s.PhongBaoVeId, s.NgayBaoVe, s.Ca, gvTheoHd[s.HoiDongId]);
            var kq = LichBaoVeRules.KiemTraTrungLich(moi, dangCo);
            if (!kq.Dat) throw Loi("UPM_E05_TRUNG_LICH", $"Hội đồng {hds[s.HoiDongId].MaHD}, ngày {s.NgayBaoVe:dd/MM/yyyy} ca {s.Ca}: {kq.LyDo}");
            dangCo.Add(moi);

            db.LichBaoVe.Add(new LichBaoVe
            {
                HoiDongId = s.HoiDongId,
                SVTrongDotId = s.SVTrongDotId,
                PhongBaoVeId = s.PhongBaoVeId,
                NgayBaoVe = s.NgayBaoVe,
                Ca = s.Ca,
                ThuTu = s.ThuTu,
                TrangThai = TrangThaiLichBaoVe.DuKien,
            });
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return await DanhSachAsync(dot.Id, ct);
    }

    public async Task<LichBaoVeItem> DoiLichAsync(long lichId, DoiLichRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.LichBaoVeXep, ct);
        var lich = await db.LichBaoVe.Include(x => x.HoiDong).Include(x => x.SVTrongDot).ThenInclude(x => x.SinhVien)
            .SingleOrDefaultAsync(x => x.Id == lichId, ct)
            ?? throw Loi("UPM_LICH_NOT_FOUND", "Không tìm thấy lịch bảo vệ trong phạm vi được phép.");
        var dot = await LayDotAsync(lich.HoiDong.DotId, ct);
        if (dot.TrangThai == TrangThaiDot.Dong) throw Loi("UPM_DOT_DA_DONG", "Đợt đã đóng, không dời lịch.");
        if (lich.TrangThai != TrangThaiLichBaoVe.DuKien)
            throw Loi("UPM_LICH_KHONG_DOI_DUOC", "Chỉ dời được buổi đang ở trạng thái dự kiến.");
        if (lich.HoiDong.TrangThai is TrangThaiHoiDong.DaMoPhien or TrangThaiHoiDong.DaChot)
            throw Loi("UPM_LICH_DA_MO_PHIEN", "Hội đồng đã mở phiên, không dời lịch.");
        if (r.Ca < 1) throw Loi("UPM_LICH_CA_KHONG_HOP_LE", "Ca phải từ 1 trở lên.");
        if ((await PhongSanSangAsync(dot, [r.PhongBaoVeId], ct)).Count == 0)
            throw Loi("UPM_LICH_PHONG_KHONG_HOP_LE", "Phòng không thuộc cơ sở của đợt hoặc không còn sử dụng.");

        // E01 theo quy chế khóa của SV: kiểm lại ở server, không tin giao diện.
        var sv = lich.SVTrongDot.SinhVien;
        var thamSo = await ThamSoTheoKhoaAsync(sv.KhoaHoc, ct);
        var thanhVienTheo = await ThanhVienChucDanhTheoHoiDongAsync(dot.Id, ct);
        var e01 = HoiDongRules.KiemTraThanhPhan(thanhVienTheo[lich.HoiDongId], thamSo);
        if (!e01.Dat)
            throw Loi("UPM_E01_RULESET_SV", $"Hội đồng {lich.HoiDong.MaHD} không đạt quy chế của sinh viên {sv.MaSV} (khóa {sv.KhoaHoc}): {e01.LyDo}");

        // E05 theo buổi: các buổi khác của đợt (loại trừ chính buổi đang dời).
        var gvTheoHd = await GiangVienTheoHoiDongAsync(dot.Id, ct);
        var dangCo = (await db.LichBaoVe.AsNoTracking().Where(x => x.HoiDong.DotId == dot.Id && x.Id != lichId)
                .Select(x => new { x.HoiDongId, x.PhongBaoVeId, x.NgayBaoVe, x.Ca }).Distinct().ToListAsync(ct))
            .Select(x => new SlotBaoVe(x.HoiDongId, x.PhongBaoVeId, x.NgayBaoVe, x.Ca, gvTheoHd[x.HoiDongId]))
            .ToList();
        if (dangCo.Any(x => x.HoiDongId == lich.HoiDongId && x.Ngay == r.NgayBaoVe && x.Ca == r.Ca && x.PhongBaoVeId != r.PhongBaoVeId))
            throw Loi("UPM_E05_HOI_DONG_NHIEU_PHONG",
                $"Hội đồng {lich.HoiDong.MaHD} đã có buổi khác phòng trong ca {r.Ca} ngày {r.NgayBaoVe:dd/MM/yyyy}.");
        var moi = new SlotBaoVe(lich.HoiDongId, r.PhongBaoVeId, r.NgayBaoVe, r.Ca, gvTheoHd[lich.HoiDongId]);
        var kq = LichBaoVeRules.KiemTraTrungLich(moi, dangCo);
        if (!kq.Dat) throw Loi("UPM_E05_TRUNG_LICH", $"Hội đồng {lich.HoiDong.MaHD}, ngày {r.NgayBaoVe:dd/MM/yyyy} ca {r.Ca}: {kq.LyDo}");

        lich.NgayBaoVe = r.NgayBaoVe;
        lich.Ca = r.Ca;
        lich.PhongBaoVeId = r.PhongBaoVeId;
        await db.SaveChangesAsync(ct);

        return await db.LichBaoVe.AsNoTracking().Where(x => x.Id == lichId)
            .Select(x => new LichBaoVeItem(x.Id, x.HoiDongId, x.HoiDong.MaHD, x.SVTrongDotId, x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen, x.PhongBaoVeId, x.PhongBaoVe.TenPhong, x.NgayBaoVe, x.Ca, x.ThuTu, x.TrangThai,
                x.MinhChungVangFileId != null && x.TrangThai == TrangThaiLichBaoVe.DuKien))
            .SingleAsync(ct);
    }

    public async Task<byte[]> XuatPdfHoiDongAsync(long hoiDongId, CancellationToken ct = default)
    {
        var hdQuery = await scope.LocAsync(db.HoiDong.AsNoTracking(), ct: ct);
        var hd = await hdQuery.SingleOrDefaultAsync(x => x.Id == hoiDongId, ct)
            ?? throw Loi("UPM_HOI_DONG_NOT_FOUND", "Không tìm thấy Hội đồng trong phạm vi được phép.");
        var dot = await db.DotDATN.AsNoTracking().SingleAsync(x => x.Id == hd.DotId, ct);

        var dong = await db.LichBaoVe.AsNoTracking().Where(x => x.HoiDongId == hd.Id)
            .OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.ThuTu)
            .Select(x => new LichBaoVePdfDong(x.NgayBaoVe, x.Ca, x.ThuTu, x.PhongBaoVe.TenPhong, x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen))
            .ToListAsync(ct);

        return pdf.DungLichBaoVe(new LichBaoVePdfDuLieu(dot.TenDot, dot.NamHoc, hd.MaHD, hd.TenHD, dong));
    }

    // ------------------------------------------------------------------ Trợ giúp

    private sealed record HdSanSang(long Id, string MaHD, long? BoMonChuTichId, IReadOnlyCollection<long> GiangVienIds);

    private sealed record PhongSanSang(long Id, string Ten);

    private sealed record SvSanSang(long SVTrongDotId, string MaSV, long? BoMonGVHDId);

    /// <summary>Hội đồng của đợt đã có QĐ (không còn Nhap), còn trong phạm vi, kèm thành viên còn hiệu lực.</summary>
    private async Task<List<HdSanSang>> HoiDongSanSangAsync(DotDATN dot, IReadOnlyList<long> hoiDongIds, CancellationToken ct)
    {
        var hdQuery = await scope.LocAsync(db.HoiDong.AsNoTracking(), ct: ct);
        var hds = await hdQuery.Where(x => x.DotId == dot.Id && x.TrangThai != TrangThaiHoiDong.Nhap && hoiDongIds.Contains(x.Id))
            .Select(x => new { x.Id, x.MaHD }).ToListAsync(ct);
        if (hds.Count == 0) return [];

        var ids = hds.Select(x => x.Id).ToList();
        var tvs = await db.ThanhVienHoiDong.AsNoTracking().Where(x => ids.Contains(x.HoiDongId))
            .Select(x => new { x.Id, x.HoiDongId, x.GiangVienId, x.ChucDanh, BoMonId = x.GiangVien.BoMonId, x.ThayTheChoId })
            .ToListAsync(ct);
        var thayThe = tvs.Where(x => x.ThayTheChoId is not null).Select(x => x.ThayTheChoId!.Value).ToHashSet();

        return hds.Select(hd =>
        {
            var hieuLuc = tvs.Where(x => x.HoiDongId == hd.Id && !thayThe.Contains(x.Id)).ToList();
            var chuTich = hieuLuc.FirstOrDefault(x => x.ChucDanh == ChucDanhHoiDong.ChuTich);
            return new HdSanSang(hd.Id, hd.MaHD, chuTich?.BoMonId, hieuLuc.Select(x => x.GiangVienId).ToList());
        }).ToList();
    }

    private async Task<List<PhongSanSang>> PhongSanSangAsync(DotDATN dot, IReadOnlyList<long> phongIds, CancellationToken ct) =>
        await db.PhongBaoVe.AsNoTracking()
            .Where(x => x.CoSoId == dot.CoSoId && x.ConSuDung && phongIds.Contains(x.Id))
            .Select(x => new PhongSanSang(x.Id, x.TenPhong)).ToListAsync(ct);

    /// <summary>SV DUOC_BAO_VE chưa có lịch, kèm bộ môn của GVHD còn hiệu lực (để ưu tiên Hội đồng cùng bộ môn).</summary>
    private async Task<List<SVChoXepLich>> SVChoXepAsync(long dotId, CancellationToken ct)
    {
        var rows = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && x.TrangThai == TrangThaiSVTrongDot.DUOC_BAO_VE && !db.LichBaoVe.Any(l => l.SVTrongDotId == x.Id))
            .Select(x => new SvSanSang(x.Id, x.SinhVien.MaSV,
                db.PhanCong.Where(p => p.SVTrongDotId == x.Id && p.VaiTro == VaiTroPhanCong.GVHD && p.NgayKetThuc == null)
                    .Select(p => (long?)p.GiangVien.BoMonId).FirstOrDefault()))
            .ToListAsync(ct);
        return rows.Select(x => new SVChoXepLich(x.SVTrongDotId, x.MaSV, x.BoMonGVHDId)).ToList();
    }

    /// <summary>Thành viên còn hiệu lực (GV + chức danh) của mọi Hội đồng trong đợt – để kiểm E01 theo RuleSet của SV.</summary>
    private async Task<Dictionary<long, IReadOnlyList<(long GiangVienId, ChucDanhHoiDong ChucDanh)>>> ThanhVienChucDanhTheoHoiDongAsync(long dotId, CancellationToken ct)
    {
        var tvs = await db.ThanhVienHoiDong.AsNoTracking().Where(x => x.HoiDong.DotId == dotId)
            .Select(x => new { x.Id, x.HoiDongId, x.GiangVienId, x.ChucDanh, x.ThayTheChoId }).ToListAsync(ct);
        var thayThe = tvs.Where(x => x.ThayTheChoId is not null).Select(x => x.ThayTheChoId!.Value).ToHashSet();
        return tvs.Where(x => !thayThe.Contains(x.Id)).GroupBy(x => x.HoiDongId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<(long, ChucDanhHoiDong)>)g.Select(x => (x.GiangVienId, x.ChucDanh)).ToList());
    }

    /// <summary>RuleSet của một khóa (theo RuleSetKhoaHoc, cùng cách chọn như xét bảo vệ) → ngưỡng số thành viên.</summary>
    private Task<ThamSoQuyChe> ThamSoTheoKhoaAsync(int khoaHoc, CancellationToken ct) =>
        RuleSetTheoKhoa.ThamSoAsync(db, khoaHoc, ct);

    /// <summary>Giảng viên còn hiệu lực của MỌI Hội đồng trong đợt (để kiểm trùng GV với các buổi đã có lịch).</summary>
    private async Task<Dictionary<long, IReadOnlyCollection<long>>> GiangVienTheoHoiDongAsync(long dotId, CancellationToken ct)
    {
        var tvs = await db.ThanhVienHoiDong.AsNoTracking().Where(x => x.HoiDong.DotId == dotId)
            .Select(x => new { x.Id, x.HoiDongId, x.GiangVienId, x.ThayTheChoId }).ToListAsync(ct);
        var thayThe = tvs.Where(x => x.ThayTheChoId is not null).Select(x => x.ThayTheChoId!.Value).ToHashSet();
        return tvs.Where(x => !thayThe.Contains(x.Id)).GroupBy(x => x.HoiDongId)
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<long>)g.Select(x => x.GiangVienId).ToList());
    }

    /// <summary>Đợt lọc qua IScopeFilter.</summary>
    private async Task<DotDATN> LayDotAsync(long dotId, CancellationToken ct)
    {
        var query = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        return await query.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw Loi("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");
    }

    private async Task KiemTraQuyenAsync(string permission, CancellationToken ct)
    {
        var current = await quyen.LayAsync(ct);
        if (!current.CoQuyen(permission)) throw Loi("UPM_PERMISSION_DENIED", "Bạn không có quyền thực hiện thao tác này.");
    }

    private static DomainException Loi(string code, string message) => new(code, message);
}
