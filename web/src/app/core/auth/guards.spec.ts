import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';

import { AuthService } from './auth.service';
import { authGuard, khachGuard, roleGuard } from './guards';

describe('guards', () => {
  const daDangNhap = signal(false);
  let quyen: string[] = [];
  let vaiTro: string[] = [];

  beforeEach(() => {
    daDangNhap.set(false);
    quyen = [];
    vaiTro = [];
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            daDangNhap,
            coQuyen: (...q: string[]) => q.some((x) => quyen.includes(x)),
            coVaiTro: (...v: string[]) => v.some((x) => vaiTro.includes(x)),
          },
        },
      ],
    });
  });

  const chay = (fn: () => unknown) => TestBed.runInInjectionContext(fn);
  const url = (v: unknown) => TestBed.inject(Router).serializeUrl(v as UrlTree);
  const route = (data: Record<string, unknown>) => ({ data }) as unknown as ActivatedRouteSnapshot;

  it('authGuard: chưa đăng nhập → /dang-nhap kèm returnUrl, bỏ qua /, /403, /dang-nhap', () => {
    const kq = chay(() => authGuard(route({}), { url: '/de-tai' } as RouterStateSnapshot));
    const kqHome = chay(() => authGuard(route({}), { url: '/' } as RouterStateSnapshot));
    const kq403 = chay(() => authGuard(route({}), { url: '/403' } as RouterStateSnapshot));
    const kqLogin = chay(() => authGuard(route({}), { url: '/dang-nhap' } as RouterStateSnapshot));

    expect(url(kq)).toBe('/dang-nhap?returnUrl=%2Fde-tai');
    expect(url(kqHome)).toBe('/dang-nhap');
    expect(url(kq403)).toBe('/dang-nhap');
    expect(url(kqLogin)).toBe('/dang-nhap');
  });

  it('authGuard: đã đăng nhập → cho qua', () => {
    daDangNhap.set(true);

    expect(chay(() => authGuard(route({}), { url: '/' } as RouterStateSnapshot))).toBe(true);
  });

  it('khachGuard: đã đăng nhập thì không vào trang đăng nhập nữa', () => {
    daDangNhap.set(true);

    expect(url(chay(() => khachGuard(route({}), {} as RouterStateSnapshot)))).toBe('/');
  });

  it('roleGuard: thiếu quyền nhưng có vai trò ở hoacVaiTro → cho qua; không có vai trò đó → /403', () => {
    quyen = ['DeTai.DeXuat'];
    const data = { quyen: ['HoiDong.DeXuat'], hoacVaiTro: ['GiangVien'] };

    expect(url(chay(() => roleGuard(route(data), {} as RouterStateSnapshot)))).toBe('/403');
    vaiTro = ['GiangVien'];
    expect(chay(() => roleGuard(route(data), {} as RouterStateSnapshot))).toBe(true);
  });

  it('roleGuard: thiếu quyền → /403', () => {
    quyen = ['SinhVien.Xem'];

    const kq = chay(() => roleGuard(route({ quyen: ['Dot.QuanLy'] }), {} as RouterStateSnapshot));

    expect(url(kq)).toBe('/403');
  });

  it('roleGuard: vaiTro chặn Quản trị vào route chỉ dành cho Giảng viên / Sinh viên', () => {
    vaiTro = ['QuanTri'];
    const data = { vaiTro: ['GiangVien', 'SinhVien'] };

    expect(url(chay(() => roleGuard(route(data), {} as RouterStateSnapshot)))).toBe('/403');
    vaiTro = ['GiangVien'];
    expect(chay(() => roleGuard(route(data), {} as RouterStateSnapshot))).toBe(true);
  });

  it('roleGuard: có MỘT trong các quyền → cho qua', () => {
    quyen = ['DeTai.Duyet'];

    const kq = chay(() =>
      roleGuard(route({ quyen: ['DeTai.DeXuat', 'DeTai.Duyet'] }), {} as RouterStateSnapshot),
    );

    expect(kq).toBe(true);
  });
});
