import type { MocTienDoItem } from '../../api/models/moc-tien-do-item';
import {
  canhBaoAnhHuong,
  coTheSuaMoc,
  daQuaHan,
  homNayIso,
  kiemTraHanMoi,
} from './tien-do-moc';

function moc(maMoc: 'M1' | 'M2' | 'M3', ngayHan: string, soSVDaNop = 0): MocTienDoItem {
  return {
    id: Number(maMoc.slice(1)),
    dotId: 1,
    maMoc,
    ngayHan,
    tuanTu: 1,
    tuanDen: 2,
    soSVDaNop,
    yeuCauToiThieuPct: maMoc === 'M2' ? 60 : null,
  };
}

const DS = [moc('M1', '2026-12-01'), moc('M2', '2027-01-15'), moc('M3', '2027-02-10')];

describe('tien-do-moc: luật sửa mốc (FE)', () => {
  it('hạn mới không được trước mốc trước hoặc sau mốc sau', () => {
    expect(kiemTraHanMoi(DS[1], '2026-11-30', DS)).toContain('trước hạn mốc trước');
    expect(kiemTraHanMoi(DS[1], '2027-02-11', DS)).toContain('sau hạn mốc sau');
  });

  it('hạn nằm trong khoảng hợp lệ (kể cả bằng biên) → không lỗi', () => {
    expect(kiemTraHanMoi(DS[1], '2026-12-01', DS)).toBeNull();
    expect(kiemTraHanMoi(DS[1], '2027-02-10', DS)).toBeNull();
  });

  it('mốc đầu và mốc cuối chỉ bị giới hạn một phía', () => {
    expect(kiemTraHanMoi(DS[0], '2026-06-01', DS)).toBeNull();
    expect(kiemTraHanMoi(DS[2], '2027-03-01', DS)).toBeNull();
  });

  it('chưa chọn hạn → báo lỗi', () => {
    expect(kiemTraHanMoi(DS[0], '', DS)).toContain('Chọn hạn mới');
  });

  it('mốc đã qua hạn: chỉ Phòng ĐT được sửa, BM chỉ xem', () => {
    const homNay = '2027-01-01';
    const daQua = moc('M1', '2026-12-01');
    const chuaQua = moc('M2', '2027-01-15');
    expect(daQuaHan(daQua.ngayHan, homNay)).toBe(true);
    expect(coTheSuaMoc(daQua, homNay, true, false)).toBe(true);
    expect(coTheSuaMoc(daQua, homNay, false, true)).toBe(false);
    expect(coTheSuaMoc(chuaQua, homNay, false, true)).toBe(true);
    expect(coTheSuaMoc(chuaQua, homNay, false, false)).toBe(false);
  });

  it('cảnh báo ảnh hưởng khi mốc đã có SV nộp; không cảnh báo khi chưa có', () => {
    expect(canhBaoAnhHuong(0)).toBeNull();
    expect(canhBaoAnhHuong(3)).toContain('ảnh hưởng 3 sinh viên');
  });

  it('homNayIso trả về YYYY-MM-DD theo giờ Việt Nam', () => {
    // 2026-11-09 18:30 UTC = 2026-11-10 01:30 giờ Việt Nam.
    expect(homNayIso(new Date('2026-11-09T18:30:00Z'))).toBe('2026-11-10');
  });
});
