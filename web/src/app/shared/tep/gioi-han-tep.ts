/**
 * Giới hạn tải tệp phía giao diện (Phần 15.4). Ngưỡng lấy từ máy chủ (GET api/v1/tep/gioi-han), không hard-code.
 * Máy chủ vẫn là nơi kiểm cuối cùng; kiểm ở đây chỉ để báo lỗi TRƯỚC khi tải lên.
 */

/** Loại tệp: quyển ĐATN (NopQuyen, BanSuaGap, BanSuaSauBV, BanCuoi) hoặc tệp khác (scan QĐ, minh chứng, báo cáo, import). */
export type LoaiTepTaiLen = 'QuyenDATN' | 'TaiLieuKhac';

export interface GioiHanTepDuLieu {
  readonly quyenMB: number;
  readonly taiLieuKhacMB: number;
  readonly tongMB: number;
}

const MOT_MB = 1024 * 1024;

export function gioiHanMB(gioiHan: GioiHanTepDuLieu, loai: LoaiTepTaiLen): number {
  return loai === 'QuyenDATN' ? gioiHan.quyenMB : gioiHan.taiLieuKhacMB;
}

/** Số MB hiển thị theo tiếng Việt: dấu phẩy, tối đa một chữ số thập phân. */
export function dinhDangMB(bytes: number): string {
  return (bytes / MOT_MB).toLocaleString('vi-VN', { maximumFractionDigits: 1 });
}

/** Thông điệp lỗi nếu tệp vượt giới hạn của loại; null nếu tệp hợp lệ. */
export function loiVuotGioiHan(
  tep: { readonly name: string; readonly size: number },
  gioiHan: GioiHanTepDuLieu,
  loai: LoaiTepTaiLen,
): string | null {
  const mb = gioiHanMB(gioiHan, loai);
  if (tep.size <= mb * MOT_MB) {
    return null;
  }
  const ten = loai === 'QuyenDATN' ? 'Quyển ĐATN' : 'Tệp';
  return `${ten} «${tep.name}» dung lượng ${dinhDangMB(tep.size)} MB, vượt giới hạn ${mb} MB. Hãy nén tệp hoặc tách nhỏ rồi chọn lại.`;
}
