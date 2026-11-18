using Upm.Domain.Enums;

namespace Upm.Application.DonTuTongQuat;

/// <summary>SV tạo đơn thuộc khung tổng quát (chỉ các loại có cấu hình luồng duyệt).</summary>
public sealed record DonTuTaoRequest(LoaiDon LoaiDon, string NoiDung);

/// <summary>Người duyệt đồng ý hoặc từ chối (từ chối bắt buộc lý do).</summary>
public sealed record DonTuXuLyRequest(bool DongY, string? LyDo);

public sealed record DonTuTongQuatItem(
    long Id,
    LoaiDon LoaiDon,
    long SVTrongDotId,
    long DotId,
    string MaSV,
    string HoTen,
    string NoiDung,
    DateTime NgayGui,
    DateOnly? HanXuLy,
    TrangThaiDonTu TrangThai,
    string? KetQuaXuLy,
    int BuocHienTai = 1);

/// <summary>
/// Khung đơn tổng quát (Phần 13.4): tạo đơn theo cấu hình loại, hộp đơn chờ xử lý theo vai trò và phạm vi,
/// xử lý đơn. Đơn tạm dừng (C03) đồng ý thì chuyển T05 qua máy trạng thái (<c>DATNWorkflow</c>).
/// </summary>
public interface IDonTuTongQuatService
{
    Task<DonTuTongQuatItem> TaoAsync(long svTrongDotId, DonTuTaoRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<DonTuTongQuatItem>> ChoXuLyAsync(CancellationToken ct = default);

    Task XuLyAsync(long donTuId, DonTuXuLyRequest request, CancellationToken ct = default);
}
