import type { DotTomTat } from '../../api/models/dot-tom-tat';
import { chonDotThongMinh } from './dot-lam-viec.service';

describe('chonDotThongMinh', () => {
  const dotTuongLai: DotTomTat = {
    id: 2,
    coSoId: 1,
    maDot: 'DEMO-HK2-26-27',
    tenDot: 'Đợt làm lại HK2 (tương lai)',
    namHoc: '2026-2027',
    hocKy: 2,
    trangThai: 'Mo',
    ngayBatDau: '2027-03-01',
    soHoSo: 0,
  };

  const dotHienHanh: DotTomTat = {
    id: 1,
    coSoId: 1,
    maDot: 'DEMO-HK1-26-27',
    tenDot: 'Đợt chính HK1',
    namHoc: '2026-2027',
    hocKy: 1,
    trangThai: 'Mo',
    ngayBatDau: '2026-10-12',
    soHoSo: 20,
  };

  it('ưu tiên đợt đang diễn ra và có hồ sơ thay vì đợt tương lai rỗng xếp đầu danh sách', () => {
    const kq = chonDotThongMinh([dotTuongLai, dotHienHanh], '2026-12-17');
    expect(kq?.id).toBe(1);
  });

  it('ưu tiên đợt sinh viên có hồ sơ kể cả khi ngày bắt đầu ở tương lai', () => {
    const dotSvDangKy: DotTomTat = { ...dotTuongLai, soHoSo: 1 };
    const dotCuKhongCoSv: DotTomTat = { ...dotHienHanh, soHoSo: 0 };
    const kq = chonDotThongMinh([dotCuKhongCoSv, dotSvDangKy], '2026-12-17');
    expect(kq?.id).toBe(2);
  });

  it('trả null khi danh sách rỗng', () => {
    expect(chonDotThongMinh([], '2026-12-17')).toBeNull();
  });
});
