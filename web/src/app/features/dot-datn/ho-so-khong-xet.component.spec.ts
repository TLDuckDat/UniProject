import { TestBed } from '@angular/core/testing';

import { HoSoKhongXetComponent } from './ho-so-khong-xet.component';

describe('HoSoKhongXetComponent (lô xét không bỏ qua im lặng)', () => {
  function tao(loi: unknown[], boQua: unknown[]): HTMLElement {
    TestBed.configureTestingModule({ imports: [HoSoKhongXetComponent] });
    const fixture = TestBed.createComponent(HoSoKhongXetComponent);
    fixture.componentRef.setInput('loi', loi);
    fixture.componentRef.setInput('boQua', boQua);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('hiện từng hồ sơ bỏ qua kèm mã SV và lý do', () => {
    const el = tao(
      [],
      [
        {
          svTrongDotId: 1,
          maSV: '6551019001',
          code: 'UPM_XET_GIAO_DA_CO_KET_QUA',
          lyDo: 'Đã có kết quả xét giao; dùng «Xét lại» (A19).',
        },
      ],
    );
    expect(el.textContent).toContain('Hồ sơ không xét trong lượt này (1), kèm lý do');
    expect(el.querySelector('.ds-bo-qua')?.textContent).toContain(
      '6551019001: Đã có kết quả xét giao; dùng «Xét lại» (A19).',
    );
  });

  it('hiện hồ sơ lỗi kèm thông báo, tách khỏi danh sách bỏ qua', () => {
    const el = tao(
      [
        {
          svTrongDotId: 2,
          maSV: '6551019002',
          code: 'UPM_XET_GIAO_THIEU_TIEN_DO',
          message: 'Chưa đồng bộ thông tin tiến độ.',
        },
      ],
      [],
    );
    expect(el.querySelector('.ds-loi')?.textContent).toContain(
      '6551019002: Chưa đồng bộ thông tin tiến độ.',
    );
    expect(el.querySelector('.ds-bo-qua')).toBeNull();
  });

  it('không hiện gì khi mọi hồ sơ đã được xét', () => {
    const el = tao([], []);
    expect(el.querySelector('nz-alert')).toBeNull();
  });
});
