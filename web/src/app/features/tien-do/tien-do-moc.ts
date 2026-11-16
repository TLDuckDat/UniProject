import type { MocTienDoItem } from '../../api/models/moc-tien-do-item';

/**
 * Luật sửa mốc tiến độ ở FE (chỉ để ẩn/hiện và cảnh báo sớm; server kiểm lại là nguồn chuẩn):
 * - Hạn mới phải nằm giữa hạn mốc trước và hạn mốc sau (thứ tự M1 < M2 < M3).
 * - Mốc đã qua hạn: chỉ Phòng ĐT được sửa; Trưởng BM chỉ xem.
 * Ngày theo chuỗi ISO `YYYY-MM-DD` (so sánh chuỗi đúng thứ tự thời gian).
 */

/** Hôm nay theo giờ Việt Nam dạng `YYYY-MM-DD`. */
export function homNayIso(now: Date = new Date()): string {
  const vn = new Date(now.getTime() + 7 * 60 * 60 * 1000);
  return vn.toISOString().slice(0, 10);
}

export function daQuaHan(ngayHan: string, homNay: string): boolean {
  return ngayHan < homNay;
}

/** Trả về thông báo lỗi nếu hạn mới vi phạm thứ tự mốc; null nếu hợp lệ. */
export function kiemTraHanMoi(
  moc: MocTienDoItem,
  ngayHanMoi: string,
  danhSach: readonly MocTienDoItem[],
): string | null {
  if (!ngayHanMoi) {
    return 'Chọn hạn mới cho mốc.';
  }
  const truoc = danhSach
    .filter((m) => m.maMoc < moc.maMoc)
    .sort((a, b) => (a.maMoc < b.maMoc ? 1 : -1))[0];
  const sau = danhSach
    .filter((m) => m.maMoc > moc.maMoc)
    .sort((a, b) => (a.maMoc < b.maMoc ? -1 : 1))[0];
  if (truoc && ngayHanMoi < truoc.ngayHan) {
    return `Hạn mới không được trước hạn mốc trước (${truoc.ngayHan}).`;
  }
  if (sau && ngayHanMoi > sau.ngayHan) {
    return `Hạn mới không được sau hạn mốc sau (${sau.ngayHan}).`;
  }
  return null;
}

/** Ai được bấm "Sửa" trên một mốc. */
export function coTheSuaMoc(
  moc: MocTienDoItem,
  homNay: string,
  laPhongDaoTao: boolean,
  laTruongBoMon: boolean,
): boolean {
  if (laPhongDaoTao) {
    return true;
  }
  return laTruongBoMon && !daQuaHan(moc.ngayHan, homNay);
}

/** Cảnh báo khi đổi hạn mốc đã có SV nộp báo cáo; null nếu không ảnh hưởng. */
export function canhBaoAnhHuong(soSVDaNop: number): string | null {
  return soSVDaNop > 0
    ? `Đổi hạn sẽ ảnh hưởng ${soSVDaNop} sinh viên đã nộp báo cáo ở mốc này (trạng thái đạt/chưa đạt có thể thay đổi).`
    : null;
}
