import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { TestBed } from '@angular/core/testing';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of } from 'rxjs';

import type { MocTienDoItem } from '../../api/models/moc-tien-do-item';
import { TienDoService } from '../../api/services/tien-do.service';
import { TabMocTienDoComponent } from './tab-moc-tien-do.component';

const mocs: MocTienDoItem[] = [
  {
    id: 1,
    dotId: 1,
    maMoc: 'M1',
    ngayHan: '2099-12-01',
    tuanTu: 3,
    tuanDen: 4,
    soSVDaNop: 2,
    yeuCauToiThieuPct: null,
  },
  {
    id: 2,
    dotId: 1,
    maMoc: 'M2',
    ngayHan: '2099-12-20',
    tuanTu: 8,
    tuanDen: 9,
    soSVDaNop: 0,
    yeuCauToiThieuPct: 60,
  },
  {
    id: 3,
    dotId: 1,
    maMoc: 'M3',
    ngayHan: '2000-01-10',
    tuanTu: 12,
    tuanDen: 13,
    soSVDaNop: 1,
    yeuCauToiThieuPct: null,
  },
];

describe('TabMocTienDoComponent', () => {
  beforeAll(() => registerLocaleData(localeVi));

  function setup(opts: { laPhongDaoTao: boolean; laTruongBoMon: boolean }) {
    const api = {
      tienDoMocDanhSach: vi.fn(() => of(mocs)),
      tienDoMocCapNhat: vi.fn(() => of(mocs[0])),
    };
    const message = { success: vi.fn(), error: vi.fn() };
    TestBed.configureTestingModule({
      imports: [TabMocTienDoComponent],
      providers: [
        provideNzIconsTesting(),
        { provide: TienDoService, useValue: api },
        { provide: NzMessageService, useValue: message },
      ],
    });
    const fixture = TestBed.createComponent(TabMocTienDoComponent);
    fixture.componentRef.setInput('dotId', 1);
    fixture.componentRef.setInput('laPhongDaoTao', opts.laPhongDaoTao);
    fixture.componentRef.setInput('laTruongBoMon', opts.laTruongBoMon);
    return { fixture, api };
  }

  function nutSua(el: HTMLElement): number {
    return Array.from(el.querySelectorAll('button')).filter((b) =>
      b.textContent?.includes('Sửa hạn'),
    ).length;
  }

  it('Phòng ĐT: thấy nút sửa trên cả mốc đã qua hạn', async () => {
    const { fixture, api } = setup({ laPhongDaoTao: true, laTruongBoMon: false });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(api.tienDoMocDanhSach).toHaveBeenCalledWith({ dotId: 1 });
    expect(nutSua(fixture.nativeElement)).toBe(3);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Đã qua hạn');
  });

  it('Trưởng BM: không sửa được mốc đã qua hạn (M3), sửa được mốc chưa qua', async () => {
    const { fixture } = setup({ laPhongDaoTao: false, laTruongBoMon: true });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(nutSua(fixture.nativeElement)).toBe(2);
  });

  it('không có quyền → không có nút sửa', async () => {
    const { fixture } = setup({ laPhongDaoTao: false, laTruongBoMon: false });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(nutSua(fixture.nativeElement)).toBe(0);
  });

  it('hiển thị số SV đã nộp theo từng mốc', async () => {
    const { fixture } = setup({ laPhongDaoTao: true, laTruongBoMon: false });
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const dong = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr'));
    expect(dong[0]?.textContent).toContain('2');
    expect(dong[2]?.textContent).toContain('1');
  });
});
