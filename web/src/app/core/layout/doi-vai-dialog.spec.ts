import { HttpContext } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { provideNzIcons } from 'ng-zorro-antd/icon';
import { of } from 'rxjs';

import type { ChuyenVaiTroUngVienItem } from '../../api/models/chuyen-vai-tro-ung-vien-item';
import { ChuyenVaiTroService } from '../../api/services/chuyen-vai-tro.service';
import { DUNG_TOKEN } from '../auth/auth-context';
import { AuthService } from '../auth/auth.service';
import { APP_ICONS } from '../icons';
import { DoiVaiDialog, GAN_DAY_KEY, themGanDay } from './doi-vai-dialog';

function tk(taiKhoanId: number, tenDangNhap: string): ChuyenVaiTroUngVienItem {
  return { taiKhoanId, tenDangNhap, hoTen: null, vaiTro: [] };
}

describe('themGanDay', () => {
  it('đưa lên đầu, không trùng, tối đa 6', () => {
    let ds: ChuyenVaiTroUngVienItem[] = [];
    for (let i = 1; i <= 7; i++) ds = themGanDay(ds, tk(i, `u${i}`));
    ds = themGanDay(ds, tk(4, 'u4'));
    expect(ds.map((u) => u.taiKhoanId)).toEqual([4, 7, 6, 5, 3, 2]);
  });
});

describe('DoiVaiDialog', () => {
  let goiUngVien: { params: unknown; token: string | null }[];
  let dongVaiId: number | null;
  const dongVai = signal<{ taiKhoanId: number } | null>(null);

  function tao(tokenQuanTri: string | null = null) {
    goiUngVien = [];
    dongVaiId = null;
    TestBed.configureTestingModule({
      imports: [DoiVaiDialog],
      providers: [
        provideNzI18n(vi_VN),
        provideNzIcons(APP_ICONS),
        {
          provide: ChuyenVaiTroService,
          useValue: {
            chuyenVaiTroUngVien: (params: unknown, ctx: HttpContext) => {
              goiUngVien.push({ params, token: ctx.get(DUNG_TOKEN) });
              return of([tk(5, 'giaovu.ct'), tk(7, 'gv001'), tk(9, 'pdt')]);
            },
          },
        },
        {
          provide: AuthService,
          useValue: {
            dongVai,
            layTokenQuanTri: () => of(tokenQuanTri),
            batDauDongVai: (id: number) => {
              dongVaiId = id;
              return of(undefined);
            },
          },
        },
      ],
    });
    const f = TestBed.createComponent(DoiVaiDialog);
    f.componentRef.setInput('mo', true);
    f.detectChanges();
    return f;
  }

  function cacDong(): string[] {
    return [...document.querySelectorAll('.dong .tk')].map((e) => e.textContent?.trim() ?? '');
  }

  function oTim(): HTMLInputElement {
    return document.querySelector('input[aria-label="Tìm tài khoản để đóng vai"]')!;
  }

  beforeEach(() => {
    localStorage.clear();
    dongVai.set(null);
  });

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((e) => e.remove()));

  it('mở hộp: tải danh sách bằng token phiên; tài khoản gần đây đứng đầu, không lặp lại', async () => {
    localStorage.setItem(GAN_DAY_KEY, JSON.stringify([tk(9, 'pdt')]));
    const f = tao();
    await f.whenStable();
    f.detectChanges();
    expect(goiUngVien).toEqual([{ params: { vaiTro: undefined, q: undefined }, token: null }]);
    expect(cacDong()).toEqual(['pdt', 'giaovu.ct', 'gv001']);
    expect(document.querySelector('.nhom')?.textContent).toContain('Gần đây');
  });

  it('đang đóng vai: tra bằng token Quản trị; dòng đang đóng vai không được chọn sẵn', async () => {
    dongVai.set({ taiKhoanId: 5 });
    const f = tao('tok-admin');
    await f.whenStable();
    f.detectChanges();
    expect(goiUngVien[0].token).toBe('tok-admin');
    oTim().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(dongVaiId).toBe(7);
  });

  it('phím ↓ rồi Enter: đóng vai dòng thứ hai, lưu gần đây, đóng hộp', async () => {
    const f = tao();
    await f.whenStable();
    f.detectChanges();
    let daChuyen: ChuyenVaiTroUngVienItem | null = null;
    f.componentInstance.daChuyen.subscribe((u) => (daChuyen = u));
    oTim().dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown' }));
    oTim().dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
    expect(dongVaiId).toBe(7);
    expect(daChuyen!.tenDangNhap).toBe('gv001');
    expect(f.componentInstance.mo()).toBe(false);
    expect(JSON.parse(localStorage.getItem(GAN_DAY_KEY)!)[0].taiKhoanId).toBe(7);
  });
});
