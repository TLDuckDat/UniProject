import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of } from 'rxjs';

import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { BanCuoiSvComponent } from './ban-cuoi-sv.component';

describe('BanCuoiSvComponent', () => {
  let fixture: ComponentFixture<BanCuoiSvComponent>;
  let api: { quyenNopBanCuoi: ReturnType<typeof vi.fn> };
  let message: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
    warning: ReturnType<typeof vi.fn>;
  };
  let gioiHan: { kiemFile: ReturnType<typeof vi.fn> };

  function taoThanhPhan(trangThai: string | null, svTrongDotId: number | null = 5): void {
    api = { quyenNopBanCuoi: vi.fn(() => of({ id: 1 })) };
    message = { success: vi.fn(), error: vi.fn(), warning: vi.fn() };
    gioiHan = { kiemFile: vi.fn(() => of(null)) };
    TestBed.configureTestingModule({
      imports: [BanCuoiSvComponent],
      providers: [
        { provide: QuyenDocDuyetService, useValue: api },
        { provide: NzMessageService, useValue: message },
        { provide: GioiHanTepService, useValue: gioiHan },
      ],
    });
    fixture = TestBed.createComponent(BanCuoiSvComponent);
    fixture.componentRef.setInput('svTrongDotId', svTrongDotId);
    fixture.componentRef.setInput('trangThai', trangThai);
    fixture.detectChanges();
  }

  function coNutNop(): boolean {
    return [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].some((b) =>
      b.textContent?.includes('Nộp bản cuối'),
    );
  }

  function chonFile(f: File): void {
    (fixture.componentInstance as unknown as { chon: (e: Event) => void }).chon({
      target: { files: [f] },
    } as unknown as Event);
    fixture.detectChanges();
  }

  it('không hiện khu vực bản cuối khi hồ sơ còn đang thực hiện', () => {
    taoThanhPhan('DANG_THUC_HIEN');
    expect(coNutNop()).toBe(false);
  });

  it('hồ sơ DAT: hiện khu vực nộp bản cuối', () => {
    taoThanhPhan('DAT');
    expect(coNutNop()).toBe(true);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Hồ sơ đã đạt');
  });

  it('hồ sơ CHO_BAN_CUOI: vẫn cho nộp lại và báo đang chờ GVHD', () => {
    taoThanhPhan('CHO_BAN_CUOI');
    expect(coNutNop()).toBe(true);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Đang chờ GVHD');
  });

  it('chọn file không phải PDF thì báo và không cho nộp', () => {
    taoThanhPhan('DAT');
    chonFile(new File(['x'], 'ban-cuoi.docx', { type: 'application/msword' }));
    expect(message.warning).toHaveBeenCalledWith('Bản cuối phải là file PDF.');
    expect(gioiHan.kiemFile).not.toHaveBeenCalled();
  });

  it('nộp PDF gửi đúng hồ sơ và phát sự kiện đã nộp', () => {
    taoThanhPhan('DAT', 5);
    const file = new File(['%PDF-1.4 ban cuoi'], 'ban-cuoi.pdf', { type: 'application/pdf' });
    chonFile(file);
    const daNop = vi.fn();
    fixture.componentInstance.daNop.subscribe(daNop);
    const nut = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) =>
      b.textContent?.includes('Nộp bản cuối'),
    );
    expect(nut).toBeDefined();
    nut?.click();
    expect(gioiHan.kiemFile).toHaveBeenCalledWith(file, 'QuyenDATN');
    expect(api.quyenNopBanCuoi).toHaveBeenCalledWith({ id: 5, body: { File: file } });
    expect(daNop).toHaveBeenCalled();
  });
});
