using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.DonTuTongQuat;
using Upm.Application.PhanQuyen;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Domain.Rules;
using Upm.Domain.Workflow;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.DonTuTongQuat;

/// <summary>
/// Khung đơn tổng quát (Phần 13.4). Loại đơn đi qua khung là loại có dòng <see cref="CauHinhLuongDon"/>.
/// Vai trò duyệt và phạm vi (cơ sở, bộ môn, GVHD trên hồ sơ) kiểm ở đây; ngoài phạm vi coi như không tìm thấy (CLAUDE.md §5.7).
/// Đồng ý đơn tạm dừng (C03) chuyển T05 qua <see cref="IWorkflowService"/> trong cùng giao dịch.
/// </summary>
public sealed class DonTuTongQuatService(
    UpmDbContext db,
    IQuyenHienTai quyen,
    ICurrentUser currentUser,
    IClock clock,
    IWorkflowService workflow,
    IScopeFilter scopeFilter) : IDonTuTongQuatService
{
    private static readonly Expression<Func<DonTu, DonTuTongQuatItem>> ChieuItem = x => new DonTuTongQuatItem(
        x.Id, x.LoaiDon, x.SVTrongDotId, x.SVTrongDot.DotId, x.SVTrongDot.SinhVien.MaSV, x.SVTrongDot.SinhVien.HoTen,
        x.NoiDung, x.NgayGui, x.HanXuLy, x.TrangThai, x.KetQuaXuLy);

    public async Task<DonTuTongQuatItem> TaoAsync(long svTrongDotId, DonTuTaoRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sv = currentUser.SinhVienId ?? throw Loi("UPM_CHI_SINH_VIEN", "Chức năng này chỉ dành cho sinh viên.");
        var noiDung = (request.NoiDung ?? string.Empty).Trim();
        if (noiDung.Length is 0 or > 4000) throw Loi("UPM_DON_NOI_DUNG_KHONG_HOP_LE", "Nội dung đơn từ 1 đến 4.000 ký tự.");
        var cauHinh = await db.CauHinhLuongDon.AsNoTracking().SingleOrDefaultAsync(x => x.LoaiDon == request.LoaiDon, ct)
            ?? throw Loi("UPM_DON_LOAI_KHONG_HOP_LE", "Loại đơn chưa có luồng duyệt trong khung đơn tổng quát.");
        var hoSo = await db.SVTrongDot.SingleOrDefaultAsync(x => x.Id == svTrongDotId, ct)
            ?? throw Loi("UPM_DOT_HO_SO_NOT_FOUND", "Không tìm thấy hồ sơ.");
        if (hoSo.SinhVienId != sv) throw Loi("UPM_PERMISSION_DENIED", "Bạn chỉ thao tác trên hồ sơ của chính mình.");
        if (await db.DonTu.AnyAsync(x => x.SVTrongDotId == hoSo.Id && x.LoaiDon == request.LoaiDon && x.TrangThai == TrangThaiDonTu.ChoXuLy, ct))
            throw Loi("UPM_DON_DANG_CHO_XU_LY", "Hồ sơ đã có đơn cùng loại đang chờ xử lý.");

        var don = new DonTu
        {
            SVTrongDotId = hoSo.Id,
            LoaiDon = request.LoaiDon,
            NoiDung = noiDung,
            NgayGui = clock.Now.UtcDateTime,
            TrangThai = TrangThaiDonTu.ChoXuLy,
            HanXuLy = DonTuTongQuatRules.HanXuLy(clock.Today, cauHinh.SoNgayXuLy),
        };
        db.DonTu.Add(don);
        await db.SaveChangesAsync(ct);
        return await db.DonTu.AsNoTracking().Where(x => x.Id == don.Id).Select(ChieuItem).SingleAsync(ct);
    }

    public async Task<IReadOnlyList<DonTuTongQuatItem>> ChoXuLyAsync(CancellationToken ct = default)
    {
        var q = await quyen.LayAsync(ct);
        var laPdt = q.CoQuyen(Quyen.DotQuanLy);
        var laBm = q.CoQuyen(Quyen.PhanCongQuanLy);
        var laGvhd = currentUser.GiangVienId is not null;

        var cauHinhs = await db.CauHinhLuongDon.AsNoTracking().ToListAsync(ct);
        var ketQua = new List<DonTuTongQuatItem>();
        foreach (var ch in cauHinhs.Where(c => DonTuTongQuatRules.VaiTroKhopCauHinh(c.VaiTroDuyet, laGvhd, laBm, laPdt)))
        {
            var hoSoIds = (await HoSoTrongVaiTroAsync(ch.VaiTroDuyet, ct)).Select(h => h.Id);
            ketQua.AddRange(await db.DonTu.AsNoTracking()
                .Where(x => x.TrangThai == TrangThaiDonTu.ChoXuLy && x.LoaiDon == ch.LoaiDon && hoSoIds.Contains(x.SVTrongDotId))
                .Select(ChieuItem)
                .ToListAsync(ct));
        }
        return ketQua.OrderBy(x => x.HanXuLy).ThenBy(x => x.NgayGui).ThenBy(x => x.Id).ToList();
    }

    public async Task XuLyAsync(long donTuId, DonTuXuLyRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var q = await quyen.LayAsync(ct);
        var don = await db.DonTu.Include(x => x.SVTrongDot).SingleOrDefaultAsync(x => x.Id == donTuId, ct)
            ?? throw Loi("UPM_DON_NOT_FOUND", "Không tìm thấy đơn.");
        var cauHinh = await db.CauHinhLuongDon.AsNoTracking().SingleOrDefaultAsync(x => x.LoaiDon == don.LoaiDon, ct)
            ?? throw Loi("UPM_DON_LOAI_KHONG_HOP_LE", "Loại đơn không thuộc khung đơn tổng quát.");
        var hoSoTrongVaiTro = await HoSoTrongVaiTroAsync(cauHinh.VaiTroDuyet, ct);
        if (!await hoSoTrongVaiTro.AnyAsync(h => h.Id == don.SVTrongDotId, ct))
            throw Loi("UPM_DON_NOT_FOUND", "Không tìm thấy đơn trong phạm vi được phép.");
        if (!DonTuTongQuatRules.VaiTroKhopCauHinh(cauHinh.VaiTroDuyet, currentUser.GiangVienId is not null,
                q.CoQuyen(Quyen.PhanCongQuanLy), q.CoQuyen(Quyen.DotQuanLy)))
            throw Loi("UPM_PERMISSION_DENIED", "Vai trò của bạn không được duyệt loại đơn này.");
        if (don.TrangThai != TrangThaiDonTu.ChoXuLy) throw Loi("UPM_DON_DA_XU_LY", "Đơn đã được xử lý.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = clock.Now.UtcDateTime;
        if (!request.DongY)
        {
            if (!DonTuTongQuatRules.LyDoTuChoiHopLe(request.LyDo)) throw Loi("UPM_DON_LY_DO_TU_CHOI_BAT_BUOC", "Từ chối đơn phải ghi lý do.");
            don.TrangThai = TrangThaiDonTu.TuChoi;
            don.KetQuaXuLy = Cat(request.LyDo!.Trim(), 1000);
            don.NguoiXuLyId = currentUser.TaiKhoanId;
            don.NgayXuLy = now;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return;
        }

        if (don.LoaiDon == LoaiDon.TamDung)
        {
            // C03: đồng ý → T05 qua máy trạng thái; điều kiện SV nghỉ học tạm thời do máy trạng thái kiểm.
            var hoSo = don.SVTrongDot;
            await workflow.TransitionAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
                MaChuyen: "T05", LyDo: Cat(don.NoiDung, 500)), ct);
            don.KetQuaXuLy = "Đã chuyển tạm dừng (T05).";
        }
        else
        {
            don.KetQuaXuLy = "Đã duyệt.";
        }
        don.TrangThai = TrangThaiDonTu.DaDuyet;
        don.NguoiXuLyId = currentUser.TaiKhoanId;
        don.NgayXuLy = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Hồ sơ người dùng được xử lý ở vai trò này: phạm vi IScopeFilter (BM, cơ sở) hoặc phân công GVHD đang hiệu lực.</summary>
    private async Task<IQueryable<SVTrongDot>> HoSoTrongVaiTroAsync(VaiTroDuyetDon vaiTro, CancellationToken ct)
    {
        if (vaiTro == VaiTroDuyetDon.TruongBoMon)
            return await scopeFilter.LocAsync(db.SVTrongDot.AsNoTracking(), [VaiTroMa.TruongBoMon], ct);
        if (vaiTro == VaiTroDuyetDon.PhongDaoTao)
            return await scopeFilter.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct);
        var gv = currentUser.GiangVienId ?? 0;
        return db.SVTrongDot.AsNoTracking().Where(h => h.PhanCongs.Any(p =>
            p.GiangVienId == gv && p.VaiTro == VaiTroPhanCong.GVHD && p.NgayKetThuc == null));
    }

    private static string Cat(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";

    private static DomainException Loi(string code, string message) => new(code, message);
}
