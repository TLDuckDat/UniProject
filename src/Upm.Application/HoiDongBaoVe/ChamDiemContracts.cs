namespace Upm.Application.HoiDongBaoVe;

/// <summary>Phiếu điểm của một thành viên cho một buổi bảo vệ (Phần 12.1).</summary>
public sealed record PhieuDiemItem(long LichBaoVeId, long ThanhVienHoiDongId, decimal? Diem, string? NhanXet, bool DaNop, bool NhapHo,
    bool SVKhongGiaiTrinhDuoc = false);

/// <summary>Điểm và nhận xét nhập cho buổi (thành viên tự nhập, hoặc Thư ký nhập hộ – E11).</summary>
/// <summary>Lưu phiếu. <paramref name="SVKhongGiaiTrinhDuoc"/> = cờ E09 của thành viên (bắt buộc nhận xét khi nộp).</summary>
public sealed record LuuPhieuDiemRequest(decimal Diem, string? NhanXet, bool SVKhongGiaiTrinhDuoc = false);

/// <summary>Tình trạng nộp phiếu của buổi: chỉ đếm, không lộ điểm của thành viên.</summary>
public sealed record TinhTrangPhieuItem(long LichBaoVeId, int SoThanhVienCoMat, int SoDaNop);

public interface IChamDiemService
{
    /// <summary>Phiếu của chính thành viên đang đăng nhập; null nếu chưa nhập. Không trả phiếu của người khác.</summary>
    Task<PhieuDiemItem?> PhieuCuaToiAsync(long lichBaoVeId, CancellationToken ct = default);
    Task<TinhTrangPhieuItem> TinhTrangAsync(long lichBaoVeId, CancellationToken ct = default);
    Task<PhieuDiemItem> LuuPhieuAsync(long lichBaoVeId, LuuPhieuDiemRequest request, CancellationToken ct = default);
    /// <summary>Nộp phiếu: khóa, không sửa được nữa. Bắt buộc có nhận xét (E09).</summary>
    Task<PhieuDiemItem> NopPhieuAsync(long lichBaoVeId, CancellationToken ct = default);
    /// <summary>Thư ký nhập hộ cho thành viên có mặt chưa nộp (E11): đánh dấu NhapHo.</summary>
    Task<PhieuDiemItem> NhapHoAsync(long lichBaoVeId, long thanhVienHoiDongId, LuuPhieuDiemRequest request, CancellationToken ct = default);
}
