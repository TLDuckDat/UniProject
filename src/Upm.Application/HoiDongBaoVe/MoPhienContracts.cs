using System.IO;

namespace Upm.Application.HoiDongBaoVe;

/// <summary>Điểm danh một thành viên khi mở phiên. Thành viên không có trong danh sách = vắng.</summary>
public sealed record ThamDuRequest(long ThanhVienId, bool CoMat);

public sealed record MoPhienRequest(IReadOnlyList<ThamDuRequest> ThamDu);

/// <summary>Ghi vắng của SV trong buổi bảo vệ. CoLyDo = E06 (cần lý do + minh chứng); không = E07 (điểm 0).</summary>
public sealed record GhiVangRequest(bool CoLyDo, string? LyDo = null, long? MinhChungTepId = null);

/// <summary>SV nộp minh chứng vắng: lý do (bắt buộc). File gửi kèm riêng.</summary>
public sealed record NopMinhChungRequest(string LyDo);

/// <summary>PĐT duyệt: DongY = true → vắng có lý do (T16); false → giữ E07. LyDo chỉ dùng khi từ chối (ghi chú).</summary>
public sealed record DuyetMinhChungRequest(bool DongY, string? LyDo = null);

/// <summary>Kết quả kiểm lại từng SV khi mở phiên: GIU_LICH hoặc RUT_KHOI_LICH_E12 (T15).</summary>
public sealed record MoPhienSvItem(long SVTrongDotId, string MaSV, string KetQua, string? LyDo);

public sealed record MoPhienKetQua(HoiDongItem HoiDong, IReadOnlyList<MoPhienSvItem> SinhVien);

public interface IMoPhienService
{
    /// <summary>E02 quorum + E01 + E08 (trực tuyến) + kiểm lại K1 tại ngày bảo vệ (E12). Hội đồng → DaMoPhien.</summary>
    Task<MoPhienKetQua> MoPhienAsync(long hoiDongId, MoPhienRequest request, CancellationToken ct = default);

    /// <summary>E06 (vắng có lý do → T16, bảo vệ bù) hoặc E07 (vắng không lý do → điểm 0 → T17/T19/T20).</summary>
    Task<MoPhienSvItem> GhiVangAsync(long lichBaoVeId, GhiVangRequest request, CancellationToken ct = default);

    /// <summary>E06 (SV nộp): SV chính chủ tải minh chứng + lý do cho lịch của mình. Chờ PĐT duyệt; hạn tính từ NgayNopMinhChung.</summary>
    Task<MoPhienSvItem> NopMinhChungAsync(long lichBaoVeId, Stream file, string tenFile, string contentType, NopMinhChungRequest request, CancellationToken ct = default);

    /// <summary>PĐT duyệt minh chứng đang chờ: đồng ý → T16 (bảo vệ bù); từ chối → giữ E07 (điểm 0).</summary>
    Task<MoPhienSvItem> DuyetMinhChungAsync(long lichBaoVeId, DuyetMinhChungRequest request, CancellationToken ct = default);
}
