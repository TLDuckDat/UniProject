import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NzMessageService } from 'ng-zorro-antd/message';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { of } from 'rxjs';

import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { LamLaiKiemTraItem } from '../../api/models/lam-lai-kiem-tra-item';
import { LamLaiService } from '../../api/services/lam-lai.service';
import { DangKyLamLaiComponent } from './dang-ky-lam-lai.component';

const hoSo = {
  svTrongDotId: 42,
  dotId: 7,
  maDot: 'DEMO-HK1-26-27-HCM',
  tenDot: 'Đợt demo HK1 2026–2027',
  trangThai: 'PHAI_LAM_LAI',
} as unknown as HoSoCuaToiXetGiaoItem;

const dotMo = [
  {
    id: 9,
    maDot: 'DEMO-HK2-26-27-HCM',
    tenDot: 'Đợt demo HK2 2026–2027 (làm lại)',
    namHoc: '2026-2027',
    hocKy: 2,
  },
];

describe('DangKyLamLaiComponent', () => {
  let fixture: ComponentFixture<DangKyLamLaiComponent>;
  let api: { svLamLaiKiemTra: ReturnType<typeof vi.fn>; svLamLai: ReturnType<typeof vi.fn> };
  let message: { success: ReturnType<typeof vi.fn>; error: ReturnType<typeof vi.fn> };

  function taoThanhPhan(kiemTra: LamLaiKiemTraItem): void {
    api = {
      svLamLaiKiemTra: vi.fn(() => of(kiemTra)),
      svLamLai: vi.fn(() => of(100)),
    };
    message = { success: vi.fn(), error: vi.fn() };
    TestBed.configureTestingModule({
      imports: [DangKyLamLaiComponent],
      providers: [
        provideNzI18n(vi_VN),
        { provide: LamLaiService, useValue: api },
        { provide: NzMessageService, useValue: message },
      ],
    });
    fixture = TestBed.createComponent(DangKyLamLaiComponent);
  }

  it('đủ điều kiện: tự chọn đợt khi chỉ có một đợt mở, và đăng ký đúng hồ sơ và đợt', () => {
    taoThanhPhan({
      coTheDangKy: true,
      lyDo: null,
      hanToiDa: '2034-09-01',
      dotMo,
    } as unknown as LamLaiKiemTraItem);
    fixture.componentRef.setInput('hoSo', hoSo);
    fixture.detectChanges();

    expect(api.svLamLaiKiemTra).toHaveBeenCalledWith({ id: 42 });
    const cmp = fixture.componentInstance as unknown as {
      dotChon: () => number | null;
      dangKy: () => void;
    };
    expect(cmp.dotChon()).toBe(9);

    const daDangKy = vi.fn();
    fixture.componentInstance.daDangKy.subscribe(daDangKy);
    cmp.dangKy();
    expect(api.svLamLai).toHaveBeenCalledWith({ id: 42, body: { dotId: 9 } });
    expect(daDangKy).toHaveBeenCalled();
    expect(message.success).toHaveBeenCalled();
  });

  it('chưa đủ điều kiện: không chọn đợt, không gọi API đăng ký', () => {
    taoThanhPhan({
      coTheDangKy: false,
      lyDo: 'Chỉ làm lại khi hồ sơ là PHAI_LAM_LAI hoặc KHONG_DU_DK (hiện: DA_GIAO).',
      hanToiDa: '2034-09-01',
      dotMo,
    } as unknown as LamLaiKiemTraItem);
    fixture.componentRef.setInput('hoSo', hoSo);
    fixture.detectChanges();

    const cmp = fixture.componentInstance as unknown as {
      dotChon: () => number | null;
      dangKy: () => void;
      kiemTra: () => LamLaiKiemTraItem | null;
    };
    expect(cmp.kiemTra()?.lyDo).toContain('PHAI_LAM_LAI');
    expect(cmp.dotChon()).toBeNull();
    cmp.dangKy();
    expect(api.svLamLai).not.toHaveBeenCalled();
  });

  it('nhiều đợt mở: chưa tự chọn, người dùng phải chọn trước khi đăng ký', () => {
    taoThanhPhan({
      coTheDangKy: true,
      lyDo: null,
      hanToiDa: '2034-09-01',
      dotMo: [
        ...dotMo,
        {
          id: 10,
          maDot: 'DEMO-HK2-26-27-HCM-B',
          tenDot: 'Đợt khác',
          namHoc: '2026-2027',
          hocKy: 2,
        },
      ],
    } as unknown as LamLaiKiemTraItem);
    fixture.componentRef.setInput('hoSo', hoSo);
    fixture.detectChanges();

    const cmp = fixture.componentInstance as unknown as {
      dotChon: () => number | null;
      dangKy: () => void;
    };
    expect(cmp.dotChon()).toBeNull();
    cmp.dangKy();
    expect(api.svLamLai).not.toHaveBeenCalled();
  });
});
