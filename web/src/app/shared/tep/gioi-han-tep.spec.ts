import { dinhDangMB, gioiHanMB, loiVuotGioiHan, type GioiHanTepDuLieu } from './gioi-han-tep';

const gioiHan: GioiHanTepDuLieu = { quyenMB: 100, taiLieuKhacMB: 20, tongMB: 100 };
const MB = 1024 * 1024;

describe('gioi-han-tep', () => {
  it('chọn đúng ngưỡng theo loại tệp', () => {
    expect(gioiHanMB(gioiHan, 'QuyenDATN')).toBe(100);
    expect(gioiHanMB(gioiHan, 'TaiLieuKhac')).toBe(20);
  });

  it('tệp đúng bằng ngưỡng được phép, vượt 1 byte thì báo lỗi', () => {
    expect(loiVuotGioiHan({ name: 'scan.pdf', size: 20 * MB }, gioiHan, 'TaiLieuKhac')).toBeNull();
    expect(
      loiVuotGioiHan({ name: 'scan.pdf', size: 20 * MB + 1 }, gioiHan, 'TaiLieuKhac'),
    ).not.toBeNull();
  });

  it('thông điệp nêu tên tệp, dung lượng và giới hạn của đúng loại', () => {
    const loi = loiVuotGioiHan({ name: 'quyen.pdf', size: 105 * MB }, gioiHan, 'QuyenDATN');
    expect(loi).toContain('Quyển ĐATN');
    expect(loi).toContain('«quyen.pdf»');
    expect(loi).toContain('105 MB');
    expect(loi).toContain('vượt giới hạn 100 MB');
  });

  it('quyển 105 MB đi qua được tệp khác nhưng không qua được ngưỡng quyển khi vượt 100 MB', () => {
    const tep = { name: 'x.pdf', size: 105 * MB };
    expect(loiVuotGioiHan(tep, gioiHan, 'TaiLieuKhac')).toContain('vượt giới hạn 20 MB');
    expect(loiVuotGioiHan(tep, gioiHan, 'QuyenDATN')).toContain('vượt giới hạn 100 MB');
  });

  it('số MB dùng dấu phẩy và một chữ số thập phân', () => {
    expect(dinhDangMB(1.5 * MB)).toBe('1,5');
    expect(dinhDangMB(3 * MB)).toBe('3');
  });
});
