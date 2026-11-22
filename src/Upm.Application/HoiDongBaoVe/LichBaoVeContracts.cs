using Upm.Domain.Enums;

namespace Upm.Application.HoiDongBaoVe;

/// <summary>Cấu hình gợi ý lịch: các Hội đồng và phòng được dùng, ngày bắt đầu, số ngày, số ca mỗi ngày, số SV mỗi ca.</summary>
public sealed record CauHinhGoiYRequest(
    IReadOnlyList<long> HoiDongIds,
    IReadOnlyList<long> PhongBaoVeIds,
    DateOnly NgayBatDau,
    int SoNgay,
    byte SoCaMoiNgay,
    int SoSVMoiCa);

/// <summary>Một suất trong lịch cần lưu (Giáo vụ có thể sửa gợi ý trước khi lưu).</summary>
public sealed record SuatLichRequest(
    long HoiDongId,
    long SVTrongDotId,
    long PhongBaoVeId,
    DateOnly NgayBaoVe,
    byte Ca,
    int ThuTu);

public sealed record LuuLichBaoVeRequest(IReadOnlyList<SuatLichRequest> Suats);

/// <summary>Dời một buổi đã lưu sang ngày, ca, phòng khác (Hội đồng giữ nguyên). Server kiểm lại E05 và E01.</summary>
public sealed record DoiLichRequest(DateOnly NgayBaoVe, byte Ca, long PhongBaoVeId);

public sealed record LichBaoVeItem(
    long Id,
    long HoiDongId,
    string MaHD,
    long SVTrongDotId,
    string MaSV,
    string HoTen,
    long PhongBaoVeId,
    string TenPhong,
    DateOnly NgayBaoVe,
    byte Ca,
    int ThuTu,
    TrangThaiLichBaoVe TrangThai,
    /// <summary>SV đã nộp minh chứng vắng và đang chờ PĐT duyệt (DuKien + có tệp minh chứng).</summary>
    bool CoMinhChungChoDuyet = false);

/// <summary>Kết quả gợi ý: các suất xếp được (chưa lưu) và SV chưa xếp được (do hết ca/phòng hoặc trùng GV).</summary>
/// <summary>SV DUOC_BAO_VE của đợt (chờ xếp lịch): chỉ mã, họ tên – không lộ danh sách hồ sơ đầy đủ của đợt cho Giáo vụ.</summary>
public sealed record SVChoXepLichItem(long Id, string MaSV, string HoTen);

public sealed record LichGoiYKetQua(IReadOnlyList<LichBaoVeItem> Suats, IReadOnlyList<string> ChuaXep);

public interface ILichBaoVeService
{
    Task<IReadOnlyList<LichBaoVeItem>> DanhSachAsync(long dotId, CancellationToken ct = default);
    /// <summary>Hồ sơ DUOC_BAO_VE của đợt trong phạm vi (đầu vào màn xếp lịch).</summary>
    Task<IReadOnlyList<SVChoXepLichItem>> SinhVienDuocBaoVeAsync(long dotId, CancellationToken ct = default);
    /// <summary>"Lịch của tôi": đầy đủ lịch của các HĐ mà người dùng là thành viên còn hiệu lực (BA).</summary>
    Task<IReadOnlyList<LichBaoVeItem>> DanhSachCuaToiAsync(CancellationToken ct = default);
    /// <summary>Lịch bảo vệ của chính sinh viên đang đăng nhập (B8/B10). Rỗng nếu tài khoản không gắn sinh viên.</summary>
    Task<IReadOnlyList<LichBaoVeItem>> DanhSachCuaSvAsync(CancellationToken ct = default);
    Task<LichGoiYKetQua> GoiYAsync(long dotId, CauHinhGoiYRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<LichBaoVeItem>> LuuAsync(long dotId, LuuLichBaoVeRequest request, CancellationToken ct = default);
    /// <summary>Dời buổi đã lưu (chỉ khi DuKien và Hội đồng chưa mở phiên). Kiểm lại E05 (loại trừ chính buổi này) và E01 theo khóa SV.</summary>
    Task<LichBaoVeItem> DoiLichAsync(long lichId, DoiLichRequest request, CancellationToken ct = default);
    Task<byte[]> XuatPdfHoiDongAsync(long hoiDongId, CancellationToken ct = default);
}
