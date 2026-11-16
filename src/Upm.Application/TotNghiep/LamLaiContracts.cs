namespace Upm.Application.TotNghiep;

/// <summary>Đăng ký làm lại ĐATN ở đợt sau (Phần 13.3 · G04): tạo hồ sơ mới liên kết hồ sơ cũ.</summary>
public sealed record DangKyLamLaiRequest(long DotId);

public interface ILamLaiService
{
    Task<long> DangKyAsync(long svTrongDotCuId, DangKyLamLaiRequest request, CancellationToken ct = default);
}
