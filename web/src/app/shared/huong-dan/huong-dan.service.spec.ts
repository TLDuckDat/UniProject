import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { AuthService } from '../../core/auth/auth.service';
import { HuongDanService } from './huong-dan.service';

describe('HuongDanService', () => {
  const nguoiDung = signal<{ tenDangNhap: string } | null>({ tenDangNhap: 'admin' });
  let vaiTros: string[] = ['QuanTri'];

  beforeEach(() => {
    localStorage.clear();
    nguoiDung.set({ tenDangNhap: 'admin' });
    vaiTros = ['QuanTri'];

    TestBed.configureTestingModule({
      providers: [
        HuongDanService,
        {
          provide: AuthService,
          useValue: {
            nguoiDung,
            coVaiTro: (...v: string[]) => v.some((x) => vaiTros.includes(x)),
          },
        },
      ],
    });
  });

  it('mặc định bật hướng dẫn và lưu riêng từng tài khoản vào localStorage', () => {
    const svc = TestBed.inject(HuongDanService);

    expect(svc.hienHuongDan()).toBe(true);

    svc.datHienHuongDan(false);
    expect(svc.hienHuongDan()).toBe(false);
    expect(localStorage.getItem('upm.huongDan.admin')).toBe('0');

    nguoiDung.set({ tenDangNhap: 'pdt' });
    expect(svc.hienHuongDan()).toBe(true);

    svc.datHienHuongDan(false);
    expect(localStorage.getItem('upm.huongDan.pdt')).toBe('0');

    nguoiDung.set({ tenDangNhap: 'admin' });
    svc.datHienHuongDan(true);
    expect(svc.hienHuongDan()).toBe(true);
    expect(localStorage.getItem('upm.huongDan.admin')).toBe('1');
  });

  it('xác định actor mặc định theo vai trò khi mở sổ tay', () => {
    const svc = TestBed.inject(HuongDanService);

    vaiTros = ['PhongDaoTao'];
    svc.moSoTay();
    expect(svc.drawerMo()).toBe(true);
    expect(svc.actorDangXem()).toBe('PhongDaoTao');

    vaiTros = ['SinhVien'];
    svc.moSoTay('TruongBoMon');
    expect(svc.actorDangXem()).toBe('TruongBoMon');

    svc.dongSoTay();
    expect(svc.drawerMo()).toBe(false);
  });
});
