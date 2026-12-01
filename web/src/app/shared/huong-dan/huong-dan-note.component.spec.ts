import { computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { NzMessageService } from 'ng-zorro-antd/message';

import { AuthService } from '../../core/auth/auth.service';
import { HuongDanNoteComponent } from './huong-dan-note.component';
import { HuongDanService } from './huong-dan.service';

describe('HuongDanNoteComponent', () => {
  function setup(opts: { vaiTro?: string[]; quyen?: string[] } = {}) {
    localStorage.clear();
    const nguoiDung = signal({ tenDangNhap: 'tester' });
    const quyenSet = computed(() => new Set(opts.quyen ?? []));
    const vaiTro = opts.vaiTro ?? [];

    const auth = {
      nguoiDung,
      quyen: quyenSet,
      coVaiTro: (...v: string[]) => v.some((x) => vaiTro.includes(x)),
      coQuyen: (...q: string[]) => q.some((x) => (opts.quyen ?? []).includes(x)),
    };
    const msg = { info: vi.fn() };

    TestBed.configureTestingModule({
      imports: [HuongDanNoteComponent],
      providers: [
        HuongDanService,
        { provide: AuthService, useValue: auth },
        { provide: NzMessageService, useValue: msg },
      ],
    });

    const fixture = TestBed.createComponent(HuongDanNoteComponent);
    fixture.componentRef.setInput('muc', 'trang-chu');
    fixture.detectChanges();
    return { fixture, service: TestBed.inject(HuongDanService), msg };
  }

  it('lọc ghi chú đúng theo vai trò hoặc quyền hiện tại', () => {
    const { fixture } = setup({ quyen: ['Dot.QuanLy'] });
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Nhiệm vụ trọng tâm của Phòng Đào tạo');
    expect(text).not.toContain('Quy trình bắt đầu cho Quản trị hệ thống');
  });

  it('bấm «Ẩn hướng dẫn» sẽ tắt hiển thị ghi chú và thông báo bật lại trong Tài khoản', () => {
    const { fixture, service, msg } = setup({ vaiTro: ['QuanTri'] });
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Quy trình bắt đầu cho Quản trị hệ thống',
    );

    const anBtn = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((b) => b.textContent?.includes('Ẩn hướng dẫn'))!;
    anBtn.click();
    fixture.detectChanges();

    expect(service.hienHuongDan()).toBe(false);
    expect((fixture.nativeElement as HTMLElement).querySelector('.hd-wrap')).toBeNull();
    expect(msg.info).toHaveBeenCalled();

    service.datHienHuongDan(true);
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.hd-wrap')).not.toBeNull();
  });

  it('bấm «Sổ tay mọi vai trò» sẽ mở drawer hướng dẫn', () => {
    const { fixture, service } = setup({ vaiTro: ['QuanTri'] });
    const moBtn = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((b) => b.textContent?.includes('Sổ tay mọi vai trò'))!;
    moBtn.click();

    expect(service.drawerMo()).toBe(true);
    expect(service.actorDangXem()).toBe('QuanTri');
  });
});
