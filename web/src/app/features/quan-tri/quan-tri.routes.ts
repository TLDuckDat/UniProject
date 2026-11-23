import { Routes } from '@angular/router';

import { roleGuard } from '../../core/auth/guards';
import { Quyen } from '../../core/auth/quyen';

export const QUAN_TRI_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () => import('./quan-tri-layout').then((m) => m.QuanTriLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./danh-muc.page').then((m) => m.DanhMucPage),
      },
      {
        path: 'rule-set',
        loadComponent: () => import('./rule-set.page').then((m) => m.RuleSetPage),
      },
      { path: 'import', loadComponent: () => import('./import.page').then((m) => m.ImportPage) },
      {
        path: 'phong-bao-ve',
        loadComponent: () => import('./phong-bao-ve.page').then((m) => m.PhongBaoVePage),
      },
      {
        path: 'tai-khoan',
        loadComponent: () => import('./tai-khoan-quan-ly.page').then((m) => m.TaiKhoanQuanLyPage),
      },
      {
        path: 'chuyen-vai-tro',
        title: 'Chuyển vai trò – UPM',
        canActivate: [roleGuard],
        data: { quyen: [Quyen.HeThongChuyenVaiTro] },
        loadComponent: () => import('./chuyen-vai-tro.page').then((m) => m.ChuyenVaiTroPage),
      },
    ],
  },
];
