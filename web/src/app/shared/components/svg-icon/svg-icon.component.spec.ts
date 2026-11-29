import { TestBed } from '@angular/core/testing';

import { SvgIconComponent } from './svg-icon.component';

describe('SvgIconComponent', () => {
  it('tạo đường dẫn mask-image tới file .svg tương ứng trong /icons/', () => {
    TestBed.configureTestingModule({
      imports: [SvgIconComponent],
    });
    const fixture = TestBed.createComponent(SvgIconComponent);
    fixture.componentRef.setInput('name', 'de-tai');
    fixture.detectChanges();

    const mask = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>(
      '.app-svg-mask',
    )!;
    expect(mask.style.maskImage || mask.style.webkitMaskImage).toContain('/icons/de-tai.svg');
  });

  it('bật class xoay khi spin = true và áp kích thước pixel khi truyền size', () => {
    TestBed.configureTestingModule({
      imports: [SvgIconComponent],
    });
    const fixture = TestBed.createComponent(SvgIconComponent);
    fixture.componentRef.setInput('name', 'dang-tai.svg');
    fixture.componentRef.setInput('spin', true);
    fixture.componentRef.setInput('size', 22);
    fixture.detectChanges();

    const host = fixture.nativeElement as HTMLElement;
    expect(host.classList.contains('app-svg-icon-spin')).toBe(true);
    expect(host.style.width).toBe('22px');
    expect(host.style.height).toBe('22px');
  });
});
