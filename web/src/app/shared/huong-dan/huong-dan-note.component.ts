import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzTagModule } from 'ng-zorro-antd/tag';

import { AuthService } from '../../core/auth/auth.service';
import { HUONG_DAN_THEO_MUC, HuongDanManHinhMuc } from './huong-dan-du-lieu';
import { HuongDanService } from './huong-dan.service';

/**
 * Khung ghi chú hướng dẫn ngữ cảnh đặt ở đầu màn hình nghiệp vụ.
 * Tự lọc theo vai trò/quyền của tài khoản hiện tại và tự ẩn khi người dùng tắt hướng dẫn ở «Tài khoản của tôi».
 */
@Component({
  selector: 'app-huong-dan-note',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NzAlertModule, NzButtonModule, NzTagModule],
  template: `
    @if (huongDan.hienHuongDan() && danhSachMuc().length > 0) {
      <section class="hd-wrap" aria-label="Hướng dẫn sử dụng trang">
        <div class="hd-head">
          <div class="hd-title">
            <span class="hd-badge">Hướng dẫn thao tác</span>
            @for (m of danhSachMuc(); track m.key) {
              <nz-tag nzColor="blue">{{ m.vaiTroNhan }}</nz-tag>
            }
          </div>
          <div class="hd-actions">
            <button nz-button nzType="link" nzSize="small" type="button" (click)="moSoTay()">
              Sổ tay mọi vai trò
            </button>
            <button nz-button nzType="link" nzSize="small" type="button" (click)="anHuongDan()">
              Ẩn hướng dẫn
            </button>
          </div>
        </div>

        <div class="hd-list">
          @for (m of danhSachMuc(); track m.key) {
            <div class="hd-item">
              <div class="hd-item-title">{{ m.tieuDe }}</div>
              <ol class="hd-steps">
                @for (b of m.buoc; track $index) {
                  <li>{{ b }}</li>
                }
              </ol>
              @if (m.meo) {
                <p class="hd-tip"><strong>Lưu ý:</strong> {{ m.meo }}</p>
              }
            </div>
          }
        </div>
      </section>
    }
  `,
  styles: `
    .hd-wrap {
      margin: 0 0 16px;
      padding: 12px 14px;
      border: 1px solid #d6e4ff;
      border-left: 4px solid var(--upm-sky-strong, #2f6aa5);
      border-radius: 10px;
      background: linear-gradient(135deg, #f5f9ff 0%, #fffaf5 100%);
    }
    .hd-head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      flex-wrap: wrap;
      margin-bottom: 6px;
    }
    .hd-title {
      display: flex;
      align-items: center;
      gap: 6px;
      flex-wrap: wrap;
    }
    .hd-badge {
      font-weight: 600;
      font-size: 13px;
      color: var(--upm-sky-strong, #2f6aa5);
    }
    .hd-actions {
      display: flex;
      align-items: center;
      gap: 4px;
    }
    .hd-list {
      display: grid;
      gap: 10px;
    }
    .hd-item-title {
      font-weight: 600;
      font-size: 13px;
      margin-bottom: 4px;
      color: var(--upm-ink, #1f1b1a);
    }
    .hd-steps {
      margin: 0;
      padding-left: 18px;
      font-size: 13px;
      line-height: 1.5;
      color: rgba(0, 0, 0, 0.78);
    }
    .hd-steps li + li {
      margin-top: 2px;
    }
    .hd-tip {
      margin: 6px 0 0;
      font-size: 12px;
      color: rgba(0, 0, 0, 0.65);
    }
  `,
})
export class HuongDanNoteComponent {
  readonly muc = input.required<string>();

  protected readonly huongDan = inject(HuongDanService);
  private readonly auth = inject(AuthService, { optional: true });
  private readonly message = inject(NzMessageService, { optional: true });

  protected readonly danhSachMuc = computed<HuongDanManHinhMuc[]>(() => {
    if (typeof this.auth?.nguoiDung === 'function') this.auth.nguoiDung();
    if (typeof this.auth?.quyen === 'function') this.auth.quyen();
    const tatCa = HUONG_DAN_THEO_MUC[this.muc()] ?? [];
    const khop = tatCa.filter((m) => {
      const hasRoleRule = !!m.vaiTros?.length;
      const hasPermRule = !!m.quyens?.length;
      if (!hasRoleRule && !hasPermRule) return true;
      const okRole =
        hasRoleRule &&
        typeof this.auth?.coVaiTro === 'function' &&
        this.auth.coVaiTro(...(m.vaiTros ?? []));
      const okPerm =
        hasPermRule &&
        typeof this.auth?.coQuyen === 'function' &&
        this.auth.coQuyen(...(m.quyens ?? []));
      return okRole || okPerm;
    });
    return khop.length > 0 ? khop : tatCa.slice(0, 1);
  });

  protected moSoTay(): void {
    this.huongDan.moSoTay();
  }

  protected anHuongDan(): void {
    this.huongDan.datHienHuongDan(false);
    this.message?.info('Đã ẩn ghi chú hướng dẫn. Bạn có thể bật lại trong «Tài khoản của tôi».');
  }
}
