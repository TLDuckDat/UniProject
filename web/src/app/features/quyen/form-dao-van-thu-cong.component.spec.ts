import { TestBed } from '@angular/core/testing';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of } from 'rxjs';

import type { CauHinhDaoVanItem } from '../../api/models/cau-hinh-dao-van-item';
import type { HoSoTienDoItem } from '../../api/models/ho-so-tien-do-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { TienDoService } from '../../api/services/tien-do.service';
import { FormDaoVanThuCongComponent } from './form-dao-van-thu-cong.component';

const hoSo = { svTrongDotId: 7, maSV: '6551019005', hoTen: 'Trần Thị Bình' } as HoSoTienDoItem;

/** Truy cập các thành phần protected để điều khiển form trong test (không đổi hành vi). */
interface FormNoi {
  chonSv(id: number | null): void;
  tyLe: { set(v: number | null): void };
  phanMem: { set(v: string): void };
  luu(): void;
}

describe('FormDaoVanThuCongComponent', () => {
  function setup(
    cauHinh: CauHinhDaoVanItem,
    ketQuaLuu = { vuotNguong: false, tyLeTrungPct: 10, nguongApDungPct: 20 },
  ) {
    const api = {
      quyenCauHinhDaoVan: vi.fn(() => of(cauHinh)),
      quyenNhapTayDaoVan: vi.fn(() =>
        of({
          ...ketQuaLuu,
          id: 1,
          ngayQuet: '2026-11-09',
          phanMemQuet: 'Turnitin',
          phienBanQuyenId: 3,
        }),
      ),
    };
    const tienDo = { tienDoBoMonDanhSach: vi.fn(() => of([hoSo])) };
    const message = { success: vi.fn(), error: vi.fn() };
    TestBed.configureTestingModule({
      imports: [FormDaoVanThuCongComponent],
      providers: [
        provideNzIconsTesting(),
        { provide: QuyenDocDuyetService, useValue: api },
        { provide: TienDoService, useValue: tienDo },
        { provide: NzMessageService, useValue: message },
      ],
    });
    const fixture = TestBed.createComponent(FormDaoVanThuCongComponent);
    fixture.componentRef.setInput('dotId', 1);
    fixture.detectChanges();
    return { fixture, api, noi: fixture.componentInstance as unknown as FormNoi };
  }

  const text = (el: HTMLElement) => el.textContent ?? '';

  it('khoa chưa bật đạo văn → không hiện form nhập, chỉ thông báo', () => {
    const { fixture, noi, api } = setup({
      bat: false,
      choPhepNhapTay: false,
      nguongApDungPct: null,
    });
    noi.chonSv(7);
    fixture.detectChanges();

    expect(api.quyenCauHinhDaoVan).toHaveBeenCalledWith({ id: 7 });
    expect(text(fixture.nativeElement)).toContain('chưa bật kiểm tra đạo văn');
    expect(fixture.nativeElement.querySelector('#ty-le')).toBeNull();
  });

  it('khoa đã bật → hiện form và cảnh báo đỏ ngay khi tỉ lệ vượt ngưỡng', () => {
    const { fixture, noi } = setup({ bat: true, choPhepNhapTay: true, nguongApDungPct: 20 });
    noi.chonSv(7);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('#ty-le')).not.toBeNull();

    noi.tyLe.set(35);
    fixture.detectChanges();
    expect(text(fixture.nativeElement)).toContain('Vượt ngưỡng – chặn bảo vệ (D11)');
  });

  it('không cảnh báo khi tỉ lệ dưới ngưỡng', () => {
    const { fixture, noi } = setup({ bat: true, choPhepNhapTay: true, nguongApDungPct: 20 });
    noi.chonSv(7);
    noi.tyLe.set(10);
    fixture.detectChanges();
    expect(text(fixture.nativeElement)).not.toContain('Vượt ngưỡng');
  });

  it('lưu gọi đúng endpoint nhập tay và hiện cảnh báo đỏ khi server báo vượt ngưỡng', () => {
    const { fixture, noi, api } = setup(
      { bat: true, choPhepNhapTay: true, nguongApDungPct: 20 },
      { vuotNguong: true, tyLeTrungPct: 35, nguongApDungPct: 20 },
    );
    noi.chonSv(7);
    noi.phanMem.set(' Turnitin ');
    noi.tyLe.set(35);
    fixture.detectChanges();
    noi.luu();
    fixture.detectChanges();

    expect(api.quyenNhapTayDaoVan).toHaveBeenCalledWith({
      id: 7,
      body: { phanMemQuet: 'Turnitin', tyLeTrungPct: 35 },
    });
    expect(text(fixture.nativeElement)).toContain('35% vượt ngưỡng 20%');
  });
});
