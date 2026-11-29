import type { LoaiBanQuyen } from '../../api/models/loai-ban-quyen';
import type { LoaiDon } from '../../api/models/loai-don';
import type { LoaiQuyetDinh } from '../../api/models/loai-quyet-dinh';
import type { TrangThaiLiemChinh } from '../../api/models/trang-thai-liem-chinh';

const TEN_LOAI_DON: Record<LoaiDon, string> = {
  DoiDeTai: 'Đổi đề tài',
  DoiGVHD: 'Đổi GVHD',
  GiaHan: 'Gia hạn mốc',
  HoanBaoVe: 'Hoãn bảo vệ',
  VangBaoVe: 'Vắng bảo vệ',
  XinDung: 'Xin dừng ĐATN',
  KhieuNai: 'Khiếu nại',
  KhieuNaiXetGiao: 'Khiếu nại xét giao',
  PhucKhao: 'Phúc khảo điểm',
  TamDung: 'Tạm dừng',
};

const TEN_TRANG_THAI_LIEM_CHINH: Record<TrangThaiLiemChinh, string> = {
  DangXuLy: 'Đang xử lý',
  DaKetLuan: 'Đã kết luận',
};

const TEN_LOAI_QUYET_DINH: Record<LoaiQuyetDinh, string> = {
  GiaoDATN: 'Giao ĐATN',
  DieuChinh: 'Điều chỉnh',
  ThanhLapHD: 'Thành lập HĐ',
  SuaDiem: 'Sửa điểm',
  Khac: 'Khác',
};

const TEN_LOAI_BAN_QUYEN: Record<LoaiBanQuyen, string> = {
  NopQuyen: 'Nộp quyển',
  BanSuaGap: 'Bản sửa gấp',
  BanSuaSauBV: 'Bản sửa sau bảo vệ',
  BanCuoi: 'Bản cuối',
};

/** Tên loại đơn tiếng Việt; loại chưa đặt tên thì giữ mã. */
export function tenLoaiDon(loai: LoaiDon): string {
  return TEN_LOAI_DON[loai] ?? loai;
}

export function tenTrangThaiLiemChinh(trangThai: TrangThaiLiemChinh): string {
  return TEN_TRANG_THAI_LIEM_CHINH[trangThai];
}

export function tenLoaiQuyetDinh(loai: LoaiQuyetDinh): string {
  return TEN_LOAI_QUYET_DINH[loai];
}

export function tenLoaiBanQuyen(loai: LoaiBanQuyen): string {
  return TEN_LOAI_BAN_QUYEN[loai];
}

/** Ngày hôm nay dạng yyyy-mm-dd (cùng định dạng DateOnly từ API để so sánh chuỗi). */
export function ngayHomNay(d: Date = new Date()): string {
  const thang = String(d.getMonth() + 1).padStart(2, '0');
  const ngay = String(d.getDate()).padStart(2, '0');
  return `${d.getFullYear()}-${thang}-${ngay}`;
}

/** Quá hạn khi hạn xử lý (yyyy-mm-dd) trước ngày so sánh. Không có hạn thì không quá hạn. */
export function coQuaHan(han: string | null | undefined, homNay: string): boolean {
  return !!han && han < homNay;
}

/** Nhãn trạng thái quyết định (P2.1c): nháp sửa tự do, ban hành đã khóa dữ liệu liên quan. */
export function tenTrangThaiQuyetDinh(trangThai: 'Nhap' | 'BanHanh'): string {
  return trangThai === 'BanHanh' ? 'Ban hành' : 'Nháp';
}

/** Chuyển Date của ô chọn ngày sang yyyy-mm-dd (định dạng DateOnly của API). */
export function ngayIsoTuDate(d: Date): string {
  return ngayHomNay(d);
}

/** Chuyển yyyy-mm-dd từ API sang Date (giờ địa phương) để gán vào ô chọn ngày. */
export function dateTuNgayIso(iso: string): Date {
  const [nam, thang, ngay] = iso.split('-').map(Number);
  return new Date(nam, thang - 1, ngay);
}
