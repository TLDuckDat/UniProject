import { HttpClient } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormGroup,
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzDescriptionsModule } from 'ng-zorro-antd/descriptions';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzTableModule } from 'ng-zorro-antd/table';

import type { NguoiDungResponse } from '../../api/models/nguoi-dung-response';
import { AuthService } from '../../core/auth/auth.service';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

interface DoiMatKhauControls {
  matKhauHienTai: FormControl<string>;
  matKhauMoi: FormControl<string>;
  xacNhanMatKhauMoi: FormControl<string>;
}

/**
 * Trang Tài khoản của tôi:
 * Chia 2 tab rõ ràng (không cần cuộn tìm bảng vai trò bên dưới):
 * 1) Thông tin cá nhân & Đổi mật khẩu
 * 2) Vai trò và phạm vi dữ liệu
 */
@Component({
  selector: 'app-tai-khoan-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzCardModule,
    NzDescriptionsModule,
    NzFormModule,
    NzInputModule,
    NzTableModule,
    SvgIconComponent,
  ],
  template: `
    @if (auth.nguoiDung(); as nd) {
      <section class="page-head">
        <div>
          <h2>Tài khoản của tôi</h2>
          <p class="phu">
            Quản lý thông tin cá nhân, cập nhật email nhận thông báo, đổi mật khẩu và xem phạm vi
            vai trò.
          </p>
        </div>
      </section>

      <nav class="upm-subtabs" role="tablist" aria-label="Các mục tài khoản của tôi">
        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabCon() === 'ho-so'"
          [attr.aria-selected]="tabCon() === 'ho-so'"
          (click)="tabCon.set('ho-so')"
        >
          <span>1. Thông tin &amp; Đổi mật khẩu</span>
        </button>

        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabCon() === 'vai-tro'"
          [attr.aria-selected]="tabCon() === 'vai-tro'"
          (click)="tabCon.set('vai-tro')"
        >
          <span>2. Vai trò &amp; Phạm vi dữ liệu</span>
          <span class="upm-tab-badge upm-tab-badge--calm">{{ nd.vaiTro.length }}</span>
        </button>
      </nav>

      <div role="tabpanel" [hidden]="tabCon() !== 'ho-so'">
        <div class="luoi-tk">
          <nz-card nzTitle="Thông tin cá nhân">
            <nz-descriptions nzBordered [nzColumn]="1" nzSize="middle">
              <nz-descriptions-item nzTitle="Tên đăng nhập">
                <strong>{{ nd.tenDangNhap }}</strong>
              </nz-descriptions-item>
              <nz-descriptions-item nzTitle="Họ tên">{{ nd.hoTen || '—' }}</nz-descriptions-item>
              <nz-descriptions-item nzTitle="Email liên hệ">
                @if (!dangSuaEmail()) {
                  <div class="dong-email">
                    <span>{{ nd.email || 'Chưa cập nhật email' }}</span>
                    <button
                      nz-button
                      nzType="link"
                      nzSize="small"
                      (click)="batDauSuaEmail(nd.email)"
                    >
                      Cập nhật email
                    </button>
                  </div>
                } @else {
                  <div class="form-email">
                    <input
                      nz-input
                      type="email"
                      [formControl]="emailControl"
                      placeholder="Nhập địa chỉ email của bạn"
                      aria-label="Email liên hệ"
                    />
                    <div class="nut-email">
                      <button
                        nz-button
                        nzType="primary"
                        nzSize="small"
                        [nzLoading]="dangLuuEmail()"
                        (click)="luuEmail()"
                      >
                        Lưu
                      </button>
                      <button nz-button nzSize="small" (click)="dangSuaEmail.set(false)">
                        Hủy
                      </button>
                    </div>
                  </div>
                }
              </nz-descriptions-item>
            </nz-descriptions>
          </nz-card>

          <nz-card nzTitle="Đổi mật khẩu">
            @if (loiMatKhau(); as loi) {
              <nz-alert class="mb" nzType="error" nzShowIcon [nzMessage]="loi" />
            }
            @if (thanhCongMatKhau()) {
              <nz-alert
                class="mb"
                nzType="success"
                nzShowIcon
                nzMessage="Đã đổi mật khẩu thành công."
              />
            }
            <form nz-form nzLayout="vertical" [formGroup]="formMatKhau" (ngSubmit)="doiMatKhau()">
              <nz-form-item>
                <nz-form-label nzRequired>Mật khẩu hiện tại</nz-form-label>
                <nz-form-control nzErrorTip="Vui lòng nhập mật khẩu hiện tại">
                  <nz-input-group [nzSuffix]="nutHienCu">
                    <input
                      nz-input
                      formControlName="matKhauHienTai"
                      [type]="hienCu() ? 'text' : 'password'"
                      autocomplete="current-password"
                      placeholder="Nhập mật khẩu đang dùng"
                    />
                  </nz-input-group>
                  <ng-template #nutHienCu>
                    <button
                      type="button"
                      class="toggle-mk"
                      (click)="hienCu.set(!hienCu())"
                      [attr.aria-label]="hienCu() ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'"
                    >
                      <app-svg-icon [name]="hienCu() ? 'an-mat-khau' : 'hien-mat-khau'" />
                    </button>
                  </ng-template>
                </nz-form-control>
              </nz-form-item>

              <nz-form-item>
                <nz-form-label nzRequired>Mật khẩu mới · tối thiểu 6 ký tự</nz-form-label>
                <nz-form-control nzErrorTip="Mật khẩu mới cần tối thiểu 6 ký tự">
                  <nz-input-group [nzSuffix]="nutHienMoi">
                    <input
                      nz-input
                      formControlName="matKhauMoi"
                      [type]="hienMoi() ? 'text' : 'password'"
                      autocomplete="new-password"
                      placeholder="Nhập mật khẩu mới"
                    />
                  </nz-input-group>
                  <ng-template #nutHienMoi>
                    <button
                      type="button"
                      class="toggle-mk"
                      (click)="hienMoi.set(!hienMoi())"
                      [attr.aria-label]="hienMoi() ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'"
                    >
                      <app-svg-icon [name]="hienMoi() ? 'an-mat-khau' : 'hien-mat-khau'" />
                    </button>
                  </ng-template>
                </nz-form-control>
              </nz-form-item>

              <nz-form-item>
                <nz-form-label nzRequired>Nhập lại mật khẩu mới</nz-form-label>
                <nz-form-control nzErrorTip="Vui lòng nhập lại mật khẩu mới">
                  <input
                    nz-input
                    formControlName="xacNhanMatKhauMoi"
                    [type]="hienMoi() ? 'text' : 'password'"
                    autocomplete="new-password"
                    placeholder="Xác nhận lại mật khẩu mới"
                  />
                </nz-form-control>
              </nz-form-item>

              <button
                nz-button
                nzType="primary"
                type="submit"
                [disabled]="formMatKhau.invalid"
                [nzLoading]="dangDoiMatKhau()"
              >
                Cập nhật mật khẩu
              </button>
            </form>
          </nz-card>
        </div>
      </div>

      <div role="tabpanel" [hidden]="tabCon() !== 'vai-tro'">
        <nz-card nzTitle="Vai trò và phạm vi dữ liệu">
          <nz-table [nzData]="nd.vaiTro" [nzShowPagination]="false" nzSize="small" #bang>
            <thead>
              <tr>
                <th>Vai trò</th>
                <th>Cơ sở</th>
                <th>Khoa</th>
                <th>Bộ môn</th>
              </tr>
            </thead>
            <tbody>
              @for (v of bang.data; track $index) {
                <tr>
                  <td>{{ v.tenVaiTro }}</td>
                  <td>{{ v.maCoSo ?? 'Toàn hệ thống' }}</td>
                  <td>{{ v.tenKhoa ?? (v.maCoSo ? 'Mọi khoa' : '—') }}</td>
                  <td>{{ v.tenBoMon ?? (v.tenKhoa ? 'Mọi bộ môn' : '—') }}</td>
                </tr>
              }
            </tbody>
          </nz-table>
        </nz-card>
      </div>
    }
  `,
  styles: `
    .phu {
      color: var(--upm-muted);
      margin: 0;
    }
    .luoi-tk {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(340px, 1fr));
      gap: 16px;
      align-items: start;
    }
    .mb {
      display: block;
      margin-bottom: 12px;
    }
    .dong-email {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      flex-wrap: wrap;
    }
    .form-email {
      display: grid;
      gap: 8px;
    }
    .nut-email {
      display: flex;
      gap: 8px;
    }
    .toggle-mk {
      border: 0;
      background: none;
      cursor: pointer;
      padding: 0;
      color: var(--upm-muted);
    }
  `,
})
export class TaiKhoanPage {
  protected readonly auth = inject(AuthService);
  private readonly http = inject(HttpClient, { optional: true });
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly message = inject(NzMessageService, { optional: true });
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tabCon = signal<'ho-so' | 'vai-tro'>('ho-so');
  protected readonly dangSuaEmail = signal(false);
  protected readonly dangLuuEmail = signal(false);
  protected readonly emailControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.email, Validators.maxLength(150)],
  });

  protected readonly hienCu = signal(false);
  protected readonly hienMoi = signal(false);
  protected readonly dangDoiMatKhau = signal(false);
  protected readonly loiMatKhau = signal<string | null>(null);
  protected readonly thanhCongMatKhau = signal(false);

  protected readonly formMatKhau: FormGroup<DoiMatKhauControls> = this.fb.group({
    matKhauHienTai: ['', [Validators.required]],
    matKhauMoi: ['', [Validators.required, Validators.minLength(6)]],
    xacNhanMatKhauMoi: ['', [Validators.required, Validators.minLength(6)]],
  });

  constructor() {
    effect(() => {
      const nd = this.auth.nguoiDung();
      untracked(() => {
        if (nd) {
          this.emailControl.setValue(nd.email ?? '');
        }
      });
    });
  }

  protected batDauSuaEmail(emailHienTai: string | null | undefined): void {
    this.emailControl.setValue(emailHienTai ?? '');
    this.dangSuaEmail.set(true);
  }

  protected luuEmail(): void {
    if (!this.http) return;
    if (this.emailControl.invalid) {
      this.message?.warning('Vui lòng nhập địa chỉ email hợp lệ.');
      return;
    }
    this.dangLuuEmail.set(true);
    this.http
      .put<NguoiDungResponse>('/api/v1/auth/ho-so', {
        email: this.emailControl.value.trim() || null,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (nd) => {
          this.dangLuuEmail.set(false);
          this.dangSuaEmail.set(false);
          this.auth.capNhatNguoiDung(nd);
          this.message?.success('Đã cập nhật địa chỉ email.');
        },
        error: (e: unknown) => {
          this.dangLuuEmail.set(false);
          this.message?.error(thongBaoLoi(e));
        },
      });
  }

  protected doiMatKhau(): void {
    if (!this.http || this.formMatKhau.invalid) return;
    this.loiMatKhau.set(null);
    this.thanhCongMatKhau.set(false);

    const { matKhauHienTai, matKhauMoi, xacNhanMatKhauMoi } = this.formMatKhau.getRawValue();
    if (matKhauMoi !== xacNhanMatKhauMoi) {
      this.loiMatKhau.set('Mật khẩu xác nhận không khớp với mật khẩu mới.');
      return;
    }
    if (matKhauMoi === matKhauHienTai) {
      this.loiMatKhau.set('Mật khẩu mới phải khác mật khẩu hiện tại.');
      return;
    }

    this.dangDoiMatKhau.set(true);
    this.http
      .post('/api/v1/auth/doi-mat-khau', { matKhauHienTai, matKhauMoi })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangDoiMatKhau.set(false);
          this.thanhCongMatKhau.set(true);
          this.formMatKhau.reset({
            matKhauHienTai: '',
            matKhauMoi: '',
            xacNhanMatKhauMoi: '',
          });
          this.message?.success('Đã đổi mật khẩu thành công.');
        },
        error: (e: unknown) => {
          this.dangDoiMatKhau.set(false);
          this.loiMatKhau.set(thongBaoLoi(e));
        },
      });
  }
}
