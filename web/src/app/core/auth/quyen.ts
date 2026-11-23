/**
 * Mã quyền – khớp `Upm.Domain.PhanQuyen.Quyen` ở backend. Danh sách quyền thực tế của người dùng
 * lấy từ `/api/v1/auth/me` (server là nguồn chuẩn; FE chỉ dùng để ẩn/hiện giao diện).
 */
export const Quyen = {
  TaiKhoanQuanLy: 'TaiKhoan.QuanLy',
  RuleSetQuanLy: 'RuleSet.QuanLy',
  DanhMucQuanLy: 'DanhMuc.QuanLy',
  AuditLogXem: 'AuditLog.Xem',
  /** Quản trị: chuyển vai trò để kiểm thử chức năng (bật bằng QuanTri:ChoPhepChuyenVaiTro). */
  HeThongChuyenVaiTro: 'HeThong.ChuyenVaiTro',
  DotQuanLy: 'Dot.QuanLy',
  XetDieuKienChay: 'XetDieuKien.Chay',
  QuyetDinhGhiNhan: 'QuyetDinh.GhiNhan',
  /** PĐT: quản lý lịch học kỳ theo cơ sở (D01). */
  LichHocKyQuanLy: 'LichHocKy.QuanLy',
  DeTaiDeXuat: 'DeTai.DeXuat',
  DeTaiDuyet: 'DeTai.Duyet',
  PhanCongQuanLy: 'PhanCong.QuanLy',
  HoiDongDeXuat: 'HoiDong.DeXuat',
  LichBaoVeXep: 'LichBaoVe.Xep',
  /** Giáo vụ: vào đợt chỉ để làm lịch bảo vệ – xem hội đồng – quản lý phòng (không có Dot.QuanLy). */
  LichBaoVeQuanLy: 'LichBaoVe.QuanLy',
  DiemChot: 'Diem.Chot',
  DiemSuaSauChot: 'Diem.SuaSauChot',
  SinhVienXem: 'SinhVien.Xem',
  BaoCaoXem: 'BaoCao.Xem',
  HoSoCuaToi: 'HoSo.CuaToi',
  ThuVienTiepNhan: 'ThuVien.TiepNhan',
} as const;

export type MaQuyen = (typeof Quyen)[keyof typeof Quyen];
