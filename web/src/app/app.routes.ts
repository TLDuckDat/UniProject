import { Routes } from '@angular/router';

import { authGuard, khachGuard, roleGuard } from './core/auth/guards';
import { Quyen } from './core/auth/quyen';
import { MenuData } from './core/layout/menu';

const menu = (nhan: string, icon: string, thuTu: number): { menu: MenuData } => ({
  menu: { nhan, icon, thuTu },
});

/**
 * - Mỗi feature lazy-load qua file `*.routes.ts` / `loadComponent`.
 * - Route con của layout có `data.menu` → hiện trên menu; `data.quyen` → lọc menu + `roleGuard`.
 */
export const routes: Routes = [
  {
    path: 'dang-nhap',
    canActivate: [khachGuard],
    loadChildren: () => import('./features/auth/auth.routes').then((m) => m.AUTH_ROUTES),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./core/layout/main-layout').then((m) => m.MainLayout),
    children: [
      {
        path: '',
        pathMatch: 'full',
        data: menu('Trang chủ', 'trang-chu', 0),
        loadChildren: () => import('./features/home/home.routes').then((m) => m.HOME_ROUTES),
      },
      // ----- Module nghiệp vụ -----
      {
        path: 'dot-datn',
        title: 'Đợt ĐATN – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Đợt ĐATN & xét điều kiện', 'dot-datn', 10),
          quyen: [
            Quyen.DotQuanLy,
            Quyen.XetDieuKienChay,
            Quyen.LichBaoVeQuanLy,
            Quyen.HoiDongDeXuat,
          ],
        },
        loadChildren: () =>
          import('./features/dot-datn/dot-datn.routes').then((m) => m.DOT_DATN_ROUTES),
      },
      {
        path: 'de-tai',
        title: 'Đề tài – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Đề tài & phân công', 'de-tai', 20),
          quyen: [Quyen.DeTaiDeXuat, Quyen.DeTaiDuyet, Quyen.PhanCongQuanLy],
        },
        loadChildren: () => import('./features/de-tai/de-tai.routes').then((m) => m.DE_TAI_ROUTES),
      },
      {
        // Thành viên Hội đồng là vai trò TRÊN TỪNG HỘI ĐỒNG (ThanhVienHoiDong), không phải quyền: giảng viên vào bằng
        // `hoacVaiTro`, không cấp thêm quyền rộng. Lãnh đạo Khoa / Giáo vụ vào bằng quyền hẹp sẵn có.
        path: 'hoi-dong',
        title: 'Hội đồng & bảo vệ – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Hội đồng & bảo vệ', 'hoi-dong', 30),
          quyen: [Quyen.HoiDongDeXuat, Quyen.LichBaoVeXep, Quyen.LichBaoVeQuanLy],
          hoacVaiTro: ['GiangVien'],
        },
        loadChildren: () =>
          import('./features/hoi-dong/hoi-dong.routes').then((m) => m.HOI_DONG_ROUTES),
      },
      {
        path: 'tien-do',
        title: 'Tiến độ ĐATN – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Tiến độ 3 mốc', 'tien-do', 35),
          quyen: [Quyen.HoSoCuaToi, Quyen.DeTaiDeXuat, Quyen.PhanCongQuanLy],
        },
        loadChildren: () =>
          import('./features/tien-do/tien-do.routes').then((m) => m.TIEN_DO_ROUTES),
      },
      {
        path: 'lich-cua-toi',
        title: 'Lịch của tôi – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Lịch của tôi', 'lich-cua-toi', 36),
          vaiTro: ['GiangVien', 'SinhVien'],
        },
        loadComponent: () =>
          import('./features/lich-cua-toi/lich-cua-toi.page').then((m) => m.LichCuaToiPage),
      },
      {
        path: 'quyen',
        title: 'Nộp & đọc quyển – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Nộp & đọc quyển', 'quyen', 36),
          quyen: [Quyen.HoSoCuaToi, Quyen.DeTaiDeXuat, Quyen.PhanCongQuanLy],
        },
        loadChildren: () => import('./features/quyen/quyen.routes').then((m) => m.QUYEN_ROUTES),
      },
      {
        path: 'ho-so',
        title: 'Hồ sơ ĐATN của tôi – UPM',
        canActivate: [roleGuard],
        data: { ...menu('Hồ sơ ĐATN của tôi', 'ho-so', 40), quyen: [Quyen.HoSoCuaToi] },
        loadChildren: () => import('./features/ho-so/ho-so.routes').then((m) => m.HO_SO_ROUTES),
      },
      {
        path: 'quan-ly-pdt',
        title: 'Quản lý PĐT – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Quản lý PĐT', 'quan-ly-pdt', 15),
          quyen: [Quyen.DotQuanLy],
        },
        loadChildren: () =>
          import('./features/quan-ly-pdt/quan-ly-pdt.routes').then((m) => m.QUAN_LY_PDT_ROUTES),
      },
      {
        path: 'lich-hoc-ky',
        title: 'Lịch học kỳ – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Lịch học kỳ', 'lich-hoc-ky', 16),
          quyen: [Quyen.LichHocKyQuanLy],
        },
        loadComponent: () =>
          import('./features/quan-ly-pdt/lich-hoc-ky.page').then((m) => m.LichHocKyPage),
      },
      {
        path: 'thu-vien',
        title: 'Thư viện – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Tiếp nhận bản cuối', 'thu-vien', 37),
          quyen: [Quyen.ThuVienTiepNhan],
        },
        loadChildren: () =>
          import('./features/thu-vien/thu-vien.routes').then((m) => m.THU_VIEN_ROUTES),
      },
      {
        path: 'quan-tri',
        title: 'Quản trị – UPM',
        canActivate: [roleGuard],
        data: {
          ...menu('Quản trị hệ thống', 'quan-tri', 80),
          quyen: [
            Quyen.TaiKhoanQuanLy,
            Quyen.RuleSetQuanLy,
            Quyen.DanhMucQuanLy,
            Quyen.HeThongChuyenVaiTro,
          ],
        },
        loadChildren: () =>
          import('./features/quan-tri/quan-tri.routes').then((m) => m.QUAN_TRI_ROUTES),
      },
      {
        path: 'tai-khoan',
        title: 'Tài khoản của tôi – UPM',
        data: menu('Tài khoản của tôi', 'tai-khoan', 90),
        loadComponent: () =>
          import('./features/tai-khoan/tai-khoan.page').then((m) => m.TaiKhoanPage),
      },
      {
        path: '403',
        title: 'Không có quyền – UPM',
        loadComponent: () => import('./features/loi/loi.pages').then((m) => m.ForbiddenPage),
      },
      {
        path: '**',
        title: 'Không tìm thấy – UPM',
        loadComponent: () => import('./features/loi/loi.pages').then((m) => m.NotFoundPage),
      },
    ],
  },
];
