import { Routes } from '@angular/router';

/** Khu quản lý của Phòng ĐT (Phần 13.5–13.6, 13.8): hộp đơn chờ xử lý, hồ sơ liêm chính, quyết định. */
export const QUAN_LY_PDT_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./quan-ly-pdt-layout').then((m) => m.QuanLyPdtLayout),
    children: [
      { path: '', redirectTo: 'hop-don', pathMatch: 'full' },
      {
        path: 'hop-don',
        title: 'Hộp đơn chờ xử lý – UPM',
        loadComponent: () => import('./hop-don-cho-xu-ly.page').then((m) => m.HopDonChoXuLyPage),
      },
      {
        path: 'liem-chinh',
        title: 'Hồ sơ liêm chính – UPM',
        loadComponent: () =>
          import('./liem-chinh-danh-sach.page').then((m) => m.LiemChinhDanhSachPage),
      },
      {
        path: 'liem-chinh/:id',
        title: 'Chi tiết liêm chính – UPM',
        loadComponent: () =>
          import('./liem-chinh-chi-tiet.page').then((m) => m.LiemChinhChiTietPage),
      },
      {
        path: 'quyet-dinh',
        title: 'Quyết định – UPM',
        loadComponent: () =>
          import('./quyet-dinh-danh-sach.page').then((m) => m.QuyetDinhDanhSachPage),
      },
      {
        path: 'quyet-dinh/:id',
        title: 'Chi tiết quyết định – UPM',
        loadComponent: () =>
          import('./quyet-dinh-chi-tiet.page').then((m) => m.QuyetDinhChiTietPage),
      },
    ],
  },
];
