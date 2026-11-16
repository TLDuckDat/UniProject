namespace Upm.Application.HoiDongBaoVe;

/// <summary>Kết quả tạo bù DiemDATN điểm 0 cho SV vắng không lý do (E07) đã thiếu bản ghi điểm.</summary>
public sealed record TaoBuDiemE07Ket(int SoTaoMoi, IReadOnlyList<string> MaSV);

public interface IDiemBuE07Service
{
    /// <summary>Phần 12.2: tìm SV vắng không lý do trong đợt chưa có DiemDATN và tạo bản ghi điểm bảo vệ 0. Idempotent.</summary>
    Task<TaoBuDiemE07Ket> TaoBuAsync(long dotId, CancellationToken ct = default);
}
