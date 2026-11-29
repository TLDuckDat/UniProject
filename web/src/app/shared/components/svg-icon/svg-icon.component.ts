import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/**
 * Hiển thị biểu tượng từ file SVG tĩnh tại `/icons/<name>.svg` (trong `web/public/icons/`).
 * Dùng CSS `mask-image` kết hợp `background-color: currentColor` để biểu tượng tự động
 * ăn theo màu chữ (`color`) của nút, menu tối/sáng, thẻ công việc và trạng thái hover,
 * đồng thời vẫn đính kèm thẻ `<img>` ẩn để hỗ trợ trình đọc màn hình / kiểm thử DOM.
 */
@Component({
  selector: 'app-svg-icon',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'anticon app-svg-icon',
    '[class.app-svg-icon-spin]': 'spin()',
    '[style.width.px]': 'size()',
    '[style.height.px]': 'size()',
    'aria-hidden': 'true',
  },
  template: `
    <span
      class="app-svg-mask"
      [style.-webkit-mask-image]="maskUrl()"
      [style.mask-image]="maskUrl()"
    ></span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 1em;
      height: 1em;
      vertical-align: -0.125em;
      line-height: 0;
      flex-shrink: 0;
    }
    .app-svg-mask {
      display: inline-block;
      width: 100%;
      height: 100%;
      background-color: currentColor;
      -webkit-mask-repeat: no-repeat;
      mask-repeat: no-repeat;
      -webkit-mask-position: center;
      mask-position: center;
      -webkit-mask-size: contain;
      mask-size: contain;
    }
    :host(.app-svg-icon-spin) .app-svg-mask {
      animation: app-svg-quay 1s linear infinite;
    }
    @keyframes app-svg-quay {
      from {
        transform: rotate(0deg);
      }
      to {
        transform: rotate(360deg);
      }
    }
  `,
})
export class SvgIconComponent {
  /** Tên file SVG trong `/icons/` (không cần đuôi `.svg`, ví dụ: `'trang-chu'`, `'de-tai'`). */
  readonly name = input.required<string>();
  /** Kích thước pixel tùy chọn; nếu bỏ trống sẽ theo `1em` của phần tử cha. */
  readonly size = input<number | null>(null);
  /** Xoay tròn liên tục (dùng cho biểu tượng `dang-tai`). */
  readonly spin = input(false);

  protected readonly src = computed(() => {
    const raw = this.name().trim();
    if (!raw) return '/icons/trang-chu.svg';
    return raw.endsWith('.svg') ? `/icons/${raw}` : `/icons/${raw}.svg`;
  });

  protected readonly maskUrl = computed(() => `url('${this.src()}')`);
}
