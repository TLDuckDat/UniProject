// Phần 3 / 13.4 · P2.3 — hiệu lực của đơn cũ khi duyệt xong bước cuối (chuyển từ TienDoService và DonTuTongQuatService).
using Upm.Application.DonTuTongQuat;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Domain.Workflow;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.TienDo;

namespace Upm.Infrastructure.DonTuTongQuat;

/// <summary>Gia hạn (C05): hạn mới phải sau hạn hiện tại của mốc chưa nộp; đổi hạn mốc trên đơn.</summary>
public sealed class GiaHanHieuLuc(UpmDbContext db) : IHieuLucDonTu
{
    public LoaiDon LoaiDon => LoaiDon.GiaHan;

    public async Task ApAsync(DonTu don, DonTuXuLyRequest request, CancellationToken ct)
    {
        var hanMoi = request.HanMoi ?? throw new DomainException("UPM_GIA_HAN_THIEU_HAN", "Cần nhập hạn mới khi gia hạn.");
        var hanCu = await TienDoHan.HanHienTaiCuaMocChuaNopAsync(db, don.SVTrongDot, ct);
        var kq = TienDoRules.KiemTraHanGiaHan(hanCu, hanMoi);
        if (!kq.Dat) throw new DomainException("UPM_C05_HAN_MOI_KHONG_HOP_LE", kq.LyDo);
        don.HanMoi = hanMoi;
        don.KetQuaXuLy = $"Đã gia hạn đến {hanMoi:dd/MM/yyyy}.";
    }
}

/// <summary>Xin dừng (C04): hồ sơ chuyển RUT (T06) qua máy trạng thái, kèm lý do (mặc định nội dung đơn).</summary>
public sealed class XinDungHieuLuc(IWorkflowService workflow) : IHieuLucDonTu
{
    public LoaiDon LoaiDon => LoaiDon.XinDung;

    public async Task ApAsync(DonTu don, DonTuXuLyRequest request, CancellationToken ct)
    {
        var hoSo = don.SVTrongDot;
        var lyDo = string.IsNullOrWhiteSpace(request.LyDo) ? don.NoiDung : request.LyDo.Trim();
        // C04: dừng do đơn đã duyệt – chuyển qua máy trạng thái (T06 cho phép Trưởng BM), có lý do.
        await workflow.TransitionAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
            MaChuyen: "T06", LyDo: Cat(lyDo, 500)), ct);
        don.KetQuaXuLy = "Đã duyệt xin dừng; chuyển trạng thái RUT.";
    }

    private static string Cat(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}

/// <summary>Tạm dừng (C03): đồng ý → T05 qua máy trạng thái; điều kiện SV nghỉ học tạm thời do máy trạng thái kiểm.</summary>
public sealed class TamDungHieuLuc(IWorkflowService workflow) : IHieuLucDonTu
{
    public LoaiDon LoaiDon => LoaiDon.TamDung;

    public async Task ApAsync(DonTu don, DonTuXuLyRequest request, CancellationToken ct)
    {
        var hoSo = don.SVTrongDot;
        await workflow.TransitionAsync(hoSo.Id, new WorkflowTransitionRequest(Convert.ToBase64String(hoSo.RowVersion),
            MaChuyen: "T05", LyDo: Cat(don.NoiDung, 500)), ct);
        don.KetQuaXuLy = "Đã chuyển tạm dừng (T05).";
    }

    private static string Cat(string value, int max) => value.Length <= max ? value : value[..(max - 1)] + "…";
}
