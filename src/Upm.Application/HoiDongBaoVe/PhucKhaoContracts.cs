namespace Upm.Application.HoiDongBaoVe;

/// <summary>Phúc khảo điểm (Phần 12.6 · F05): tạo đơn LoaiDon.PhucKhao; không tự sửa điểm.</summary>
public interface IPhucKhaoService
{
    Task<long> TaoAsync(long svTrongDotId, string noiDung, CancellationToken ct = default);
}
