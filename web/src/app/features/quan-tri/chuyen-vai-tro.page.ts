import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';

import type { ChuyenVaiTroUngVienItem } from '../../api/models/chuyen-vai-tro-ung-vien-item';
import { ChuyenVaiTroService } from '../../api/services/chuyen-vai-tro.service';
import { AuthService } from '../../core/auth/auth.service';
import { moTaPhamVi, VAI_TRO_KIEM_THU } from '../../core/auth/vai-tro-kiem-thu';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

export { moTaPhamVi } from '../../core/auth/vai-tro-kiem-thu';

/**
 * Quản trị chuyển vai trò để kiểm thử chức năng: chọn vai trò → chọn tài khoản → «Đóng vai». Mọi thao tác sau đó chạy bằng
 * quyền THẬT của tài khoản đó (máy chủ kiểm), có banner «Quay về Quản trị» ở đầu trang; máy chủ ghi AuditLog.
 */
@Component({
  selector: 'app-chuyen-vai-tro-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzAlertModule,
    NzButtonModule,
    NzInputModule,
    NzTableModule,
    NzTagModule,
    SvgIconComponent,
  ],
  template: `
    <section class="page-head">
      <div>
        <h2>Chuyển vai trò để kiểm thử</h2>
        <p class="phu">
          Đóng vai một tài khoản để thử chức năng đúng như người dùng đó thấy. Máy chủ kiểm quyền
          thật của tài khoản và ghi nhật ký; bấm «Quay về Quản trị» ở đầu trang để trở lại.
        </p>
      </div>
    </section>

    @if (duocBat() === false) {
      <nz-alert
        nzType="warning"
        nzShowIcon
        nzMessage="Chức năng đang tắt"
        nzDescription="Bật bằng cấu hình QuanTri:ChoPhepChuyenVaiTro = true (mặc định chỉ bật ở môi trường phát triển/kiểm thử)."
      />
    } @else {
      <div class="vai-tro" role="radiogroup" aria-label="Chọn vai trò">
        @for (v of vaiTro; track v.ma) {
          <button
            type="button"
            class="the"
            role="radio"
            [attr.aria-checked]="maChon() === v.ma"
            [class.chon]="maChon() === v.ma"
            (click)="chonVaiTro(v.ma)"
          >
            <app-svg-icon [name]="v.icon" class="icon" />
            <span class="ten">{{ v.ten }}</span>
            <span class="mo-ta">{{ v.moTa }}</span>
          </button>
        }
      </div>

      <div class="tim">
        <nz-input-group [nzPrefix]="kinhLup">
          <input
            nz-input
            aria-label="Tìm tài khoản"
            placeholder="Tìm theo tên đăng nhập hoặc họ tên"
            [ngModel]="tuKhoa()"
            (ngModelChange)="timKiem$.next($event)"
          />
        </nz-input-group>
        <ng-template #kinhLup><app-svg-icon name="tim-kiem" /></ng-template>
      </div>

      <nz-table
        nzSize="middle"
        [nzData]="ungVien()"
        [nzLoading]="dangTai()"
        [nzShowPagination]="false"
        [nzNoResult]="khongCo"
      >
        <thead>
          <tr>
            <th>Tài khoản</th>
            <th>Họ tên</th>
            <th>Vai trò & phạm vi</th>
            <th class="cot-nut"></th>
          </tr>
        </thead>
        <tbody>
          @for (u of ungVien(); track u.taiKhoanId) {
            <tr>
              <td class="tk">{{ u.tenDangNhap }}</td>
              <td>{{ u.hoTen ?? '—' }}</td>
              <td>
                @for (p of u.vaiTro; track $index) {
                  <nz-tag nzColor="processing">{{ moTa(p) }}</nz-tag>
                }
              </td>
              <td class="cot-nut">
                <button
                  nz-button
                  nzType="primary"
                  [nzLoading]="dangChuyen() === u.taiKhoanId"
                  [disabled]="dangChuyen() !== null"
                  (click)="dongVai(u)"
                >
                  <app-svg-icon name="doi-vai" /> Đóng vai
                </button>
              </td>
            </tr>
          }
        </tbody>
      </nz-table>
      <ng-template #khongCo>Không có tài khoản phù hợp.</ng-template>
    }
  `,
  styles: `
    .phu {
      color: var(--upm-muted);
      max-width: 760px;
    }
    .vai-tro {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
      gap: 12px;
      margin-bottom: 16px;
    }
    .the {
      display: grid;
      grid-template-columns: auto 1fr;
      grid-template-rows: auto auto;
      column-gap: 10px;
      row-gap: 2px;
      align-items: center;
      text-align: left;
      padding: 12px 14px;
      border: 1px solid var(--upm-border);
      border-radius: 10px;
      background: var(--upm-surface);
      cursor: pointer;
      transition:
        border-color 0.15s,
        box-shadow 0.15s,
        transform 0.15s;
    }
    .the:hover {
      border-color: var(--upm-sunset);
      transform: translateY(-1px);
    }
    .the:focus-visible {
      outline: 2px solid var(--upm-sky-strong);
      outline-offset: 2px;
    }
    .the.chon {
      border-color: var(--upm-sunset);
      box-shadow: 0 0 0 3px var(--upm-sunset-soft);
      background: linear-gradient(180deg, var(--upm-surface), var(--upm-sunset-wash));
    }
    .icon {
      grid-row: span 2;
      font-size: 22px;
      color: var(--upm-sunset-strong);
    }
    .ten {
      font-weight: 600;
      color: var(--upm-ink);
    }
    .mo-ta {
      font-size: 12px;
      color: var(--upm-muted);
    }
    .tim {
      max-width: 420px;
      margin-bottom: 12px;
    }
    .tk {
      font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
    }
    .cot-nut {
      width: 140px;
      text-align: right;
    }
  `,
})
export class ChuyenVaiTroPage {
  private readonly api = inject(ChuyenVaiTroService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly vaiTro = VAI_TRO_KIEM_THU;
  protected readonly moTa = moTaPhamVi;
  protected readonly duocBat = signal<boolean | null>(null);
  protected readonly maChon = signal<string>(VAI_TRO_KIEM_THU[0].ma);
  protected readonly tuKhoa = signal('');
  protected readonly ungVien = signal<ChuyenVaiTroUngVienItem[]>([]);
  protected readonly dangTai = signal(false);
  protected readonly dangChuyen = signal<number | null>(null);
  protected readonly timKiem$ = new Subject<string>();
  protected readonly tenVaiTroChon = computed(
    () => VAI_TRO_KIEM_THU.find((v) => v.ma === this.maChon())?.ten ?? '',
  );

  constructor() {
    this.api
      .chuyenVaiTroTrangThai()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((bat) => {
        this.duocBat.set(bat);
        if (bat) this.tai();
      });
    this.timKiem$
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe((q) => {
        this.tuKhoa.set(q);
        this.tai();
      });
  }

  chonVaiTro(ma: string): void {
    this.maChon.set(ma);
    this.tai();
  }

  dongVai(u: ChuyenVaiTroUngVienItem): void {
    this.dangChuyen.set(u.taiKhoanId);
    this.auth
      .batDauDongVai(u.taiKhoanId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangChuyen.set(null);
          this.message.success(
            `Đang đóng vai ${u.hoTen ?? u.tenDangNhap} (${this.tenVaiTroChon()}).`,
          );
          void this.router.navigateByUrl('/');
        },
        error: (e: unknown) => {
          this.dangChuyen.set(null);
          this.message.error(thongBaoLoi(e));
        },
      });
  }

  private tai(): void {
    this.dangTai.set(true);
    this.api
      .chuyenVaiTroUngVien({ vaiTro: this.maChon(), q: this.tuKhoa() || undefined })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.ungVien.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
