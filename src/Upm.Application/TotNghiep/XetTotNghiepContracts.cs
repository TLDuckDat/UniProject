namespace Upm.Application.TotNghiep;

/// <summary>
/// Sinh viên đã đạt ĐATN, kiểm điều kiện đẩy xét tốt nghiệp (Phần 13.2): GPA cuối ≥ 2,00 (G02) và bản cuối đã
/// được Thư viện tiếp nhận (G01, tham số mặc định bật). Chỉ đọc; không tự đẩy xét.
/// </summary>
public sealed record DuKienTotNghiepItem(
    long SVTrongDotId,
    string MaSV,
    string HoTen,
    decimal Gpa,
    bool GpaDat,
    bool BanCuoiDaNop,
    bool DuDieuKienDayXet,
    IReadOnlyList<string> LyDo,
    Upm.Domain.Rules.XepLoaiTotNghiep XepLoai,
    Upm.Domain.Rules.XepLoaiTotNghiep XepLoaiGoiY,
    IReadOnlyList<string> CanCuGoiY,
    IReadOnlyList<string> CanhBao);

public interface IXetTotNghiepService
{
    Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSachAsync(long dotId, CancellationToken ct = default);
}
