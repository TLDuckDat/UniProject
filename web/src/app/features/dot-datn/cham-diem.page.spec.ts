import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of, throwError } from 'rxjs';

import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { PhieuDiemItem } from '../../api/models/phieu-diem-item';
import { BienBanService } from '../../api/services/bien-ban.service';
import { ChamDiemService } from '../../api/services/cham-diem.service';
import { ChotDiemService } from '../../api/services/chot-diem.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { SuaDiemService } from '../../api/services/sua-diem.service';
import { AuthService } from '../../core/auth/auth.service';
import { BangDiemExcelService } from './bang-diem-excel.service';
import { ChamDiemPage } from './cham-diem.page';

/**
 * Phần 12.8 (P2.2): trang chấm điểm — cờ E09 "SV không giải trình được số liệu" đi đúng vào payload phiếu và nhập hộ;
 * lưu phiếu cần điểm; nút xuất bảng điểm đợt gọi đúng đợt. Dịch vụ mock; không đi qua DOM của bản ghi.
 */
describe('ChamDiemPage (12.8, E09 và xuất Excel)', () => {
  let fixture: ComponentFixture<ChamDiemPage>;
  let goi: unknown[];
  let goiXuat: number[];

  const phieuMau = {
    diem: 6,
    nhanXet: null,
    svKhongGiaiTrinhDuoc: false,
  } as unknown as PhieuDiemItem;

  function taoTrang(): void {
    TestBed.configureTestingModule({
      imports: [ChamDiemPage],
      providers: [
        provideRouter([]),
        { provide: HoiDongService, useValue: { hoiDongDanhSach: () => of([]) } },
        { provide: LichBaoVeService, useValue: {} },
        {
          provide: ChamDiemService,
          useValue: {
            phieuLuu: (p: unknown) => {
              goi.push(['luu', p]);
              return of(phieuMau);
            },
            phieuNhapHo: (p: unknown) => {
              goi.push(['nhap-ho', p]);
              return of(phieuMau);
            },
            phieuNop: () => of(phieuMau),
            phieuTinhTrang: () => of([]),
          },
        },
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
    goi = [];
    goiXuat = [];
  });

  it('lưu nháp phiếu gửi cờ E09 đúng theo công tắc trên form', () => {
    taoTrang();
    const page = fixture.componentInstance;
    page.lichChon.set({ id: 11 } as unknown as LichBaoVeItem);
    page.formPhieu.setValue({ diem: 4, nhanXet: '', svKhongGiaiTrinhDuoc: true });

    page.luuPhieu(false);

    expect(goi).toEqual([
      ['luu', { id: 11, body: { diem: 4, nhanXet: null, svKhongGiaiTrinhDuoc: true } }],
    ]);
  });

  it('chưa nhập điểm thì không gọi API lưu phiếu và báo lỗi', () => {
    taoTrang();
    const page = fixture.componentInstance;
    page.lichChon.set({ id: 11 } as unknown as LichBaoVeItem);
    page.formPhieu.setValue({ diem: null, nhanXet: '', svKhongGiaiTrinhDuoc: false });

    page.luuPhieu(false);

    expect(goi).toEqual([]);
    expect(page.loi()).toBe('Nhập điểm trước khi lưu.');
  });

  it('nhập hộ gửi thành viên, điểm và cờ E09 theo form', () => {
    taoTrang();
    const page = fixture.componentInstance;
    page.lichChon.set({ id: 11 } as unknown as LichBaoVeItem);
    page.formNhapHo.patchValue({
      thanhVienId: 5,
      diem: 4,
      nhanXet: 'Chưa giải trình được số liệu.',
      svKhongGiaiTrinhDuoc: true,
    });

    page.luuNhapHo();

    expect(goi).toEqual([
      [
        'nhap-ho',
        {
          id: 11,
          thanhVienId: 5,
          body: { diem: 4, nhanXet: 'Chưa giải trình được số liệu.', svKhongGiaiTrinhDuoc: true },
        },
      ],
    ]);
  });

  it('nút xuất bảng điểm gọi đúng mã đợt đang mở', () => {
    taoTrang();

    fixture.componentInstance.xuatExcel();

    expect(goiXuat).toEqual([3]);
    expect(fixture.componentInstance.loi()).not.toBeNull();
  });
});
