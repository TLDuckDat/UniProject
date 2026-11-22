import { Routes } from '@angular/router';

import { Quyen } from '../../core/auth/quyen';
import { roleGuard } from '../../core/auth/guards';

/** Quyền quản lý đợt (PĐT): mọi trang của đợt. */
const QUAN_LY_DOT = [Quyen.DotQuanLy, Quyen.XetDieuKienChay];

/**
 * Giáo vụ (`LichBaoVe.QuanLy`, không có Dot.QuanLy) chỉ vào: danh sách và chi tiết đợt, hội đồng, xếp lịch, phòng
 * (và phiên bảo vệ – mở phiên của hội đồng, quyền HoiDong.MoPhien có sẵn). Trang khác của đợt: guard trả 403.
 */
const LICH_BAO_VE = [...QUAN_LY_DOT, Quyen.LichBaoVeQuanLy];

/**
 * Lãnh đạo Khoa (`HoiDong.DeXuat`, không có Dot.QuanLy / LichBaoVe.QuanLy) chỉ vào danh sách, chi tiết đợt và Hội đồng
 * (đề xuất, sửa nháp). Giáo vụ cũng vào được ba trang này.
 */
const HOI_DONG = [...LICH_BAO_VE, Quyen.HoiDongDeXuat];

export const DOT_DATN_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    canActivate: [roleGuard],
    data: { quyen: HOI_DONG },
    loadComponent: () => import('./danh-sach-dot.page').then((m) => m.DanhSachDotPage),
  },
  {
    path: ':id',
    title: 'Chi tiết đợt ĐATN – UPM',
    canActivate: [roleGuard],
    data: { quyen: HOI_DONG },
    loadComponent: () => import('./chi-tiet-dot.page').then((m) => m.ChiTietDotPage),
  },
  {
    path: ':id/hoi-dong',
    title: 'Hội đồng bảo vệ – UPM',
    canActivate: [roleGuard],
    data: { quyen: HOI_DONG },
    loadComponent: () => import('./hoi-dong.page').then((m) => m.HoiDongPage),
  },
  {
    path: ':id/xep-lich',
    title: 'Xếp lịch bảo vệ – UPM',
    canActivate: [roleGuard],
    data: { quyen: LICH_BAO_VE },
    loadComponent: () => import('./xep-lich.page').then((m) => m.XepLichPage),
  },
  {
    path: ':id/phong',
    title: 'Phòng bảo vệ – UPM',
    canActivate: [roleGuard],
    data: { quyen: [Quyen.DanhMucQuanLy, Quyen.LichBaoVeQuanLy] },
    loadComponent: () => import('../quan-tri/phong-bao-ve.page').then((m) => m.PhongBaoVePage),
  },
  {
    path: ':id/phien-bao-ve',
    title: 'Phiên bảo vệ – UPM',
    canActivate: [roleGuard],
    data: { quyen: LICH_BAO_VE },
    loadComponent: () => import('./phien-bao-ve.page').then((m) => m.PhienBaoVePage),
  },
  {
    path: ':id/xet-bao-ve',
    title: 'Xét điều kiện bảo vệ – UPM',
    canActivate: [roleGuard],
    data: { quyen: QUAN_LY_DOT },
    loadComponent: () => import('./xet-bao-ve.page').then((m) => m.XetBaoVePage),
  },
  {
    path: ':id/cham-diem',
    title: 'Chấm điểm bảo vệ – UPM',
    canActivate: [roleGuard],
    data: { quyen: QUAN_LY_DOT },
    loadComponent: () => import('./cham-diem.page').then((m) => m.ChamDiemPage),
  },
  {
    path: ':id/xet-tot-nghiep',
    title: 'Xét tốt nghiệp – UPM',
    canActivate: [roleGuard],
    data: { quyen: QUAN_LY_DOT },
    loadComponent: () => import('./xet-tot-nghiep.page').then((m) => m.XetTotNghiepPage),
  },
  {
    path: ':id/thong-ke',
    title: 'Thống kê đợt – UPM',
    canActivate: [roleGuard],
    data: { quyen: QUAN_LY_DOT },
    loadComponent: () => import('./thong-ke-dot.page').then((m) => m.ThongKeDotPage),
  },
  {
    path: ':id/lam-lai',
    title: 'Hồ sơ làm lại – UPM',
    canActivate: [roleGuard],
    data: { quyen: QUAN_LY_DOT },
    loadComponent: () => import('./lam-lai-dot.page').then((m) => m.LamLaiDotPage),
  },
];
