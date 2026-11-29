import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { Observable, of } from 'rxjs';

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
                data: { menu: { nhan: 'Trang chủ', icon: 'trang-chu', thuTu: 0 } },
                children: [],
              },
              {
                path: 'dot-datn',
                data: {
                  menu: { nhan: 'Đợt ĐATN', icon: 'dot-datn', thuTu: 10 },
                  quyen: ['Dot.QuanLy'],
                },
                children: [],
              },
              {
                path: 'quan-tri',
                data: {
                  menu: { nhan: 'Quản trị', icon: 'quan-tri', thuTu: 80 },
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

  it('ẩn phần trạng thái máy chủ / API ở cuối trang chủ', async () => {
    const fixture = setup(() =>
      of({ message: 'pong', version: '0.1.0', serverTime: '2026-11-08T20:05:32+07:00' }),
    );
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).not.toContain('Máy chủ hoạt động');
    expect(text).not.toContain('Giờ máy chủ');
    expect(text).not.toContain('UTC');
  });

  it('hiển thị các thẻ Việc cần xử lý cho vai trò Giảng viên (SV đề xuất, Đề tài đang quản lý...)', async () => {
    const nguoiDung = signal({
      id: 2,
      tenDangNhap: 'gv1',
      hoTen: 'Trần Văn Giảng',
      vaiTro: [{ maVaiTro: 'GiangVien', tenVaiTro: 'Giảng viên' }],
      quyen: ['DeTai.DeXuat', 'TienDo.Xem'],
      coSoDuocPhep: [],
    });
    TestBed.configureTestingModule({
      imports: [HomePage],
      providers: [
        provideNzIconsTesting(),
        provideRouter([]),
        {
          provide: SystemService,
          useValue: {
            ping: () =>
              of({ message: 'pong', version: '0.1.0', serverTime: '2026-11-08T20:05:32+07:00' }),
          },
        },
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
    const fixture = TestBed.createComponent(HomePage);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Sinh viên đề xuất đề tài');
    expect(text).toContain('Đề tài đang quản lý');
    expect(text).toContain('Sinh viên đang hướng dẫn & Phiếu giao NV');
  });
});
