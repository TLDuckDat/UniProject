// ERD-02 · Cấu hình & dữ liệu đồng bộ (docs/thiet-ke.md).
using Upm.Domain.Common;
using Upm.Domain.Enums;

namespace Upm.Domain.Entities;

/// <summary>Phiên bản quy chế (UTC-2021, UTC-2026…). Gắn theo KHÓA sinh viên qua RuleSetKhoaHoc.</summary>
public class RuleSet : AuditableEntity
{
    public string MaRuleSet { get; set; } = string.Empty;
    public string TenRuleSet { get; set; } = string.Empty;
    public string? CanCuPhapLy { get; set; }
    public int MaxTCChuaTichLuy { get; set; }
    public decimal GpaBaoVeMin { get; set; }
    public decimal GpaTotNghiepMin { get; set; }
    public decimal DiemDatDATN { get; set; }
    /// <summary>O1 (đã chốt 23/11/2026): trọng số quá trình; HĐ = 1 − QT. Áp cho toàn trường, Bộ môn KHÔNG ghi đè
    /// (QĐ 2006/QĐ-ĐHGTVT: Điểm ĐATN = 0,4 × QT + 0,6 × BV).</summary>
    public decimal TrongSoQT { get; set; }
    public decimal HeSoThoiGianToiDa { get; set; }
    public int MinTVHoiDong { get; set; }
    public int MaxTVHoiDong { get; set; }
    /// <summary>⚠O6.</summary>
    public decimal NguongHaHangHocLaiPct { get; set; }
    public bool HaHangKhiKyLuat { get; set; }
    public DateOnly HieuLucTu { get; set; }
    public DateOnly? HieuLucDen { get; set; }
    /// <summary>O2 (đã chốt 23/11/2026): RuleSet bị vô hiệu thì không gán được cho khóa nào (UTC-2026). Giữ lại để không mất
    /// cơ chế RuleSet theo khóa và lịch sử; bật/tắt chỉ qua migration, không qua API.</summary>
    public bool DaVoHieu { get; set; }
    /// <summary>BA: học lại lấy lần gần nhất hoặc điểm cao nhất (mặc định LanGanNhat, chờ BA xác nhận).</summary>
    public CachLayDiemHocLai CachLayDiemHocLai { get; set; } = CachLayDiemHocLai.LanGanNhat;
    /// <summary>Số vòng đọc lại sau sửa gấp (K3/D08). 0 = GVĐD không được chọn sửa gấp ở lần đọc đầu.</summary>
    public int SoVongSuaGap { get; set; } = 1;
    /// <summary>E06: số ngày làm việc để nộp minh chứng vắng có lý do, tính từ ngày bảo vệ. Mặc định 5 (BA xác nhận là hạn nộp).</summary>
    public int SoNgayNopMinhChungVang { get; set; } = 5;
    /// <summary>13.1: hạn nộp bản cuối (bản sửa sau bảo vệ), tính bằng ngày lịch kể từ buổi bảo vệ. Mặc định 14 (BA trả lời).</summary>
    public int SoNgayNopBanCuoi { get; set; } = 14;
    /// <summary>13.2 · G01 (BA trả lời): bật = chặn đẩy xét tốt nghiệp khi chưa có bản cuối được Thư viện tiếp nhận. Mặc định bật.</summary>
    public bool ChanXetKhiThieuBanCuoi { get; set; } = true;
    /// <summary>13.2 · G05 (chỉ gợi ý): ngưỡng GPA cuối để xếp loại. UTC-2021 theo TT 08/2021 (Xuất sắc 3,60–4,00; Giỏi 3,20–&lt;3,60; Khá 2,50–&lt;3,20; Trung bình 2,00–&lt;2,50), BA đã đối chiếu. UTC-2026 giữ giá trị này, chờ quy chế mới.</summary>
    public decimal NguongXepLoaiXuatSac { get; set; } = 3.60m;
    public decimal NguongXepLoaiGioi { get; set; } = 3.20m;
    public decimal NguongXepLoaiKha { get; set; } = 2.50m;
}

public class RuleSetKhoaHoc : AuditableEntity
{
    public long RuleSetId { get; set; }
    public RuleSet RuleSet { get; set; } = null!;
    public int KhoaHocTu { get; set; }
    /// <summary>NULL = không giới hạn trên (vd K67 trở đi).</summary>
    public int? KhoaHocDen { get; set; }
}

public class ThamSoBoMon : AuditableEntity
{
    public long BoMonId { get; set; }
    public BoMon BoMon { get; set; } = null!;
    public long RuleSetId { get; set; }
    public RuleSet RuleSet { get; set; } = null!;
    // O1 (đã chốt): KHÔNG có trọng số QT/HĐ ở Bộ môn – trọng số lấy từ RuleSet cho toàn trường.
    public bool TachDiemKhac { get; set; }
    /// <summary>1–3 ngày.</summary>
    public byte SoNgaySuaGapToiDa { get; set; }
    /// <summary>⚠O4.</summary>
    public bool DungHanKhiNghiTamThoi { get; set; }
}

public class ThamSoDaoVan : AuditableEntity
{
    public long KhoaId { get; set; }
    public Khoa Khoa { get; set; } = null!;
    public long? RuleSetId { get; set; }
    public RuleSet? RuleSet { get; set; }
    public LoaiChuongTrinh ChuongTrinh { get; set; }
    public bool Bat { get; set; }
    /// <summary>20–25%.</summary>
    public decimal NguongPhanTram { get; set; }
}

public class HocPhan : AuditableEntity
{
    public string MaHP { get; set; } = string.Empty;
    public string TenHP { get; set; } = string.Empty;
    public int SoTC { get; set; }
    public LoaiHocPhan LoaiHP { get; set; }
    public bool TinhDiem { get; set; } = true;
}

public class CTDTHocPhan : AuditableEntity
{
    public long CTDTId { get; set; }
    public ChuongTrinhDaoTao CTDT { get; set; } = null!;
    public long HocPhanId { get; set; }
    public HocPhan HocPhan { get; set; } = null!;
    public int HocKyKeHoach { get; set; }
    public bool LaHPThayTheDATN { get; set; }
}

/// <summary>Đồng bộ từ QLĐT (1:1 với SinhVien). Không có cột audit – đã có DongBoLuc.</summary>
public class ThongTinTienDoSV : Entity
{
    public long SinhVienId { get; set; }
    public SinhVien SinhVien { get; set; } = null!;
    public string KyCuoiKeHoach { get; set; } = string.Empty;
    /// <summary>GPA tích lũy chính thức từ QLĐT (nếu đã đồng bộ). Null → hệ thống tự tính từ bảng điểm.</summary>
    public decimal? GpaChinhThuc { get; set; }
    /// <summary>2 × thời gian chuẩn.</summary>
    public DateOnly HanToiDa { get; set; }
    public bool DungTienDo { get; set; }
    public DateTime DongBoLuc { get; set; }
    public string? NguonDongBo { get; set; }
    /// <summary>13.2 · G03 (chỉ cảnh báo): trạng thái chứng chỉ từ QLĐT. Null = chưa có dữ liệu; true = đạt; false = chưa đạt.</summary>
    public bool? ChungChiNgoaiNgu { get; set; }
    public bool? ChungChiGDQP { get; set; }
    public bool? ChungChiGDTC { get; set; }
}

/// <summary>Đồng bộ từ QLĐT – hệ thống ĐATN chỉ đọc. Không có cột audit – đã có DongBoLuc.</summary>
public class BangDiem : Entity
{
    public long SinhVienId { get; set; }
    public SinhVien SinhVien { get; set; } = null!;
    public long HocPhanId { get; set; }
    public HocPhan HocPhan { get; set; } = null!;
    public string HocKy { get; set; } = string.Empty;
    public int LanHoc { get; set; } = 1;
    public decimal? Diem10 { get; set; }
    public string? DiemChu { get; set; }
    public decimal? Diem4 { get; set; }
    public TrangThaiDiem TrangThaiDiem { get; set; }
    public string NguonDongBo { get; set; } = string.Empty;
    public DateTime DongBoLuc { get; set; }
}

/// <summary>Đồng bộ từ CTSV. Không có cột audit – nguồn đồng bộ ghi ở NguonCTSV.</summary>
public class KyLuatSV : Entity
{
    public long SinhVienId { get; set; }
    public SinhVien SinhVien { get; set; } = null!;
    public string MucKyLuat { get; set; } = string.Empty;
    public DateOnly TuNgay { get; set; }
    public DateOnly? DenNgay { get; set; }
    public bool DinhChiHocTap { get; set; }
    public bool TruyCuuHinhSu { get; set; }
    public string NguonCTSV { get; set; } = string.Empty;
    public string? NguonDongBo { get; set; }
    public DateTime? DongBoLuc { get; set; }
}
