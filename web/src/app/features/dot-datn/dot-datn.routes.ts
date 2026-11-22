import { Routes } from '@angular/router';

export const DOT_DATN_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./danh-sach-dot.page').then((m) => m.DanhSachDotPage),
  },
  {
    path: ':id',
    title: 'Chi tiết đợt ĐATN – UPM',
    loadComponent: () => import('./chi-tiet-dot.page').then((m) => m.ChiTietDotPage),
  },
  {
    path: ':id/hoi-dong',
    title: 'Hội đồng bảo vệ – UPM',
    loadComponent: () => import('./hoi-dong.page').then((m) => m.HoiDongPage),
  },
  {
    path: ':id/xep-lich',
    title: 'Xếp lịch bảo vệ – UPM',
    loadComponent: () => import('./xep-lich.page').then((m) => m.XepLichPage),
  },
  {
    path: ':id/xet-bao-ve',
    title: 'Xét điều kiện bảo vệ – UPM',
    loadComponent: () => import('./xet-bao-ve.page').then((m) => m.XetBaoVePage),
  },
  {
    path: ':id/cham-diem',
    title: 'Chấm điểm bảo vệ – UPM',
    loadComponent: () => import('./cham-diem.page').then((m) => m.ChamDiemPage),
  },
  {
    path: ':id/xet-tot-nghiep',
    title: 'Xét tốt nghiệp – UPM',
    loadComponent: () => import('./xet-tot-nghiep.page').then((m) => m.XetTotNghiepPage),
  },
  {
    path: ':id/thong-ke',
    title: 'Thống kê đợt – UPM',
    loadComponent: () => import('./thong-ke-dot.page').then((m) => m.ThongKeDotPage),
  },
  {
    path: ':id/phien-bao-ve',
    title: 'Phiên bảo vệ – UPM',
    loadComponent: () => import('./phien-bao-ve.page').then((m) => m.PhienBaoVePage),
  },
  {
    path: ':id/lam-lai',
    title: 'Hồ sơ làm lại – UPM',
    loadComponent: () => import('./lam-lai-dot.page').then((m) => m.LamLaiDotPage),
  },
];
