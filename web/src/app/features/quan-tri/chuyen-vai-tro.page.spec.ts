import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { NzMessageService } from 'ng-zorro-antd/message';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { provideNzIcons } from 'ng-zorro-antd/icon';
import { of } from 'rxjs';

import { ChuyenVaiTroService } from '../../api/services/chuyen-vai-tro.service';
import { AuthService } from '../../core/auth/auth.service';
import { APP_ICONS } from '../../core/icons';
import { ChuyenVaiTroPage, moTaPhamVi } from './chuyen-vai-tro.page';

describe('ChuyenVaiTroPage', () => {
  let goiUngVien: unknown[];
  let dongVaiId: number | null;

  function tao(duocBat: boolean) {
    goiUngVien = [];
    dongVaiId = null;
    TestBed.configureTestingModule({
      imports: [ChuyenVaiTroPage],
      providers: [
        provideRouter([]),
        provideNzI18n(vi_VN),
        provideNzIcons(APP_ICONS),
        {
          provide: ChuyenVaiTroService,
          useValue: {
            chuyenVaiTroTrangThai: () => of(duocBat),
            chuyenVaiTroUngVien: (p: unknown) => {
              goiUngVien.push(p);
              return of([
                {
                  taiKhoanId: 9,
                  tenDangNhap: 'giaovu.ct.hn',
                  hoTen: null,
                  vaiTro: [
                    {
                      maVaiTro: 'GiaoVu',
                      tenVaiTro: 'Giáo vụ',
                      maCoSo: 'HN',
                      tenKhoa: 'Khoa Công trình',
                    },
                  ],
                },
              ]);
            },
          },
        },
        {
          provide: AuthService,
          useValue: {
            batDauDongVai: (id: number) => {
              dongVaiId = id;
              return of(undefined);
            },
          },
        },
        {
          provide: NzMessageService,
          useValue: { success: () => undefined, error: () => undefined },
        },
      ],
    });
    const fixture = TestBed.createComponent(ChuyenVaiTroPage);
    fixture.detectChanges();
    return fixture;
  }

  it('cờ tắt: báo rõ, không tải danh sách', () => {
    const fixture = tao(false);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Chức năng đang tắt');
    expect(goiUngVien.length).toBe(0);
  });

  it('tải tài khoản theo vai trò đang chọn và đổi khi chọn vai trò khác', () => {
    const fixture = tao(true);
    expect(goiUngVien[0]).toEqual({ vaiTro: 'PhongDaoTao', q: undefined });
    const theGiaoVu = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button.the'),
    ).find((b) => b.textContent?.includes('Giáo vụ'))!;
    theGiaoVu.click();
    fixture.detectChanges();
    expect(goiUngVien.at(-1)).toEqual({ vaiTro: 'GiaoVu', q: undefined });
    expect(theGiaoVu.getAttribute('aria-checked')).toBe('true');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Giáo vụ · HN / Khoa Công trình',
    );
  });

  it('«Đóng vai» gọi AuthService rồi về trang chủ', () => {
    const fixture = tao(true);
    const router = TestBed.inject(Router);
    let den = '';
    router.navigateByUrl = (u: unknown) => {
      den = String(u);
      return Promise.resolve(true);
    };
    const nut = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button'),
    ).find((b) => b.textContent?.includes('Đóng vai'))!;
    nut.click();
    expect(dongVaiId).toBe(9);
    expect(den).toBe('/');
  });

  it('mô tả phạm vi không có khoa', () => {
    expect(moTaPhamVi({ maVaiTro: 'PhongDaoTao', tenVaiTro: 'Phòng Đào tạo', maCoSo: 'HN' })).toBe(
      'Phòng Đào tạo · HN',
    );
  });
});
