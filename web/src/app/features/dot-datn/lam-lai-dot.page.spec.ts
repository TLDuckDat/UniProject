import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { of } from 'rxjs';

import type { HoSoLamLaiItem } from '../../api/models/ho-so-lam-lai-item';
import { LamLaiService } from '../../api/services/lam-lai.service';
import { LamLaiDotPage } from './lam-lai-dot.page';

const danhSach = [
  {
    id: 501,
    sinhVienId: 3,
    maSV: '6551019109',
    hoTen: 'Sinh viên demo',
    lanLamLai: 1,
    trangThai: 'CHO_XET',
    hoSoTruocId: 77,
    dotCuId: 5,
    maDotCu: 'DEMO-HK1-26-27-HCM',
  },
] as unknown as HoSoLamLaiItem[];

describe('LamLaiDotPage', () => {
  let fixture: ComponentFixture<LamLaiDotPage>;
  let api: { dotHoSoLamLai: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    api = { dotHoSoLamLai: vi.fn(() => of(danhSach)) };
    TestBed.configureTestingModule({
      imports: [LamLaiDotPage],
      providers: [
        provideRouter([]),
        provideNzI18n(vi_VN),
        { provide: LamLaiService, useValue: api },
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: new Map([['id', '9']]) } } },
      ],
    });
    fixture = TestBed.createComponent(LamLaiDotPage);
    fixture.componentRef.setInput('id', 9);
    fixture.detectChanges();
  });

  it('tải hồ sơ làm lại theo đợt và liên kết tới hồ sơ cũ', () => {
    expect(api.dotHoSoLamLai).toHaveBeenCalledWith({ id: 9 });
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('6551019109');
    expect(text).toContain('DEMO-HK1-26-27-HCM');
    expect(text).toContain('hồ sơ #77');
    const lienKet = (fixture.nativeElement as HTMLElement).querySelector('a[href="/dot-datn/5"]');
    expect(lienKet?.textContent).toContain('DEMO-HK1-26-27-HCM');
  });
});
