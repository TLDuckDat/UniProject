import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';

import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { GioiHanTepService } from './gioi-han-tep.service';

const MB = 1024 * 1024;

describe('GioiHanTepService', () => {
  function taoService(tepGioiHan: () => unknown): GioiHanTepService {
    TestBed.configureTestingModule({
      providers: [{ provide: TepDinhKemService, useValue: { tepGioiHan } }],
    });
    return TestBed.inject(GioiHanTepService);
  }

  it('đọc giới hạn từ máy chủ một lần và kiểm từng tệp theo loại trước khi tải', () => {
    const goi = vi.fn(() => of({ quyenMB: 100, taiLieuKhacMB: 20, tongMB: 110 }));
    const svc = taoService(goi);
    const ketQua: (string | null)[] = [];

    svc
      .kiemFile({ name: 'lon.pdf', size: 25 * MB }, 'TaiLieuKhac')
      .subscribe((x) => ketQua.push(x));
    svc.kiemFile({ name: 'nho.pdf', size: 1 * MB }, 'TaiLieuKhac').subscribe((x) => ketQua.push(x));
    svc
      .kiemFile({ name: 'quyen.pdf', size: 25 * MB }, 'QuyenDATN')
      .subscribe((x) => ketQua.push(x));

    expect(goi).toHaveBeenCalledTimes(1);
    expect(ketQua[0]).toContain('vượt giới hạn 20 MB');
    expect(ketQua[1]).toBeNull();
    expect(ketQua[2]).toBeNull();
  });

  it('không đọc được giới hạn thì không chặn người dùng (kiểm trả null, máy chủ vẫn kiểm)', () => {
    const svc = taoService(() => throwError(() => new Error('mất mạng')));
    let ketQua: string | null | undefined;
    svc.kiemFile({ name: 'lon.pdf', size: 500 * MB }, 'QuyenDATN').subscribe((x) => (ketQua = x));
    expect(ketQua).toBeNull();
  });
});
