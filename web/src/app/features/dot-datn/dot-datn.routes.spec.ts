import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, UrlTree } from '@angular/router';

import { AuthService } from '../../core/auth/auth.service';
import { roleGuard } from '../../core/auth/guards';
import { Quyen } from '../../core/auth/quyen';
import { DOT_DATN_ROUTES } from './dot-datn.routes';

/** Giáo vụ (LichBaoVe.QuanLy, không có Dot.QuanLy): chỉ vào trang lịch – hội đồng – phòng của đợt (PHAN-QUYEN mục 1b). */
describe('DOT_DATN_ROUTES – guard theo quyền', () => {
  let quyen: string[] = [];

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: AuthService,
          useValue: {
            coQuyen: (...q: string[]) => q.some((x) => quyen.includes(x)),
            coVaiTro: () => false,
          },
        },
      ],
    });
  });

  function vaoDuoc(path: string): boolean {
    const r = DOT_DATN_ROUTES.find((x) => x.path === path);
    expect(r, `route ${path}`).toBeTruthy();
    expect(r!.canActivate).toContain(roleGuard);
    const snap = { data: r!.data ?? {} } as unknown as ActivatedRouteSnapshot;
    const kq = TestBed.runInInjectionContext(() => roleGuard(snap, {} as never));
    if (kq === true) return true;
    expect(TestBed.inject(Router).serializeUrl(kq as UrlTree)).toBe('/403');
    return false;
  }

  const choPhep = ['', ':id', ':id/hoi-dong', ':id/xep-lich', ':id/phong', ':id/phien-bao-ve'];
  const biChan = [
    ':id/xet-bao-ve',
    ':id/cham-diem',
    ':id/xet-tot-nghiep',
    ':id/thong-ke',
    ':id/lam-lai',
  ];

  it('Giáo vụ vào được danh sách, chi tiết, hội đồng, xếp lịch, phòng, phiên bảo vệ', () => {
    quyen = [Quyen.LichBaoVeQuanLy];
    for (const p of choPhep) expect(vaoDuoc(p), p).toBe(true);
  });

  it('Giáo vụ bị chặn (403) ở mọi trang khác của đợt', () => {
    quyen = [Quyen.LichBaoVeQuanLy];
    for (const p of biChan) expect(vaoDuoc(p), p).toBe(false);
  });

  it('PĐT (Dot.QuanLy) vào được mọi trang của đợt trừ phòng (quản trị danh mục)', () => {
    quyen = [Quyen.DotQuanLy, Quyen.XetDieuKienChay];
    for (const p of [...choPhep.filter((x) => x !== ':id/phong'), ...biChan]) {
      expect(vaoDuoc(p), p).toBe(true);
    }
    expect(vaoDuoc(':id/phong')).toBe(false);
  });

  it('Lãnh đạo Khoa (HoiDong.DeXuat) chỉ vào danh sách, chi tiết và Hội đồng; trang khác 403', () => {
    quyen = [Quyen.HoiDongDeXuat];
    for (const p of ['', ':id', ':id/hoi-dong']) expect(vaoDuoc(p), p).toBe(true);
    for (const p of [':id/xep-lich', ':id/phong', ':id/phien-bao-ve', ...biChan]) {
      expect(vaoDuoc(p), p).toBe(false);
    }
  });

  it('không quyền nào liên quan → chặn cả danh sách đợt', () => {
    quyen = [Quyen.DeTaiDeXuat];
    expect(vaoDuoc('')).toBe(false);
  });

  it('mọi route con đều khai báo guard (không trang nào lọt)', () => {
    for (const r of DOT_DATN_ROUTES) expect(r.canActivate, r.path).toContain(roleGuard);
  });
});
