// Enum nghiệp vụ theo docs/thiet-ke.md (ERD-01 … ERD-07). Lưu xuống DB dạng chuỗi (tên thành viên),
// vì vậy KHÔNG đổi tên thành viên khi đã có dữ liệu.
namespace Upm.Domain.Enums;

// ---------- ERD-01 · Tổ chức & nhân sự ----------
public enum KhoiNganh { KyThuat, KinhTe }

public enum LoaiGiangVien { CoHuu, ThinhGiang, NgoaiTruong }

public enum TrangThaiHocTap { DangHoc, NghiTamThoi, BuocThoiHoc, DaThoiHoc, DaTotNghiep }

public enum HeDaoTao { CuNhan, KySuChuyenSau }

/// <summary>Dùng chung cho ChuongTrinhDaoTao.ChuongTrinh và ThamSoDaoVan.ChuongTrinh.</summary>
public enum LoaiChuongTrinh { DaiTra, CLC, TienTien }

public enum LoaiTaiKhoan { NoiBo, SV, GV, HeThongNgoai }

// ---------- ERD-02 · Cấu hình & dữ liệu đồng bộ ----------
public enum LoaiHocPhan { GDQP, GDTC, TTTN, DATN, Thuong }

/// <summary>I = hoãn thi, X = thiếu dữ liệu, R = miễn/công nhận TC (đã tích lũy, không vào GPA).</summary>
public enum TrangThaiDiem { Dat, I, X, R, DangHoc, Rot }

// ---------- ERD-03 · Đợt & xét điều kiện giao ----------
public enum TrangThaiDot { Mo, DangChay, Dong }

public enum LoaiXet { Giao, BaoVe, XetLai }

public enum LoaiNo { No, DangHoc, DiemI, DiemX, TTTNCong }

// ---------- ERD-04 · Đề tài, phân công, tiến độ ----------
public enum MaMocTienDo { M1, M2, M3 }

public enum LoaiDeTai { LyThuyet, CheTao, HeThong }

public enum NguonDeXuat { GV, SV }

public enum TrangThaiDuyetDeTai { Nhap, ChoDuyet, DaDuyet, TuChoi }

public enum KetQuaTienDo { Dat, CanhBao, KhongNop }

public enum TrangThaiNguyenVong { ChoDuyet, TrungTuyen, Truot }

public enum VaiTroPhanCong { GVHD, GVDD, DongHD }

// ---------- ERD-05 · Quyển, đọc duyệt, đạo văn ----------
public enum LoaiBanQuyen { NopQuyen, BanSuaGap, BanSuaSauBV, BanCuoi }

public enum KetQuaDocDuyetLoai { DongY, SuaGap, KhongDongY }

/// <summary>BA xác nhận: học lại môn lấy lần học gần nhất (mặc định) hoặc điểm cao nhất (RuleSet.CachLayDiemHocLai).</summary>
public enum CachLayDiemHocLai { LanGanNhat, CaoNhat }

// ---------- ERD-06 · Hội đồng, bảo vệ, điểm ----------
public enum HinhThucBaoVe { TrucTiep, TrucTuyen }

public enum TrangThaiHoiDong { Nhap, DaDuyet, DaMoPhien, DaChot }

public enum ChucDanhHoiDong { ChuTich, ThuKy, UyVien }

public enum TrangThaiLichBaoVe { DuKien, DaBaoVe, VangCoLyDo, VangKhongLyDo, BaoVeBu }

// ---------- ERD-07 · Quyết định, đơn từ, log ----------
public enum LoaiQuyetDinh { GiaoDATN, DieuChinh, ThanhLapHD, SuaDiem, Khac }

public enum LoaiDon { DoiDeTai, DoiGVHD, GiaHan, HoanBaoVe, VangBaoVe, XinDung, KhieuNai, KhieuNaiXetGiao, PhucKhao, TamDung }

/// <summary>Vai trò được cấu hình duyệt một loại đơn (Phần 13.4); phạm vi kiểm riêng qua IScopeFilter.</summary>
public enum VaiTroDuyetDon { GVHD, TruongBoMon, PhongDaoTao }

/// <summary>Phạm vi dữ liệu của người duyệt ở một bước (P2.1b): cơ sở, bộ môn, hoặc hồ sơ mà người đó là GVHD.</summary>
public enum PhamViDuyet { CoSo, BoMon, HoSoGVHD }

/// <summary>Trạng thái quyết định (P2.1c): Nháp sửa tự do; Ban hành đã gắn số + bản scan và khóa dữ liệu liên quan.</summary>
public enum TrangThaiQuyetDinh { Nhap, BanHanh }

/// <summary>Trạng thái hồ sơ liêm chính (Phần 13.6): đang xử lý hoặc đã kết luận.</summary>
public enum TrangThaiLiemChinh { DangXuLy, DaKetLuan }

public enum TrangThaiDonTu { ChoXuLy, DaDuyet, TuChoi }

public enum HanhDongAudit { Insert, Update, Delete, Transition }

public enum LoaiNhac { MocTienDo, HanDocDuyet, HanSuaGap, HanHocKyLienKe, HanBanCuoi, QuaHanMocTienDo, CanhBaoBaoCaoTienDo, DuDieuKienBaoVe, QuaHanHoanBaoVe }
