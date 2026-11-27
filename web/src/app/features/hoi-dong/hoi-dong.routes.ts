import { Routes } from '@angular/router';

/**
 * «Hội đồng & bảo vệ»: thành viên Hội đồng chấm phiếu, nhập hộ, lập/xác nhận biên bản theo chức danh; Lãnh đạo Khoa và Giáo vụ
 * có thêm lối vào trang Hội đồng / xếp lịch / phiên bảo vệ của từng đợt. Quyền vào kiểm ở route cha (`app.routes.ts`).
 */
export const HOI_DONG_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./hoi-dong-cua-toi.page').then((m) => m.HoiDongCuaToiPage),
  },
];
