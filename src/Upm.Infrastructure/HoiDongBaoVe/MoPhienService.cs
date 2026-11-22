using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upm.Application.Abstractions;
using Upm.Application.Files;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.PhanQuyen;
using Upm.Application.TienDo;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Domain.Rules;
using Upm.Infrastructure.Files;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.TienDo;

namespace Upm.Infrastructure.HoiDongBaoVe;

/// <summary>
/// UC-4 · Mở phiên bảo vệ và ghi vắng (Phần 11.5). Mở phiên: E02 (quorum), E01, E08 (trực tuyến), rồi kiểm lại K1
/// của từng SV TẠI NGÀY BẢO VỆ (E12 → T15, rút khỏi lịch). Mỗi SV được xét riêng (D15).
/// </summary>
public sealed class MoPhienService(
    UpmDbContext db,
    IScopeFilter scope,
    IQuyenHienTai quyen,
    IWorkflowService workflow,
    IClock clock,
    Upm.Application.LichHocKyDaoTao.ILichHocKyNguon lichNguon,
    ITruyCapTepService truyCap,
    IHoiDongService hoiDong,
    ICurrentUser currentUser,
    IFileStorage files,
    IOptions<TepOptions> tepOptions) : IMoPhienService
{
    public async Task<MoPhienKetQua> MoPhienAsync(long hoiDongId, MoPhienRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        var hd = await LayHoiDongMoPhienAsync(hoiDongId, ct);
        if (hd.TrangThai == TrangThaiHoiDong.DaMoPhien) throw Loi("UPM_HOI_DONG_DA_MO_PHIEN", "Hội đồng đã mở phiên.");
        if (hd.TrangThai != TrangThaiHoiDong.DaDuyet)
            throw Loi("UPM_HOI_DONG_CHUA_CO_QUYET_DINH", "Hội đồng cần có quyết định thành lập trước khi mở phiên.");

        // Điểm danh: thành viên không có trong danh sách = vắng.
        var tvs = await db.ThanhVienHoiDong.Where(x => x.HoiDongId == hd.Id).ToListAsync(ct);
        var idThayThe = tvs.Where(x => x.ThayTheChoId is not null).Select(x => x.ThayTheChoId!.Value).ToHashSet();
        var hieuLuc = tvs.Where(x => !idThayThe.Contains(x.Id)).ToList();
        var thamDu = r.ThamDu?.ToDictionary(x => x.ThanhVienId, x => x.CoMat) ?? [];
        if (thamDu.Keys.Any(k => hieuLuc.All(t => t.Id != k)))
            throw Loi("UPM_HOI_DONG_THANH_VIEN_KHONG_HIEU_LUC", "Có thành viên điểm danh không còn hiệu lực trong Hội đồng.");
        foreach (var tv in hieuLuc) tv.CoMat = thamDu.GetValueOrDefault(tv.Id);

        // E01 + E02 (quorum theo vai trò): TinhDiemDATN.KiemTraMoPhien.
        var ts = await ThamSoHoiDongAsync(ct);
        var chamDiem = new HoiDongChamDiem(hd.HinhThuc, hd.LinkGhiHinh,
            hieuLuc.Select(x => new ThanhVienChamDiem(x.Id, x.ChucDanh, x.CoMat, null, x.DongYTrucTuyen)).ToList());
        var mo = TinhDiemDATN.KiemTraMoPhien(chamDiem, ts);
        if (!mo.Dat)
            throw Loi("UPM_E02_KHONG_DU_NGUOI", string.Join(" ", mo.CacLuat.Where(x => !x.Dat).Select(x => x.LyDo)));

        // E08: bảo vệ trực tuyến phải đủ điều kiện (≥ 3 TV, tất cả đồng ý, có link) mới mở phiên.
        var truyen = HoiDongRules.KiemTraCauHinhTrucTuyen(hd.HinhThuc, hd.LinkGhiHinh, hieuLuc.Select(x => x.DongYTrucTuyen).ToList());
        if (!truyen.Dat) throw Loi("UPM_E08_TRUC_TUYEN_CHUA_DU", truyen.LyDo);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var lichs = await db.LichBaoVe.Include(x => x.SVTrongDot).ThenInclude(x => x.SinhVien)
            .Where(x => x.HoiDongId == hd.Id && x.TrangThai == TrangThaiLichBaoVe.DuKien)
            .OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.ThuTu).ToListAsync(ct);

        var ketQua = new List<MoPhienSvItem>();
        foreach (var lich in lichs)
        {
            var hoSo = lich.SVTrongDot;
            var kyLuat = await KyLuatCuaSvAsync(hoSo.SinhVienId, ct);
            var k1 = MoPhienRules.KiemTraK1TaiNgayBaoVe(kyLuat, lich.NgayBaoVe);
            if (k1.Dat)
            {
                ketQua.Add(new MoPhienSvItem(hoSo.Id, hoSo.SinhVien.MaSV, "GIU_LICH", null));
                continue;
            }

            // E12: K1 ✘ tại ngày bảo vệ → ghi snapshot (workflow đọc K1 từ đây), rút khỏi lịch, T15.
            await GhiSnapshotK1Async(hoSo.Id, lich.NgayBaoVe, ct);
            db.LichBaoVe.Remove(lich);
            await db.SaveChangesAsync(ct);
            await workflow.TransitionHeThongAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
                MaChuyen: "T15", LyDo: Cat($"E12: {k1.LyDo}")), ct);
            ketQua.Add(new MoPhienSvItem(hoSo.Id, hoSo.SinhVien.MaSV, "RUT_KHOI_LICH_E12", k1.LyDo));
        }

        hd.TrangThai = TrangThaiHoiDong.DaMoPhien;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var item = (await hoiDong.DanhSachAsync(hd.DotId, ct)).Single(x => x.Id == hd.Id);
        return new MoPhienKetQua(item, ketQua);
    }

    public async Task<MoPhienSvItem> GhiVangAsync(long lichBaoVeId, GhiVangRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.HoiDongMoPhien, ct);
        var lichQuery = await scope.LocAsync(db.LichBaoVe.AsQueryable(), ct: ct);
        var lich = await lichQuery.Include(x => x.HoiDong).Include(x => x.SVTrongDot).ThenInclude(x => x.SinhVien)
            .SingleOrDefaultAsync(x => x.Id == lichBaoVeId, ct)
            ?? throw Loi("UPM_LICH_NOT_FOUND", "Không tìm thấy lịch bảo vệ trong phạm vi được phép.");
        if (lich.TrangThai != TrangThaiLichBaoVe.DuKien) throw Loi("UPM_VANG_TRANG_THAI_KHONG_HOP_LE", "Lịch này đã được ghi nhận kết quả.");
        if (lich.HoiDong.TrangThai != TrangThaiHoiDong.DaMoPhien) throw Loi("UPM_HOI_DONG_CHUA_MO_PHIEN", "Hội đồng chưa mở phiên.");

        var hoSo = lich.SVTrongDot;
        var dot = await db.DotDATN.AsNoTracking().SingleAsync(x => x.Id == hoSo.DotId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (r.CoLyDo)
        {
            // E06: lý do + minh chứng (qua kiểm quyền tệp), nộp trong N ngày làm việc (RuleSet của khóa SV) kể từ ngày bảo vệ → T16.
            if (string.IsNullOrWhiteSpace(r.LyDo) || r.MinhChungTepId is null)
                throw Loi("UPM_E06_THIEU_MINH_CHUNG", "Vắng có lý do cần ghi lý do và tệp minh chứng.");
            if (lich.MinhChungVangFileId is not null)
                throw Loi("UPM_MINH_CHUNG_DANG_CHO_DUYET", "Lịch đã có minh chứng do SV nộp: hãy duyệt minh chứng thay vì ghi vắng thủ công.");
            await truyCap.KiemTraQuyenLichBaoVeAsync(lich.Id, ct);
            var tepId = r.MinhChungTepId.Value;
            await truyCap.KiemTraGanTepAsync(tepId, lich.HoiDong.CoSoId, ct);
            if (await db.LichBaoVe.AnyAsync(x => x.MinhChungVangFileId == tepId && x.Id != lich.Id, ct))
                throw Loi("UPM_TEP_DA_GAN", "Tệp minh chứng này đã gắn với lịch bảo vệ khác.");
            var ts = await RuleSetTheoKhoa.ThamSoAsync(db, hoSo.SinhVien.KhoaHoc, ct);
            var han = MoPhienRules.HanNopMinhChung(lich.NgayBaoVe, ts.SoNgayNopMinhChungVang);
            if (clock.Today > han)
                throw Loi("UPM_E06_QUA_HAN_MINH_CHUNG", $"Quá hạn nộp minh chứng ({ts.SoNgayNopMinhChungVang} ngày làm việc, đến {han:dd/MM/yyyy}).");

            lich.TrangThai = TrangThaiLichBaoVe.VangCoLyDo;
            lich.LyDoVang = Cat(r.LyDo.Trim());
            lich.MinhChungVangFileId = tepId;
            lich.NgayNopMinhChung = clock.Today;
            hoSo.NgayHanHoanBaoVe = await HanHoanBaoVeAsync(dot, ct);
            await db.SaveChangesAsync(ct);
            await workflow.TransitionAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
                MaChuyen: "T16", LyDo: Cat($"E06: vắng có lý do – bảo vệ bù. {r.LyDo}")), ct);
            await tx.CommitAsync(ct);
            return new MoPhienSvItem(hoSo.Id, hoSo.SinhVien.MaSV, "VANG_CO_LY_DO_E06", r.LyDo);
        }

        var ketQuaE07 = await GhiVangKhongLyDoAsync(lich, r.LyDo ?? "Vắng không lý do (E07).", ct);
        await tx.CommitAsync(ct);
        return ketQuaE07;
    }

    /// <summary>
    /// E06 (SV nộp): SV chính chủ tải minh chứng + lý do. Lưu tệp, NgayNopMinhChung = hôm nay (thời điểm nộp),
    /// kiểm hạn N ngày làm việc theo RuleSet của khóa SV. Lịch vẫn DuKien (chờ PĐT duyệt, xem DuyetMinhChungAsync).
    /// </summary>
    public async Task<MoPhienSvItem> NopMinhChungAsync(long lichBaoVeId, Stream file, string tenFile, string contentType,
        NopMinhChungRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(file);
        var lich = await db.LichBaoVe.Include(x => x.SVTrongDot).ThenInclude(x => x.SinhVien)
            .SingleOrDefaultAsync(x => x.Id == lichBaoVeId, ct)
            ?? throw Loi("UPM_LICH_NOT_FOUND", "Không tìm thấy lịch bảo vệ.");
        var hoSo = lich.SVTrongDot;
        if (currentUser.SinhVienId != hoSo.SinhVienId)
            throw Loi("UPM_PERMISSION_DENIED", "Chỉ sinh viên của lịch này được nộp minh chứng.");
        if (lich.TrangThai != TrangThaiLichBaoVe.DuKien)
            throw Loi("UPM_VANG_TRANG_THAI_KHONG_HOP_LE", "Lịch này đã được ghi nhận kết quả.");
        if (lich.MinhChungVangFileId is not null)
            throw Loi("UPM_MINH_CHUNG_DA_NOP", "Đã có minh chứng vắng đang chờ duyệt hoặc đã được ghi nhận.");
        if (string.IsNullOrWhiteSpace(request.LyDo))
            throw Loi("UPM_E06_THIEU_MINH_CHUNG", "Vắng có lý do cần ghi lý do và tệp minh chứng.");

        var today = clock.Today;
        var ts = await RuleSetTheoKhoa.ThamSoAsync(db, hoSo.SinhVien.KhoaHoc, ct);
        var han = MoPhienRules.HanNopMinhChung(lich.NgayBaoVe, ts.SoNgayNopMinhChungVang);
        if (today > han)
            throw Loi("UPM_E06_QUA_HAN_MINH_CHUNG", $"Quá hạn nộp minh chứng ({ts.SoNgayNopMinhChungVang} ngày làm việc, đến {han:dd/MM/yyyy}).");

        // Minh chứng vắng là tệp khác (giới hạn 20 MB), không phải quyển.
        var gioiHan = tepOptions.Value.GioiHan(LoaiTepTaiLen.TaiLieuKhac);
        var tepId = await TepUploadHelper.LuuAsync(db, files, gioiHan, file, tenFile, contentType, ct);
        lich.MinhChungVangFileId = tepId;
        lich.LyDoVang = Cat(request.LyDo.Trim());
        lich.NgayNopMinhChung = today;
        await db.SaveChangesAsync(ct);
        return new MoPhienSvItem(hoSo.Id, hoSo.SinhVien.MaSV, "MINH_CHUNG_CHO_DUYET", request.LyDo.Trim());
    }

    /// <summary>
    /// PĐT duyệt minh chứng SV đã nộp. Tệp phải do CHÍNH SV của lịch tải lên (NguoiTaoId = TaiKhoan của SV).
    /// Đồng ý → vắng có lý do, T16 (bảo vệ bù). Từ chối → giữ E07 (điểm 0 → KHONG_DAT → PHAI_LAM_LAI).
    /// </summary>
    public async Task<MoPhienSvItem> DuyetMinhChungAsync(long lichBaoVeId, DuyetMinhChungRequest r, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(r);
        await KiemTraQuyenAsync(Quyen.HoiDongMoPhien, ct);
        var lichQuery = await scope.LocAsync(db.LichBaoVe.AsQueryable(), ct: ct);
        var lich = await lichQuery.Include(x => x.HoiDong).Include(x => x.SVTrongDot).ThenInclude(x => x.SinhVien)
            .SingleOrDefaultAsync(x => x.Id == lichBaoVeId, ct)
            ?? throw Loi("UPM_LICH_NOT_FOUND", "Không tìm thấy lịch bảo vệ trong phạm vi được phép.");
        if (lich.TrangThai != TrangThaiLichBaoVe.DuKien || lich.MinhChungVangFileId is null)
            throw Loi("UPM_MINH_CHUNG_KHONG_CHO_DUYET", "Lịch này không có minh chứng đang chờ duyệt.");
        if (lich.HoiDong.TrangThai != TrangThaiHoiDong.DaMoPhien) throw Loi("UPM_HOI_DONG_CHUA_MO_PHIEN", "Hội đồng chưa mở phiên.");

        var hoSo = lich.SVTrongDot;
        var taiKhoanSv = await db.TaiKhoan.AsNoTracking().Where(x => x.SinhVienId == hoSo.SinhVienId)
            .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
        var nguoiTao = await db.TepDinhKem.AsNoTracking().Where(x => x.Id == lich.MinhChungVangFileId)
            .Select(x => x.NguoiTaoId).SingleAsync(ct);
        if (taiKhoanSv is null || nguoiTao != taiKhoanSv)
            throw Loi("UPM_TEP_KHONG_DUNG_NGUOI_NOP", "Minh chứng không do sinh viên của lịch này tải lên.");

        var dot = await db.DotDATN.AsNoTracking().SingleAsync(x => x.Id == hoSo.DotId, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!r.DongY)
        {
            var ketQuaE07 = await GhiVangKhongLyDoAsync(lich, Cat($"Minh chứng bị từ chối: {r.LyDo ?? "không hợp lệ"}"), ct);
            await tx.CommitAsync(ct);
            return ketQuaE07;
        }

        lich.TrangThai = TrangThaiLichBaoVe.VangCoLyDo;
        hoSo.NgayHanHoanBaoVe = await HanHoanBaoVeAsync(dot, ct);
        await db.SaveChangesAsync(ct);
        await workflow.TransitionAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
            MaChuyen: "T16", LyDo: Cat($"E06: PĐT duyệt minh chứng – vắng có lý do, bảo vệ bù. {lich.LyDoVang}")), ct);
        await tx.CommitAsync(ct);
        return new MoPhienSvItem(hoSo.Id, hoSo.SinhVien.MaSV, "VANG_CO_LY_DO_E06", lich.LyDoVang);
    }

    /// <summary>E07: vắng không lý do → điểm bảo vệ 0 → DA_BAO_VE (T17) → KHONG_DAT (T19) → PHAI_LAM_LAI (T20 tự động).</summary>
    private async Task<MoPhienSvItem> GhiVangKhongLyDoAsync(LichBaoVe lich, string ghiChu, CancellationToken ct)
    {
        var hoSo = lich.SVTrongDot;
        lich.TrangThai = TrangThaiLichBaoVe.VangKhongLyDo;
        lich.GhiChu = ghiChu.Length <= 300 ? ghiChu : ghiChu[..299] + "…"; // GhiChu nvarchar(300)
        await db.SaveChangesAsync(ct);
        // Phần 12.2 (E07): điểm bảo vệ 0 đủ thành phần – DiemDATN trước khi chuyển trạng thái.
        if (await DiemVangKhongLyDo.TaoNeuThieuAsync(db, clock, hoSo.Id, ct)) await db.SaveChangesAsync(ct);
        foreach (var ma in new[] { "T17", "T19" })
        {
            await workflow.TransitionAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
                MaChuyen: ma, LyDo: "E07: vắng không lý do, điểm bảo vệ 0."), ct);
        }
        // T20 tự động sau khi chốt không đạt: chỉ hệ thống được chạy.
        await workflow.TransitionHeThongAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
            MaChuyen: "T20", LyDo: "Tự động sau khi không đạt (E07)."), ct);
        return new MoPhienSvItem(hoSo.Id, hoSo.SinhVien.MaSV, "VANG_KHONG_LY_DO_E07", "Điểm bảo vệ 0 → KHONG_DAT → PHAI_LAM_LAI.");
    }

    // ------------------------------------------------------------------ Trợ giúp

    /// <summary>Snapshot xét bảo vệ mới: sao chép K2–K6 của lần gần nhất, K1 = không đạt tại ngày bảo vệ (E12).</summary>
    private async Task GhiSnapshotK1Async(long hoSoId, DateOnly ngayBaoVe, CancellationToken ct)
    {
        var cuoi = await db.XetDieuKien.AsNoTracking()
            .Where(x => x.SVTrongDotId == hoSoId && x.LoaiXet == LoaiXet.BaoVe)
            .OrderByDescending(x => x.Id).FirstAsync(ct);
        db.XetDieuKien.Add(new XetDieuKien
        {
            SVTrongDotId = hoSoId,
            LoaiXet = LoaiXet.BaoVe,
            RuleSetId = cuoi.RuleSetId,
            RuleVersion = cuoi.RuleVersion,
            ThoiDiemXet = DateTime.UtcNow,
            KetQua = KetLuanXetBaoVe.PHAI_LAM_LAI.ToString(),
            MaNgoaiLe = "E12",
            TCChuaTichLuy = cuoi.TCChuaTichLuy,
            GpaTichLuy = cuoi.GpaTichLuy,
            GpaChinhThuc = cuoi.GpaChinhThuc,
            GpaTinhLai = cuoi.GpaTinhLai,
            CanhBaoGpa = cuoi.CanhBaoGpa,
            K1_KyLuat = false,
            K2_GVHD = cuoi.K2_GVHD,
            K3_GVDD = cuoi.K3_GVDD,
            K4_DuTC = cuoi.K4_DuTC,
            K5_Gpa = cuoi.K5_Gpa,
            K6_TTTN = cuoi.K6_TTTN,
            LyDo = Cat($"E12: phát sinh kỷ luật, K1 không đạt tại ngày bảo vệ {ngayBaoVe:dd/MM/yyyy}."),
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task<IReadOnlyList<KyLuat>> KyLuatCuaSvAsync(long svId, CancellationToken ct)
    {
        var rows = await db.KyLuatSV.AsNoTracking().Where(x => x.SinhVienId == svId)
            .Select(x => new { x.MucKyLuat, x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu }).ToListAsync(ct);
        return rows.Select(x => new KyLuat(
            Enum.TryParse<MucKyLuat>(x.MucKyLuat, true, out var muc) ? muc : MucKyLuat.KhienTrach,
            x.TuNgay, x.DenNgay, x.DinhChiHocTap, x.TruyCuuHinhSu)).ToList();
    }

    /// <summary>Hạn hoãn = hết học kỳ liền kề của đợt (cùng quy ước XetBaoVe.Xet, D01).</summary>
    private async Task<DateOnly> HanHoanBaoVeAsync(DotDATN dot, CancellationToken ct)
    {
        var kyXet = new HocKy(int.Parse(dot.NamHoc.AsSpan(0, 4), System.Globalization.CultureInfo.InvariantCulture), dot.HocKy);
        return (await lichNguon.ChoCoSoAsync(dot.CoSoId, ct)).NgayKetThuc(kyXet.KeTiep());
    }

    private async Task<ThamSoQuyChe> ThamSoHoiDongAsync(CancellationToken ct)
    {
        var ruleSet = await db.RuleSetKhoaHoc.AsNoTracking().OrderByDescending(x => x.KhoaHocTu)
            .Select(x => x.RuleSet).FirstOrDefaultAsync(ct)
            ?? throw Loi("UPM_RULESET_THIEU", "Chưa cấu hình RuleSet cho khóa học.");
        return ThamSoQuyChe.Tu(ruleSet);
    }

    /// <summary>
    /// Mở phiên (BA 11.6): PĐT/Giáo vụ trong phạm vi (quyền HoiDong.MoPhien), hoặc Chủ tịch/Thư ký còn hiệu lực
    /// của CHÍNH Hội đồng đó. Ủy viên và thành viên HĐ khác không mở được phiên.
    /// </summary>
    private async Task<HoiDong> LayHoiDongMoPhienAsync(long hoiDongId, CancellationToken ct)
    {
        var q = await quyen.LayAsync(ct);
        if (q.CoQuyen(Quyen.HoiDongMoPhien))
        {
            var hdQuery = await scope.LocAsync(db.HoiDong.AsQueryable(), ct: ct);
            var trongPhamVi = await hdQuery.SingleOrDefaultAsync(x => x.Id == hoiDongId, ct);
            if (trongPhamVi is not null) return trongPhamVi;
        }

        if (!await LaChuTichHoacThuKyAsync(hoiDongId, ct))
            throw Loi("UPM_PERMISSION_DENIED", "Bạn không có quyền mở phiên của Hội đồng này.");
        return await db.HoiDong.SingleOrDefaultAsync(x => x.Id == hoiDongId, ct)
            ?? throw Loi("UPM_HOI_DONG_NOT_FOUND", "Không tìm thấy Hội đồng.");
    }

    /// <summary>Chủ tịch hoặc Thư ký của HĐ này, còn hiệu lực (không bị thay thế theo E04).</summary>
    private async Task<bool> LaChuTichHoacThuKyAsync(long hoiDongId, CancellationToken ct)
    {
        if (currentUser.GiangVienId is not { } gv) return false;
        return await db.ThanhVienHoiDong.AnyAsync(t => t.HoiDongId == hoiDongId && t.GiangVienId == gv
            && (t.ChucDanh == ChucDanhHoiDong.ChuTich || t.ChucDanh == ChucDanhHoiDong.ThuKy)
            && !db.ThanhVienHoiDong.Any(r => r.ThayTheChoId == t.Id), ct);
    }

    private async Task KiemTraQuyenAsync(string permission, CancellationToken ct)
    {
        var current = await quyen.LayAsync(ct);
        if (!current.CoQuyen(permission)) throw Loi("UPM_PERMISSION_DENIED", "Bạn không có quyền thực hiện thao tác này.");
    }

    private static string Cat(string value) => value.Length <= 500 ? value : value[..499] + "…";

    private static DomainException Loi(string code, string message) => new(code, message);
}
