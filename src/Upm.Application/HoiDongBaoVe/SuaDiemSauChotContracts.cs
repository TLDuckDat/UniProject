namespace Upm.Application.HoiDongBaoVe;

/// <summary>Sửa điểm sau chốt (F06): PĐT, bắt buộc ngày ký và lý do (số QĐ tự tăng nếu để trống). Chỉ sửa thành phần điểm, không đổi kết quả đạt/không đạt.</summary>
public sealed record SuaDiemSauChotRequest(
    string? SoQuyetDinh,
    DateOnly NgayKy,
    string LyDo,
    decimal? DiemGVHD,
    decimal? DiemGVDD,
    decimal? DiemBaoVe);

public sealed record DiemDATNItem(
    long SVTrongDotId,
    decimal DiemQuaTrinh,
    decimal DiemBaoVe,
    decimal DiemTong,
    string DiemChu,
    decimal DiemHe4,
    bool Dat,
    long? QuyetDinhSuaDiemId);

public interface ISuaDiemSauChotService
{
    Task<DiemDATNItem> SuaAsync(long dotId, long svTrongDotId, SuaDiemSauChotRequest request, CancellationToken ct = default);
}
