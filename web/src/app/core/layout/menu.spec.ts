import { Routes } from '@angular/router';

import { taoMenu } from './menu';

describe('taoMenu', () => {
  const routes: Routes = [
    {
      path: 'quan-tri',
      data: { menu: { nhan: 'Quản trị', icon: 'quan-tri', thuTu: 80 }, quyen: ['TaiKhoan.QuanLy'] },
    },
    { path: '', data: { menu: { nhan: 'Trang chủ', icon: 'trang-chu', thuTu: 0 } } },
    {
      path: 'dot-datn',
      data: { menu: { nhan: 'Đợt', icon: 'dot-datn', thuTu: 10 }, quyen: ['Dot.QuanLy'] },
    },
    { path: '403' }, // không có data.menu → không hiện
  ];

  it('lọc theo quyền và sắp theo thứ tự', () => {
    const menu = taoMenu(routes, (...q) => q.includes('Dot.QuanLy'));

    expect(menu.map((m) => m.duongDan)).toEqual(['/', '/dot-datn']);
  });

  it('hoacVaiTro: có vai trò thì thấy mục dù thiếu quyền', () => {
    const coVaiTro: Routes = [
      ...routes,
      {
        path: 'hoi-dong',
        data: {
          menu: { nhan: 'Hội đồng', icon: 'team', thuTu: 30 },
          quyen: ['HoiDong.DeXuat'],
          hoacVaiTro: ['GiangVien'],
        },
      },
    ];
    const khong = taoMenu(
      coVaiTro,
      () => false,
      () => false,
    ).map((m) => m.duongDan);
    const co = taoMenu(
      coVaiTro,
      () => false,
      (...v) => v.includes('GiangVien'),
    ).map((m) => m.duongDan);

    expect(khong).toEqual(['/']);
    expect(co).toEqual(['/', '/hoi-dong']);
  });

  it('không quyền nào vẫn thấy mục không yêu cầu quyền', () => {
    expect(taoMenu(routes, () => false).map((m) => m.nhan)).toEqual(['Trang chủ']);
  });
});
