import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzSpinModule } from 'ng-zorro-antd/spin';

import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { LamLaiKiemTraItem } from '../../api/models/lam-lai-kiem-tra-item';
import { LamLaiService } from '../../api/services/lam-lai.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

/**
 * SV đăng ký làm lại ĐATN (13.3, G04): hiện điều kiện (lý do nếu chưa được) và các đợt mở cùng cơ sở để chọn.
 * Mở khi có hồ sơ được truyền vào; «daDangKy» khi đăng ký xong, «dong» khi đóng mà không đăng ký.
 */
@Component({
  selector: 'app-dang-ky-lam-lai',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FormsModule, NzAlertModule, NzModalModule, NzSelectModule, NzSpinModule],
  template: `
    <nz-modal
      [nzVisible]="hoSo() !== null"
      nzTitle="Đăng ký làm lại ĐATN"
      nzOkText="Đăng ký làm lại"
      [nzOkDisabled]="!(kiemTra()?.coTheDangKy ?? false) || dotChon() === null"
      [nzOkLoading]="dang()"
      (nzOnCancel)="dong.emit()"
      (nzOnOk)="dangKy()"
    >
      <ng-container *nzModalContent>
        @if (kiemTra(); as kt) {
          @if (kt.lyDo) {
            <nz-alert class="mb" nzType="warning" nzShowIcon [nzMessage]="kt.lyDo" />
          }
          @if (kt.hanToiDa) {
            <p class="phu">Thời gian học tối đa (G04): {{ kt.hanToiDa | date: 'dd/MM/yyyy' }}</p>
          }
          @if (kt.dotMo.length > 0) {
            <p>Chọn đợt đăng ký làm lại (cùng cơ sở với hồ sơ cũ):</p>
            <nz-select
              class="chon-dot"
              nzPlaceHolder="Chọn đợt"
              [ngModel]="dotChon()"
              (ngModelChange)="dotChon.set($event)"
            >
              @for (d of kt.dotMo; track d.id) {
                <nz-option
                  [nzValue]="d.id"
                  [nzLabel]="d.tenDot + ' (' + d.maDot + ' · ' + d.namHoc + ' HK' + d.hocKy + ')'"
                />
              }
            </nz-select>
          }
        } @else {
          <nz-spin />
        }
      </ng-container>
    </nz-modal>
  `,
  styles: `
    .mb {
      display: block;
      margin-bottom: 12px;
    }
    .phu {
      color: rgba(0, 0, 0, 0.55);
    }
    .dot {
      display: block;
      margin: 6px 0;
    }
  `,
})
export class DangKyLamLaiComponent {
  /** Hồ sơ đang đăng ký làm lại; null khi đóng. */
  readonly hoSo = input<HoSoCuaToiXetGiaoItem | null>(null);
  readonly dong = output<void>();
  readonly daDangKy = output<void>();

  private readonly api = inject(LamLaiService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly kiemTra = signal<LamLaiKiemTraItem | null>(null);
  protected readonly dotChon = signal<number | null>(null);
  protected readonly dang = signal(false);

  constructor() {
    effect(() => {
      const h = this.hoSo();
      if (h) {
        this.taiDieuKien(h.svTrongDotId);
      } else {
        this.kiemTra.set(null);
        this.dotChon.set(null);
      }
    });
  }

  protected dangKy(): void {
    const h = this.hoSo();
    const dot = this.dotChon();
    if (!h || dot === null) return;
    this.dang.set(true);
    this.api
      .svLamLai({ id: h.svTrongDotId, body: { dotId: dot } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dang.set(false);
          this.message.success('Đã đăng ký làm lại. Hồ sơ mới nằm ở đợt đã chọn.');
          this.daDangKy.emit();
        },
        error: (e: unknown) => {
          this.dang.set(false);
          this.message.error(thongBaoLoi(e));
        },
      });
  }

  private taiDieuKien(svTrongDotId: number): void {
    this.kiemTra.set(null);
    this.dotChon.set(null);
    this.api
      .svLamLaiKiemTra({ id: svTrongDotId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kt) => {
          this.kiemTra.set(kt);
          if (kt.coTheDangKy && kt.dotMo.length === 1) {
            this.dotChon.set(kt.dotMo[0].id);
          }
        },
        error: (e: unknown) => {
          this.message.error(thongBaoLoi(e));
          this.dong.emit();
        },
      });
  }
}
