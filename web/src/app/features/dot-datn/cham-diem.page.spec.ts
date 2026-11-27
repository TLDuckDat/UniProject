import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of, throwError } from 'rxjs';

import { BienBanService } from '../../api/services/bien-ban.service';
import { ChamDiemService } from '../../api/services/cham-diem.service';
import { ChotDiemService } from '../../api/services/chot-diem.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { SuaDiemService } from '../../api/services/sua-diem.service';
import { AuthService } from '../../core/auth/auth.service';
import { PhieuBienBanDrawers } from '../../shared/components/phieu-bien-ban/phieu-bien-ban.drawers';
import { BangDiemExcelService } from './bang-diem-excel.service';
import { ChamDiemPage } from './cham-diem.page';

/**
 * Phần 12.8 (P2.2): trang chấm điểm của PĐT — nút xuất bảng điểm đợt gọi đúng đợt; phiếu, nhập hộ, biên bản đi qua
 * component dùng chung `PhieuBienBanDrawers` (test cờ E09, nhập hộ, biên bản ở spec của component đó).
 */
describe('ChamDiemPage (12.8, xuất Excel)', () => {
  let fixture: ComponentFixture<ChamDiemPage>;
  let goiXuat: number[];

  function taoTrang(): void {
    TestBed.configureTestingModule({
      imports: [ChamDiemPage],
      providers: [
        provideRouter([]),
        { provide: HoiDongService, useValue: { hoiDongDanhSach: () => of([]) } },
        { provide: LichBaoVeService, useValue: {} },
        { provide: ChamDiemService, useValue: { phieuTinhTrang: () => of([]) } },
        { provide: BienBanService, useValue: {} },
        { provide: ChotDiemService, useValue: {} },
        { provide: SuaDiemService, useValue: {} },
        {
          provide: BangDiemExcelService,
          useValue: {
            taiBangDiemDot: (dotId: number) => {
              goiXuat.push(dotId);
              return throwError(() => new Error('bỏ qua tải file trong test'));
            },
          },
        },
        {
          provide: NzMessageService,
          useValue: { success: () => undefined, error: () => undefined },
        },
        { provide: AuthService, useValue: { coQuyen: () => true } },
      ],
    });
    fixture = TestBed.createComponent(ChamDiemPage);
    fixture.componentRef.setInput('id', 3);
    fixture.detectChanges();
  }

  beforeEach(() => {
    goiXuat = [];
  });

  it('nút xuất bảng điểm gọi đúng mã đợt đang mở', () => {
    taoTrang();

    fixture.componentInstance.xuatExcel();

    expect(goiXuat).toEqual([3]);
    expect(fixture.componentInstance.loi()).not.toBeNull();
  });

  it('gắn component phiếu / nhập hộ / biên bản dùng chung', () => {
    taoTrang();

    expect(
      fixture.debugElement.query((d) => d.componentInstance instanceof PhieuBienBanDrawers),
    ).not.toBeNull();
  });
});
