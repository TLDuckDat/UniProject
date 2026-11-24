import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { NzMessageService } from 'ng-zorro-antd/message';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { of, throwError } from 'rxjs';

import type { LichHocKyItem } from '../../api/models/lich-hoc-ky-item';
import { LichHocKyService } from '../../api/services/lich-hoc-ky.service';
import { AuthService } from '../../core/auth/auth.service';
import { LichHocKyPage, nhanHocKy } from './lich-hoc-ky.page';

describe('LichHocKyPage', () => {
  let goiTao: unknown[];
  let loiTao: unknown;
  const mau: LichHocKyItem[] = [
    {
      id: 2,
      coSoId: 1,
      namHoc: '2026-2027',
      hocKy: 2,
      ngayBatDau: '2027-02-01',
      ngayKetThuc: '2027-06-30',
    },
    {
      id: 1,
      coSoId: 1,
      namHoc: '2026-2027',
      hocKy: 1,
      ngayBatDau: '2026-09-01',
      ngayKetThuc: '2027-01-31',
    },
  ];

  function tao() {
    TestBed.configureTestingModule({
      imports: [LichHocKyPage],
      providers: [
        provideNzI18n(vi_VN),
        {
          provide: LichHocKyService,
          useValue: {
            lichHocKyDanhSach: () => of(mau),
            lichHocKyTao: (p: unknown) => {
              goiTao.push(p);
              return loiTao ? throwError(() => loiTao) : of(mau[0]);
            },
            lichHocKyCapNhat: () => of(mau[0]),
            lichHocKyXoa: () => of(undefined),
          },
        },
        {
          provide: AuthService,
          useValue: {
            coSoDuocPhep: signal([{ id: 1, maCoSo: 'HCM', tenCoSo: 'TP.HCM' }]),
            coSoDangLamViec: signal({ id: 1, maCoSo: 'HCM', tenCoSo: 'TP.HCM' }),
          },
        },
        {
          provide: NzMessageService,
          useValue: { success: () => undefined, error: () => undefined },
        },
      ],
    });
    const fixture = TestBed.createComponent(LichHocKyPage);
    fixture.detectChanges();
    return fixture;
  }

  beforeEach(() => {
    goiTao = [];
    loiTao = null;
  });

  it('tải lịch của cơ sở đang làm việc, sắp theo năm học và học kỳ', () => {
    const fixture = tao();
    expect(fixture.componentInstance.ds().map((x) => x.hocKy)).toEqual([1, 2]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('31/01/2027');
  });

  it('kiểm năm học liên tiếp và ngày bắt đầu trước ngày kết thúc trước khi gửi', () => {
    const page = tao().componentInstance;
    page.moForm(null);
    page.form.setValue({
      namHoc: '2026-2028',
      hocKy: 1,
      ngayBatDau: '2026-09-01',
      ngayKetThuc: '2027-01-31',
    });
    page.luu();
    expect(page.loiForm()).toContain('liên tiếp');
    page.form.setValue({
      namHoc: '2026-2027',
      hocKy: 1,
      ngayBatDau: '2027-01-31',
      ngayKetThuc: '2026-09-01',
    });
    page.luu();
    expect(page.loiForm()).toContain('trước ngày kết thúc');
    expect(goiTao.length).toBe(0);
  });

  it('gửi đúng dữ liệu khi hợp lệ (học kỳ hè = 3)', () => {
    const page = tao().componentInstance;
    page.moForm(null);
    page.form.setValue({
      namHoc: '2030-2031',
      hocKy: 3,
      ngayBatDau: '2031-07-01',
      ngayKetThuc: '2031-08-31',
    });
    page.luu();
    expect(goiTao).toEqual([
      {
        body: {
          coSoId: 1,
          namHoc: '2030-2031',
          hocKy: 3,
          ngayBatDau: '2031-07-01',
          ngayKetThuc: '2031-08-31',
        },
      },
    ]);
    expect(page.drawerMo()).toBe(false);
  });

  it('hiện nguyên văn lỗi nghiệp vụ của máy chủ (trùng học kỳ)', () => {
    loiTao = new HttpErrorResponse({
      status: 422,
      error: {
        code: 'UPM_LICH_HOC_KY_TRUNG',
        detail: 'Cơ sở đã có lịch học kỳ 1 năm học 2026-2027.',
      },
    });
    const page = tao().componentInstance;
    page.moForm(null);
    page.form.setValue({
      namHoc: '2026-2027',
      hocKy: 1,
      ngayBatDau: '2026-09-01',
      ngayKetThuc: '2027-01-31',
    });
    page.luu();
    expect(page.loiForm()).toContain('đã có lịch học kỳ');
  });

  it('nhãn học kỳ hè', () => {
    expect(nhanHocKy(3)).toBe('Học kỳ hè');
    expect(nhanHocKy(2)).toBe('Học kỳ 2');
  });
});
