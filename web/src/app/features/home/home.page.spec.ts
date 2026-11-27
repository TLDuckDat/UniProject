import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { Observable, of, throwError } from 'rxjs';

import { PingResponse } from '../../api/models';
import { SystemService } from '../../api/services';
import { AuthService } from '../../core/auth/auth.service';
import { HomePage } from './home.page';

describe('HomePage', () => {
  beforeAll(() => registerLocaleData(localeVi));

  function setup(ping: () => Observable<PingResponse>, quyen: string[] = []) {
    const nguoiDung = signal({
      id: 1,
      tenDangNhap: 'pdt',
      hoTen: 'Nguyễn Văn A',
      vaiTro: [{ maVaiTro: 'PhongDaoTao', tenVaiTro: 'Phòng Đào tạo' }],
      quyen,
      coSoDuocPhep: [],
    });
    TestBed.configureTestingModule({
      imports: [HomePage],
      providers: [
        provideNzIconsTesting(),
        provideRouter([
          {
            path: '',
            children: [
              {
                path: '',
                data: { menu: { nhan: 'Trang chủ', icon: 'home', thuTu: 0 } },
                children: [],
              },
              {
                path: 'dot-datn',
                data: {
                  menu: { nhan: 'Đợt ĐATN', icon: 'calendar', thuTu: 10 },
                  quyen: ['Dot.QuanLy'],
                },
                children: [],
              },
              {
                path: 'quan-tri',
                data: {
                  menu: { nhan: 'Quản trị', icon: 'setting', thuTu: 80 },
                  quyen: ['TaiKhoan.QuanLy'],
                },
                children: [],
              },
            ],
          },
        ]),
        { provide: SystemService, useValue: { ping } },
        {
          provide: AuthService,
          useValue: {
            nguoiDung,
            quyen: computed(() => new Set(nguoiDung().quyen)),
            coQuyen: (...q: string[]) => q.some((x) => nguoiDung().quyen.includes(x)),
            coVaiTro: (...v: string[]) =>
              nguoiDung().vaiTro.some((x: { maVaiTro: string }) => v.includes(x.maVaiTro)),
            coSoDangLamViec: signal({ id: 1, maCoSo: 'HCM', tenCoSo: 'Phân hiệu TP.HCM' }),
          },
        },
      ],
    });
    return TestBed.createComponent(HomePage);
  }

  it('chào theo người dùng và vai trò, không hiện cơ sở (chỉ còn một cơ sở)', async () => {
    const fixture = setup(() =>
      of({ message: 'pong', version: '0.1.0', serverTime: '2026-11-08T20:05:32+07:00' }),
    );
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Xin chào, Nguyễn Văn A');
    expect(text).toContain('Phòng Đào tạo');
    expect(text).not.toContain('Phân hiệu TP.HCM');
  });

  it('lối tắt chỉ gồm mục có quyền, không gồm Trang chủ', async () => {
    const fixture = setup(
      () => of({ message: 'pong', version: '0.1.0', serverTime: '2026-11-08T20:05:32+07:00' }),
      ['Dot.QuanLy'],
    );
    await fixture.whenStable();
    const loiTat = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('.loi-tat .o-ten'),
    ).map((x) => x.textContent?.trim());
    expect(loiTat).toEqual(['Đợt ĐATN']);
  });

  it('dòng trạng thái: máy chủ hoạt động, phiên bản và thời gian máy chủ', async () => {
    const fixture = setup(() =>
      of({ message: 'pong', version: '0.1.0', serverTime: '2026-11-08T20:05:32+07:00' }),
    );
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Máy chủ hoạt động');
    expect(text).toContain('0.1.0');
    expect(text).toContain('08/11/2026 20:05:32');
  });

  it('hiển thị trạng thái lỗi khi API không trả lời', async () => {
    const fixture = setup(() => throwError(() => new Error('down')));
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Không gọi được API');
  });
});
