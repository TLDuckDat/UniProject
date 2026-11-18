import { Routes } from '@angular/router';

/** Khu Thư viện (Phần 13.8): hàng đợi tiếp nhận bản cuối vào lưu trữ. */
export const THU_VIEN_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Tiếp nhận bản cuối – UPM',
    loadComponent: () =>
      import('./thu-vien-hang-doi.page').then((m) => m.ThuVienHangDoiPage),
  },
];
