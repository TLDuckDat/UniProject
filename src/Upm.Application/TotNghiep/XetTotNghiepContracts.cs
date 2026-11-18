namespace Upm.Application.TotNghiep;

/// <summary>
/// Sinh viên đã đạt ĐATN, kiểm điều kiện đẩy xét tốt nghiệp (Phần 13.2): GPA cuối ≥ 2,00 (G02) và bản cuối đã
/// được Thư viện tiếp nhận (G01, tham số mặc định bật). Đẩy xét không đổi trạng thái; lượt đẩy được ghi lại (P2.1a).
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
    IReadOnlyList<string> CanhBao,
    DateTime? NgayDayXetGanNhat = null)
{
    /// <summary>Đã nằm trong ít nhất một lượt đẩy xét.</summary>
    public bool DaDayXet => NgayDayXetGanNhat is not null;
}

/// <summary>Đẩy xét các SV đã chọn. Đẩy lại SV đã đẩy chỉ khi <see cref="XacNhanDayLai"/> = true.</summary>
public sealed record DayXetRequest(IReadOnlyList<long> SVTrongDotIds, bool XacNhanDayLai);

/// <summary>Một lượt đẩy xét: thời điểm, người đẩy, số SV (danh sách SV xem qua chi tiết lượt / file xlsx).</summary>
public sealed record LuotDayXetItem(long Id, DateTime ThoiDiem, string NguoiDay, int SoSinhVien);

public interface IXetTotNghiepService
{
    Task<IReadOnlyList<DuKienTotNghiepItem>> DanhSachAsync(long dotId, CancellationToken ct = default);

    /// <summary>Ghi một lượt đẩy xét cho các SV đã chọn (đều phải đủ điều kiện; SV đã đẩy cần xác nhận đẩy lại).</summary>
    Task<LuotDayXetItem> DayXetAsync(long dotId, DayXetRequest request, CancellationToken ct = default);

    /// <summary>Các lượt đẩy xét của đợt, mới nhất trước.</summary>
    Task<IReadOnlyList<LuotDayXetItem>> DanhSachLuotAsync(long dotId, CancellationToken ct = default);
}
