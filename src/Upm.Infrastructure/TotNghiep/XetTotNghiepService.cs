using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.PhanQuyen;
using Upm.Application.TotNghiep;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.HoiDongBaoVe;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.TotNghiep;

/// <summary>
/// Danh sách SV đủ điều kiện đẩy xét tốt nghiệp (Phần 13.2 · G01, G02). GPA: GPA chính thức của QLĐT (ThongTinTienDoSV) nếu có,
/// không thì GPA tích lũy của bản chụp xét gần nhất. Đợt lấy qua IScopeFilter.
/// </summary>
public sealed class XetTotNghiepService(UpmDbContext db, IScopeFilter scope, ICurrentUser currentUser, IClock clock) : IXetTotNghiepService
{
    private static readonly TrangThaiSVTrongDot[] DaDatDeAn = [TrangThaiSVTrongDot.DAT, TrangThaiSVTrongDot.CHO_BAN_CUOI, TrangThaiSVTrongDot.HOAN_TAT];

    public async Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSachAsync(long dotId, CancellationToken ct = default)
    {
        var dotQuery = await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct);
        _ = await dotQuery.SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

        var svs = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && DaDatDeAn.Contains(x.TrangThai))
            .Select(x => new { x.Id, x.SinhVienId, x.SinhVien.MaSV, x.SinhVien.HoTen, x.SinhVien.KhoaHoc, x.CTDT.TongTCYeuCau })
            .ToListAsync(ct);
        var svIds = svs.Select(x => x.Id).ToList();
        // P2.1a: lần đẩy xét gần nhất của từng SV (null = chưa đẩy lần nào).
        var dayXetCuoi = await db.LuotDayXetSV.AsNoTracking()
            .Where(x => svIds.Contains(x.SVTrongDotId))
            .GroupBy(x => x.SVTrongDotId)
            .Select(g => new { SVTrongDotId = g.Key, ThoiDiem = g.Max(x => x.LuotDayXet.ThoiDiem) })
            .ToDictionaryAsync(x => x.SVTrongDotId, x => x.ThoiDiem, ct);
        var svSinhVienIds = svs.Select(x => x.SinhVienId).ToList();

        var gpaChinhThuc = await db.ThongTinTienDoSV.AsNoTracking()
            .Where(x => svSinhVienIds.Contains(x.SinhVienId) && x.GpaChinhThuc != null)
            .Select(x => new { x.SinhVienId, Gpa = x.GpaChinhThuc!.Value })
            .ToDictionaryAsync(x => x.SinhVienId, x => x.Gpa, ct);
        // G03 (chỉ cảnh báo): trạng thái chứng chỉ từ QLĐT; SV chưa có dòng ThongTinTienDoSV coi như chưa có dữ liệu.
        var chungChi = await db.ThongTinTienDoSV.AsNoTracking()
            .Where(x => svSinhVienIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVienId, x.ChungChiNgoaiNgu, x.ChungChiGDQP, x.ChungChiGDTC })
            .ToDictionaryAsync(x => x.SinhVienId, ct);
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

        // G05 (chỉ gợi ý): TC học lại = tổng TC của học phần có lần học > 1 (mỗi học phần tính một lần),
        // kỷ luật của SV, số TC CTĐT. Lấy theo lô để tránh truy vấn từng SV.
        var tcHocLai = (await db.BangDiem.AsNoTracking()
            .Where(x => svSinhVienIds.Contains(x.SinhVienId) && x.LanHoc > 1)
            .Select(x => new { x.SinhVienId, x.HocPhanId, x.HocPhan.SoTC })
            .ToListAsync(ct))
            .GroupBy(x => x.SinhVienId)
            .ToDictionary(g => g.Key, g => g.GroupBy(y => y.HocPhanId).Sum(h => h.First().SoTC));
        var kyLuat = (await db.KyLuatSV.AsNoTracking()
            .Where(x => svSinhVienIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVienId, x.MucKyLuat, x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu })
            .ToListAsync(ct))
            .GroupBy(x => x.SinhVienId)
            .ToDictionary(g => g.Key, g => g.Select(x => new KyLuat(
                Enum.TryParse<MucKyLuat>(x.MucKyLuat, true, out var muc) ? muc : MucKyLuat.KhienTrach,
                x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu)).ToList());
        // D11/Phần 13.6: hồ sơ có kết luận vi phạm liêm chính (chỉ tác động khi RuleSet bật HaHangKhiViPhamLiemChinh).
        var viPhamLiemChinh = (await db.HoSoLiemChinh.AsNoTracking()
            .Where(x => svIds.Contains(x.SVTrongDotId) && x.CoViPham == true)
            .Select(x => x.SVTrongDotId)
            .ToListAsync(ct)).ToHashSet();

        var ketQua = new List<DuKienTotNghiepItem>();
        foreach (var sv in svs.OrderBy(x => x.MaSV))
        {
            var ruleSet = await RuleSetTheoKhoa.RuleSetAsync(db, sv.KhoaHoc, ct);
            var gpa = gpaChinhThuc.TryGetValue(sv.SinhVienId, out var chinhThuc) ? chinhThuc
                : gpaSnapshot.TryGetValue(sv.Id, out var tichLuy) ? tichLuy : 0m;
            var ts = ThamSoQuyChe.Tu(ruleSet);
            var gpaKq = XetTotNghiep.KiemTraGpa(gpa, ts);
            var daNop = coBanCuoi.Contains(sv.Id);
            var banCuoiKq = XetTotNghiep.KiemTraBanCuoi(daNop, ts);

            var lyDo = new List<string>();
            if (!gpaKq.Dat) lyDo.Add(gpaKq.LyDo);
            if (!banCuoiKq.Dat) lyDo.Add(banCuoiKq.LyDo);

            // G05: xếp loại theo GPA cuối và gợi ý hạ hạng (chỉ gợi ý, không chặn). Thiếu TC CTĐT thì không gợi ý.
            var xepLoai = XetTotNghiep.XepLoaiTheoGpa(gpa, ts);
            var dsKyLuat = kyLuat.TryGetValue(sv.SinhVienId, out var kl) ? kl : new List<KyLuat>();
            var tcLai = tcHocLai.TryGetValue(sv.SinhVienId, out var tc) ? tc : 0;
            var xepLoaiGoiY = xepLoai;
            var canCuGoiY = new List<string>();
            if (sv.TongTCYeuCau > 0)
            {
                var hh = XetTotNghiep.HaHang(new HoSoXetHaHang(xepLoai, tcLai, sv.TongTCYeuCau, dsKyLuat, viPhamLiemChinh.Contains(sv.Id)), ts);
                xepLoaiGoiY = hh.XepLoaiSauXet;
                canCuGoiY.AddRange(hh.CanCu);
            }
            var cc = chungChi.GetValueOrDefault(sv.SinhVienId);
            var canhBao = XetTotNghiep.CanhBaoChungChi(cc?.ChungChiNgoaiNgu, cc?.ChungChiGDQP, cc?.ChungChiGDTC);
            ketQua.Add(new DuKienTotNghiepItem(sv.Id, sv.MaSV, sv.HoTen, LamTron.Gpa(gpa), gpaKq.Dat, daNop, lyDo.Count == 0, lyDo,
                xepLoai, xepLoaiGoiY, canCuGoiY, canhBao, dayXetCuoi.TryGetValue(sv.Id, out var ngayDayXet) ? ngayDayXet : null));
        }
        return ketQua;
    }

    /// <summary>
    /// P2.1a: ghi một lượt đẩy xét. Chỉ SV đủ điều kiện (G01/G02) trong đợt thuộc phạm vi mới được đẩy; SV đã đẩy
    /// trước đó chỉ đẩy lại khi người dùng xác nhận. Không đổi trạng thái hồ sơ.
    /// </summary>
    public async Task<LuotDayXetItem> DayXetAsync(long dotId, DayXetRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var ids = (request.SVTrongDotIds ?? []).Distinct().ToList();
        if (ids.Count == 0) throw new DomainException("UPM_DAY_XET_CHUA_CHON", "Chưa chọn sinh viên nào để đẩy xét.");

        var danhSach = await DanhSachAsync(dotId, ct);
        var dong = danhSach.Where(x => ids.Contains(x.SVTrongDotId)).ToList();
        if (dong.Count != ids.Count)
            throw new DomainException("UPM_DAY_XET_NGOAI_DOT", "Có sinh viên không thuộc danh sách xét tốt nghiệp của đợt này.");

        var khongDuDk = dong.Where(x => !x.DuDieuKienDayXet).Select(x => x.MaSV).ToList();
        if (khongDuDk.Count > 0)
            throw new DomainException("UPM_DAY_XET_KHONG_DU_DK",
                $"Sinh viên chưa đủ điều kiện đẩy xét: {string.Join(", ", khongDuDk)}.");

        var daDay = dong.Where(x => x.DaDayXet).Select(x => x.MaSV).ToList();
        if (daDay.Count > 0 && !request.XacNhanDayLai)
            throw new DomainException("UPM_DAY_XET_DA_DAY",
                $"Sinh viên đã được đẩy xét trước đó: {string.Join(", ", daDay)}. Xác nhận đẩy lại để tiếp tục.");

        var nguoi = currentUser.TaiKhoanId ?? throw new DomainException("UPM_CHUA_DANG_NHAP", "Cần đăng nhập.");
        var luot = new LuotDayXet
        {
            DotId = dotId,
            ThoiDiem = clock.Now.UtcDateTime,
            NguoiDayId = nguoi,
            SoSinhVien = ids.Count,
        };
        foreach (var id in ids) luot.SinhViens.Add(new LuotDayXetSV { SVTrongDotId = id });
        db.LuotDayXet.Add(luot);
        await db.SaveChangesAsync(ct);

        var tenNguoi = await db.TaiKhoan.AsNoTracking().Where(x => x.Id == nguoi).Select(x => x.TenDangNhap).SingleAsync(ct);
        return new LuotDayXetItem(luot.Id, luot.ThoiDiem, tenNguoi, luot.SoSinhVien);
    }

    /// <summary>P2.1a: các lượt đẩy xét của đợt (phạm vi theo đợt), mới nhất trước.</summary>
    public async Task<IReadOnlyList<LuotDayXetItem>> DanhSachLuotAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await (await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct)).AnyAsync(x => x.Id == dotId, ct);
        if (!dot) throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");
        return await (await scope.LocAsync(db.LuotDayXet.AsNoTracking(), ct: ct))
            .Where(x => x.DotId == dotId)
            .OrderByDescending(x => x.ThoiDiem).ThenByDescending(x => x.Id)
            .Select(x => new LuotDayXetItem(x.Id, x.ThoiDiem, x.NguoiDay.TenDangNhap, x.SoSinhVien))
            .ToListAsync(ct);
    }
}
