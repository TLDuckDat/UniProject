import { inject } from '@angular/core';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  Router,
  RouterStateSnapshot,
} from '@angular/router';

import { AuthService } from './auth.service';

/**
 * Dữ liệu route khai báo quyền: `data: { quyen: ['Dot.QuanLy'] }` (có MỘT trong các quyền là đủ).
 * `hoacVaiTro`: lối vào THAY THẾ theo vai trò – có một vai trò này thì vào được dù thiếu `quyen`/`vaiTro`. Dùng cho trang mà
 * phạm vi dữ liệu nằm ở tư cách trên từng hồ sơ (vd. thành viên Hội đồng), không cần cấp thêm quyền rộng cho vai trò.
 */
export interface RouteQuyenData {
  quyen?: string[];
  vaiTro?: string[];
  hoacVaiTro?: string[];
}

/** Đường dẫn không nên giữ làm returnUrl sau đăng nhập (tránh rơi lại trang lỗi/đăng nhập). */
export function nenLuuReturnUrl(url: string | undefined): url is string {
  return (
    !!url &&
    url !== '/' &&
    !url.startsWith('/403') &&
    !url.startsWith('/dang-nhap') &&
    url.startsWith('/') &&
    !url.startsWith('//')
  );
}

/** Bắt buộc đăng nhập; chưa đăng nhập → /dang-nhap?returnUrl=… */
export const authGuard: CanActivateFn = (
  _route: ActivatedRouteSnapshot,
  state: RouterStateSnapshot,
) => {
  const auth = inject(AuthService);
  if (auth.daDangNhap()) {
    return true;
  }
  return inject(Router).createUrlTree(['/dang-nhap'], {
    queryParams: nenLuuReturnUrl(state.url) ? { returnUrl: state.url } : {},
  });
};

/** Trang đăng nhập: đã đăng nhập thì về trang chủ. */
export const khachGuard: CanActivateFn = () =>
  inject(AuthService).daDangNhap() ? inject(Router).createUrlTree(['/']) : true;

/** Kiểm quyền/vai trò khai báo ở `route.data`; không đủ → trang 403. */
export const roleGuard: CanActivateFn = (route: ActivatedRouteSnapshot) => {
  const auth = inject(AuthService);
  const { quyen, vaiTro, hoacVaiTro } = route.data as RouteQuyenData;
  if (hoacVaiTro?.length && auth.coVaiTro(...hoacVaiTro)) return true;
  const datQuyen = !quyen?.length || auth.coQuyen(...quyen);
  const datVaiTro = !vaiTro?.length || auth.coVaiTro(...vaiTro);
  return datQuyen && datVaiTro ? true : inject(Router).createUrlTree(['/403']);
};
