import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type { DonTuTongQuatItem } from '../../api/models/don-tu-tong-quat-item';
import { DonTuTongQuatService } from '../../api/services/don-tu-tong-quat.service';
import { HopDonChoXuLyPage } from './hop-don-cho-xu-ly.page';

function don(id: number, extra: Partial<DonTuTongQuatItem> = {}): DonTuTongQuatItem {
  return {
    buocHienTai: 1,
    dotId: 1,
    hanXuLy: '2026-11-25',
    hoTen: `SV ${id}`,
    id,
    ketQuaXuLy: null,
    loaiDon: 'TamDung',
    maSV: `65HN00${id}`,
    ngayGui: '2026-11-18T08:00:00',
    noiDung: 'Nghỉ học tạm thời.',
    svTrongDotId: id,
    trangThai: 'ChoXuLy',
    ...extra,
  };
}

describe('HopDonChoXuLyPage', () => {
  let fixture: ComponentFixture<HopDonChoXuLyPage>;
  let goiXuLy: unknown[];

  function taoTrang(
    xuLy: (p: unknown) => ReturnType<DonTuTongQuatService['donTuTongQuatXuLy']>,
  ): void {
    TestBed.configureTestingModule({
      imports: [HopDonChoXuLyPage],
      providers: [
        provideRouter([]),
        {
          provide: DonTuTongQuatService,
          useValue: {
            donTuTongQuatChoXuLy: () => of([don(1)]),
            donTuTongQuatXuLy: xuLy,
          },
        },
      ],
    });
    fixture = TestBed.createComponent(HopDonChoXuLyPage);
    fixture.detectChanges();
  }

  beforeEach(() => {
    goiXuLy = [];
  });

  it('tải hộp đơn chờ xử lý và hiện số dòng', () => {
    taoTrang(() => {
      goiXuLy.push('khong-goi');
      return of(undefined);
    });
    expect(fixture.componentInstance.ds().map((d) => d.id)).toEqual([1]);
    expect(fixture.nativeElement.textContent).toContain('Tạm dừng (C03)');
  });

  it('đồng ý gửi dongY=true và không kèm lý do', () => {
    taoTrang((p) => {
      goiXuLy.push(p);
      return of(undefined);
    });
    fixture.componentInstance.dongY(don(1));
    expect(goiXuLy).toEqual([{ id: 1, body: { dongY: true, lyDo: null } }]);
  });

  it('từ chối bắt buộc lý do: để trống thì không gọi API', () => {
    taoTrang((p) => {
      goiXuLy.push(p);
      return of(undefined);
    });
    const page = fixture.componentInstance;
    page.moTuChoi(don(1));
    page.xacNhanTuChoi(don(1));
    expect(goiXuLy).toEqual([]);
    expect(page.formTuChoi.controls.lyDo.invalid).toBe(true);
  });

  it('từ chối có lý do gửi dongY=false kèm lý do đã cắt khoảng trắng', () => {
    taoTrang((p) => {
      goiXuLy.push(p);
      return of(undefined);
    });
    const page = fixture.componentInstance;
    page.moTuChoi(don(1));
    page.formTuChoi.controls.lyDo.setValue('  Chưa đủ hồ sơ.  ');
    page.xacNhanTuChoi(don(1));
    expect(goiXuLy).toEqual([{ id: 1, body: { dongY: false, lyDo: 'Chưa đủ hồ sơ.' } }]);
  });

  it('lỗi khi xử lý thì giữ thông báo lỗi', () => {
    taoTrang(() => throwError(() => new Error('Máy chủ lỗi')));
    fixture.componentInstance.dongY(don(1));
    expect(fixture.componentInstance.loi()).not.toBeNull();
    expect(fixture.componentInstance.dangXuLyId()).toBeNull();
  });
});
