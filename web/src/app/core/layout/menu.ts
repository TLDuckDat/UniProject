import { Route, Routes } from '@angular/router';

/** Khai báo mục menu ngay trên route: `data: { menu: { nhan: 'Đợt ĐATN', icon: 'dot-datn', thuTu: 10 }, quyen: [...] }`. */
export interface MenuData {
  nhan: string;
  /** Tên file SVG trong `/icons/<icon>.svg` */
  icon: string;
  thuTu: number;
}

export interface MenuItem extends MenuData {
  duongDan: string;
}

/**
 * Sinh menu từ cấu hình route con của layout: lấy route có `data.menu`, lọc theo `data.quyen`
 * (có MỘT quyền là đủ; không khai báo = ai đăng nhập cũng thấy) hoặc `data.hoacVaiTro` (có một vai trò là đủ –
 * khớp `roleGuard`), sắp theo `thuTu`.
 */
export function taoMenu(
  routes: Routes | undefined,
  coQuyen: (...quyen: string[]) => boolean,
  coVaiTro: (...vaiTro: string[]) => boolean = () => false,
): MenuItem[] {
  return (routes ?? [])
    .filter((r): r is Route & { data: { menu: MenuData } } => !!r.data?.['menu'])
    .filter((r) => {
      const quyen = r.data['quyen'] as string[] | undefined;
      const vaiTro = r.data['vaiTro'] as string[] | undefined;
      const hoacVaiTro = r.data['hoacVaiTro'] as string[] | undefined;
      if (hoacVaiTro?.length && coVaiTro(...hoacVaiTro)) return true;
      const datQuyen = !quyen?.length || coQuyen(...quyen);
      const datVaiTro = !vaiTro?.length || coVaiTro(...vaiTro);
      return datQuyen && datVaiTro;
    })
    .map((r) => ({ ...r.data.menu, duongDan: '/' + (r.path ?? '') }))
    .sort((a, b) => a.thuTu - b.thuTu);
}
