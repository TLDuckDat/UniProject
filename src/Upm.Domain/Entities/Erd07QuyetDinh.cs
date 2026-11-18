// ERD-07 · Quyết định, đơn từ, log (docs/thiet-ke.md).
using Upm.Domain.Common;
using Upm.Domain.Enums;

namespace Upm.Domain.Entities;

/// <summary>Gắn số QĐ → DaKhoaDuLieu = true → dữ liệu liên quan bị khóa (CLAUDE.md §5.6).</summary>
public class QuyetDinh : AuditableEntity
{
    public long CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;
    public string SoQuyetDinh { get; set; } = string.Empty;
    public DateOnly NgayKy { get; set; }
    public LoaiQuyetDinh LoaiQD { get; set; }
    public string? NguoiKy { get; set; }
    public long? FileScanId { get; set; }
    public bool DaKhoaDuLieu { get; set; }
    /// <summary>Nháp: sửa tự do (số, ngày, đối tượng). Ban hành: đã gắn số và bản scan, khóa dữ liệu liên quan; sau đó chỉ đổi qua quyết định điều chỉnh (P2.1c).</summary>
    public TrangThaiQuyetDinh TrangThai { get; set; } = TrangThaiQuyetDinh.Nhap;
    /// <summary>Quyết định gốc khi đây là quyết định điều chỉnh (null nếu là quyết định gốc).</summary>
    public long? QuyetDinhGocId { get; set; }
    public QuyetDinh? QuyetDinhGoc { get; set; }
    public string? GhiChu { get; set; }

    public ICollection<QuyetDinhDoiTuong> DoiTuongs { get; set; } = [];
}

/// <summary>QĐ áp cho nhiều đối tượng – mỗi dòng chỉ một cột đối tượng có giá trị.</summary>
public class QuyetDinhDoiTuong : AuditableEntity
{
    public long QuyetDinhId { get; set; }
    public QuyetDinh QuyetDinh { get; set; } = null!;
    public long? SVTrongDotId { get; set; }
    public SVTrongDot? SVTrongDot { get; set; }
    public long? HoiDongId { get; set; }
    public HoiDong? HoiDong { get; set; }
    public long? PhanCongId { get; set; }
    public PhanCong? PhanCong { get; set; }
    public long? DiemDATNId { get; set; }
    public DiemDATN? DiemDATN { get; set; }
}

public class DonTu : AuditableEntity
{
    public long SVTrongDotId { get; set; }
    public SVTrongDot SVTrongDot { get; set; } = null!;
    public LoaiDon LoaiDon { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public long? FileMinhChungId { get; set; }
    public DateTime NgayGui { get; set; }
    public TrangThaiDonTu TrangThai { get; set; }
    public long? NguoiXuLyId { get; set; }
    public TaiKhoan? NguoiXuLy { get; set; }
    public string? KetQuaXuLy { get; set; }
    public DateTime? NgayXuLy { get; set; }
    /// <summary>Hạn mới khi gia hạn (C05) – nghĩa riêng của đơn gia hạn.</summary>
    public DateOnly? HanMoi { get; set; }
    /// <summary>Hạn xử lý đơn theo cấu hình loại (khung đơn tổng quát, Phần 13.4); chụp lúc gửi.</summary>
    public DateOnly? HanXuLy { get; set; }
    /// <summary>Bước đang chờ xử lý trong luồng duyệt của loại đơn (P2.1b). Bước cuối duyệt xong thì đơn DaDuyet.</summary>
    public int BuocHienTai { get; set; } = 1;
    public long? QuyetDinhId { get; set; }
    public QuyetDinh? QuyetDinh { get; set; }
}

/// <summary>
/// Cấu hình luồng duyệt theo loại đơn (Phần 13.4): vai trò duyệt và số ngày xử lý. Chỉ các loại có dòng ở đây đi qua
/// khung đơn tổng quát; số liệu không hard-code trong code nghiệp vụ (CLAUDE.md §5.4).
/// </summary>
public class CauHinhLuongDon : AuditableEntity
{
    public LoaiDon LoaiDon { get; set; }
    /// <summary>Bước thứ mấy trong luồng (1 = bước đầu). Một loại đơn có N bước, mỗi bước một dòng (P2.1b).</summary>
    public int BuocSo { get; set; } = 1;
    public VaiTroDuyetDon VaiTroDuyet { get; set; }
    /// <summary>Phạm vi dữ liệu của người duyệt ở bước này (P2.1b).</summary>
    public PhamViDuyet PhamVi { get; set; } = PhamViDuyet.CoSo;
    public int SoNgayXuLy { get; set; }
}

/// <summary>Nhật ký chuyển trạng thái – không có cột audit (bản thân đã là log).</summary>
public class LichSuTrangThai : Entity
{
    public long SVTrongDotId { get; set; }
    public SVTrongDot SVTrongDot { get; set; } = null!;
    /// <summary>NULL khi tạo hồ sơ (chưa có trạng thái trước).</summary>
    public TrangThaiSVTrongDot? TuTrangThai { get; set; }
    public TrangThaiSVTrongDot DenTrangThai { get; set; }
    public string? LyDo { get; set; }
    /// <summary>NULL khi job hệ thống chuyển.</summary>
    public long? NguoiThucHienId { get; set; }
    public TaiKhoan? NguoiThucHien { get; set; }
    public long? QuyetDinhId { get; set; }
    public QuyetDinh? QuyetDinh { get; set; }
    public DateTime ThoiDiem { get; set; }
}

/// <summary>Không có cột audit (bản thân là log).</summary>
public class AuditLog : Entity
{
    public DateTime ThoiDiem { get; set; }
    public long? NguoiDungId { get; set; }
    public TaiKhoan? NguoiDung { get; set; }
    public long? CoSoId { get; set; }
    public string LoaiDoiTuong { get; set; } = string.Empty;
    public long? DoiTuongId { get; set; }
    public HanhDongAudit HanhDong { get; set; }
    /// <summary>JSON.</summary>
    public string? GiaTriCu { get; set; }
    /// <summary>JSON.</summary>
    public string? GiaTriMoi { get; set; }
    public string? SoQDBatBuoc { get; set; }
    public string? IpAddress { get; set; }
}

public class LichNhacViec : AuditableEntity
{
    public long SVTrongDotId { get; set; }
    public SVTrongDot SVTrongDot { get; set; } = null!;
    public LoaiNhac LoaiNhac { get; set; }
    public DateOnly HanNgay { get; set; }
    /// <summary>Đã gửi hết mọi email của bản nhắc. false = còn thư chờ (gửi lỗi hoặc chưa gửi) → job gửi lại.</summary>
    public bool DaGui { get; set; }
    public DateTime? GuiLuc { get; set; }
    /// <summary>Số lần thử gửi thư lỗi lớn nhất của bản nhắc (tối đa 5 – <see cref="Upm.Infrastructure.TienDo.EmailChoService"/>).</summary>
    public int SoLanThu { get; set; }
    /// <summary>Lỗi gửi gần nhất của bản nhắc.</summary>
    public string? LoiCuoi { get; set; }

    public ICollection<EmailCho> EmailChos { get; set; } = [];
}

/// <summary>Hàng đợi email theo từng người nhận của một bản nhắc (gửi lại được khi SMTP lỗi, không gửi trùng người đã nhận).</summary>
public class EmailCho : AuditableEntity
{
    public long LichNhacViecId { get; set; }
    public LichNhacViec LichNhacViec { get; set; } = null!;
    public string DiaChi { get; set; } = string.Empty;
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public bool DaGui { get; set; }
    public int SoLanThu { get; set; }
    public string? LoiCuoi { get; set; }
    public DateTime? GuiLuc { get; set; }
}
