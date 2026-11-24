import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of } from 'rxjs';

import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { BanCuoiGvhdComponent } from './ban-cuoi-gvhd.component';

const danhSach: BanCuoiChoTiepNhanItem[] = [
  {
    phienBanId: 31,
    svTrongDotId: 11,
    maSV: '6551019115',
    hoTen: 'Trần Thị Bình',
    maDot: 'DEMO-HK1-26-27-HCM',
    ngayNop: '2026-11-16T08:00:00',
    gvhdDongY: false,
    ngayGvhdXacNhan: null,
  },
];

describe('BanCuoiGvhdComponent', () => {
  let fixture: ComponentFixture<BanCuoiGvhdComponent>;
  let api: {
    quyenBanCuoiChoGvhd: ReturnType<typeof vi.fn>;
    quyenBanCuoiGvhd: ReturnType<typeof vi.fn>;
  };
  let message: {
    success: ReturnType<typeof vi.fn>;
    error: ReturnType<typeof vi.fn>;
    warning: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    api = {
      quyenBanCuoiChoGvhd: vi.fn(() => of(danhSach)),
      quyenBanCuoiGvhd: vi.fn(() => of(undefined)),
    };
    message = { success: vi.fn(), error: vi.fn(), warning: vi.fn() };
    TestBed.configureTestingModule({
      imports: [BanCuoiGvhdComponent],
      providers: [
        { provide: QuyenDocDuyetService, useValue: api },
        { provide: NzMessageService, useValue: message },
      ],
    });
    fixture = TestBed.createComponent(BanCuoiGvhdComponent);
    fixture.componentRef.setInput('dotId', 7);
    fixture.detectChanges();
  });

  function nut(nhan: string): HTMLButtonElement {
    const found = [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) =>
      b.textContent?.includes(nhan),
    );
    if (!found) throw new Error(`Không thấy nút «${nhan}»`);
    return found;
  }

  it('tải bản cuối chờ GVHD đúng đợt và hiện mã SV', () => {
    expect(api.quyenBanCuoiChoGvhd).toHaveBeenCalledWith({ dotId: 7 });
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('6551019115');
  });

  it('Đồng ý gửi quyết định đồng ý, không kèm nhận xét', () => {
    nut('Đồng ý').click();
    expect(api.quyenBanCuoiGvhd).toHaveBeenCalledWith({
      id: 31,
      body: { dongY: true, nhanXet: null },
    });
    expect(message.success).toHaveBeenCalled();
  });

  it('Yêu cầu nộp lại không có nhận xét thì không gọi API', () => {
    nut('Yêu cầu nộp lại').click();
    expect(api.quyenBanCuoiGvhd).not.toHaveBeenCalled();
    expect(message.warning).toHaveBeenCalledWith('Yêu cầu nộp lại bản cuối phải có nhận xét.');
  });

  it('Yêu cầu nộp lại có nhận xét gửi quyết định không đồng ý kèm nhận xét', () => {
    (fixture.componentInstance as unknown as { lyDo: { set: (v: string) => void } }).lyDo.set(
      ' Thiếu số liệu thực nghiệm. ',
    );
    fixture.detectChanges();
    nut('Yêu cầu nộp lại').click();
    expect(api.quyenBanCuoiGvhd).toHaveBeenCalledWith({
      id: 31,
      body: { dongY: false, nhanXet: 'Thiếu số liệu thực nghiệm.' },
    });
  });
});
