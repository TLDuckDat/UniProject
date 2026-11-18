import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Observable, of, throwError } from 'rxjs';

import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import type { LuuTruThuVienItem } from '../../api/models/luu-tru-thu-vien-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { ThuVienHangDoiPage } from './thu-vien-hang-doi.page';

function muc(id: number, extra: Partial<BanCuoiChoTiepNhanItem> = {}): BanCuoiChoTiepNhanItem {
  return {
    gvhdDongY: true,
    hoTen: `SV ${id}`,
    maDot: 'DATN-65',
    maSV: `65HN00${id}`,
    ngayGvhdXacNhan: '2026-11-17T09:00:00',
    ngayNop: '2026-11-16T08:00:00',
    phienBanId: id,
    svTrongDotId: id,
    ...extra,
  };
}

describe('ThuVienHangDoiPage', () => {
  let fixture: ComponentFixture<ThuVienHangDoiPage>;
  let soLanTai: number;
  let goiTiepNhan: { id: number }[];

  function taoTrang(
    danhSach: BanCuoiChoTiepNhanItem[],
    tiepNhan: (p: { id: number }) => Observable<LuuTruThuVienItem> = () =>
      of({} as LuuTruThuVienItem),
  ): void {
    TestBed.configureTestingModule({
      imports: [ThuVienHangDoiPage],
      providers: [
        provideRouter([]),
        {
          provide: QuyenDocDuyetService,
          useValue: {
            quyenBanCuoiChoTiepNhan: () => {
              soLanTai++;
              return of(danhSach);
            },
            quyenBanCuoiTiepNhan: (p: { id: number }) => {
              goiTiepNhan.push(p);
              return tiepNhan(p);
            },
          },
        },
      ],
    });
    fixture = TestBed.createComponent(ThuVienHangDoiPage);
    fixture.detectChanges();
  }

  function nutTiepNhan(): HTMLButtonElement[] {
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].filter((b) =>
      b.textContent?.includes('Tiếp nhận'),
    ) as HTMLButtonElement[];
  }

  beforeEach(() => {
    soLanTai = 0;
    goiTiepNhan = [];
  });

  it('hiện bản cuối chờ tiếp nhận kèm trạng thái xác nhận của GVHD', () => {
    taoTrang([muc(1), muc(2, { gvhdDongY: false, ngayGvhdXacNhan: null })]);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(fixture.componentInstance.ds().map((r) => r.phienBanId)).toEqual([1, 2]);
    expect(text).toContain('Đã đồng ý');
    expect(text).toContain('GVHD chưa đồng ý');
  });

  it('nút tiếp nhận bị khóa khi GVHD chưa đồng ý cho bản cuối', () => {
    taoTrang([muc(1), muc(2, { gvhdDongY: false, ngayGvhdXacNhan: null })]);
    const nut = nutTiepNhan();
    expect(nut.length).toBe(2);
    expect(nut[0].disabled).toBe(false);
    expect(nut[1].disabled).toBe(true);
  });

  it('tiếp nhận gọi API với id = phienBanId rồi tải lại hàng đợi', () => {
    taoTrang([muc(7)]);
    expect(soLanTai).toBe(1);
    fixture.componentInstance.tiepNhan(muc(7));
    expect(goiTiepNhan).toEqual([{ id: 7 }]);
    expect(soLanTai).toBe(2);
  });

  it('không gọi API tiếp nhận khi GVHD chưa đồng ý (chốt cả trong code, không chỉ nút)', () => {
    taoTrang([muc(3, { gvhdDongY: false })]);
    fixture.componentInstance.tiepNhan(muc(3, { gvhdDongY: false }));
    expect(goiTiepNhan).toEqual([]);
  });

  it('lỗi nghiệp vụ từ API hiển thị nguyên văn thông báo', () => {
    taoTrang([muc(4)], () =>
      throwError(
        () =>
          new HttpErrorResponse({
            status: 422,
            error: { code: 'UPM_BAN_CUOI_CHUA_DONG_Y', detail: 'Bản cuối chưa được GVHD đồng ý.' },
          }),
      ),
    );
    fixture.componentInstance.tiepNhan(muc(4));
    expect(fixture.componentInstance.loi()).toBe('Bản cuối chưa được GVHD đồng ý.');
    expect(fixture.componentInstance.dangXuLyId()).toBeNull();
  });

  it('hàng đợi rỗng hiện thông báo không có bản cuối', () => {
    taoTrang([]);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Không có bản cuối nào chờ tiếp nhận.',
    );
  });
});
