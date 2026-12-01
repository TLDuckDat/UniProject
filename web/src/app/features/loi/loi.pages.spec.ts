import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';

import { AuthService } from '../../core/auth/auth.service';
import { ForbiddenPage } from './loi.pages';

describe('ForbiddenPage', () => {
  function setup(opts: { vaiTro: { maVaiTro: string; tenVaiTro: string }[]; quyen: string[] }) {
    const nguoiDung = signal({
      id: 1,
      tenDangNhap: 'tester',
      hoTen: 'Tài khoản kiểm thử',
      vaiTro: opts.vaiTro,
      quyen: opts.quyen,
      coSoDuocPhep: [],
    });

    TestBed.configureTestingModule({
      imports: [ForbiddenPage],
      providers: [
        provideRouter([]),
        provideNzIconsTesting(),
        {
          provide: AuthService,
          useValue: {
            nguoiDung,
            coVaiTro: (...v: string[]) => v.some((x) => opts.vaiTro.some((r) => r.maVaiTro === x)),
            coQuyen: (...q: string[]) => q.some((x) => opts.quyen.includes(x)),
          },
        },
      ],
    });

    const fixture = TestBed.createComponent(ForbiddenPage);
    fixture.detectChanges();
    return fixture;
  }

  it('với Quản trị (admin): hiển thị hướng dẫn Đổi vai (Ctrl+K) và lối tắt Quản trị hệ thống', () => {
    const fixture = setup({
      vaiTro: [{ maVaiTro: 'QuanTri', tenVaiTro: 'Quản trị hệ thống' }],
      quyen: ['TaiKhoan.QuanLy', 'HeThong.ChuyenVaiTro'],
    });
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('403 – Không có quyền truy cập');
    expect(text).toContain('Lưu ý cho Quản trị hệ thống (admin)');
    expect(text).toContain('Khu Quản trị hệ thống');
    expect(text).toContain('Đổi vai kiểm thử');
    expect(text).toContain('Về trang chủ');
  });

  it('với Sinh viên: hiển thị gợi ý điều hướng và lối vào Hồ sơ ĐATN của tôi', () => {
    const fixture = setup({
      vaiTro: [{ maVaiTro: 'SinhVien', tenVaiTro: 'Sinh viên' }],
      quyen: ['HoSo.CuaToi'],
    });
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Gợi ý điều hướng');
    expect(text).toContain('Hồ sơ ĐATN của tôi');
    expect(text).not.toContain('Khu Quản trị hệ thống');
  });
});
