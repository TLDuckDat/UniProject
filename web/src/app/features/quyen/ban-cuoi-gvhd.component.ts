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
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

/**
 * GVHD xác nhận bản cuối (13.1): nổi bật khu vực khi có bản cuối đang chờ xác nhận,
 * nút «Đồng ý» màu xanh xác nhận rõ ràng, và khung nhập lý do khi «Yêu cầu nộp lại».
 */
@Component({
  selector: 'app-ban-cuoi-gvhd',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FormsModule, NzButtonModule, NzInputModule, NzTableModule, NzTagModule],
  template: `
    <section class="khu-ban-cuoi" [class.co-viec]="ds().length > 0">
      <div class="muc-dau">
        <h4>2. Bản cuối chờ xác nhận (GVHD)</h4>
        @if (ds().length > 0) {
          <nz-tag nzColor="orange">{{ ds().length }} bản cuối chờ GVHD xác nhận</nz-tag>
        }
      </div>

      <nz-table nzSize="small" [nzData]="ds()" [nzShowPagination]="false">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ tên</th>
            <th>Ngày nộp</th>
            <th>Xác nhận của GVHD</th>
          </tr>
        </thead>
        <tbody>
          @for (b of ds(); track b.phienBanId) {
            <tr>
              <td>
                <strong>{{ b.maSV }}</strong>
              </td>
              <td>{{ b.hoTen }}</td>
              <td>{{ b.ngayNop | date: 'dd/MM/yyyy HH:mm' }}</td>
              <td class="cum-nut">
                <button
                  nz-button
                  nzType="primary"
                  nzSize="small"
                  class="upm-btn-confirm"
                  [nzLoading]="dang() === b.phienBanId"
                  (click)="xacNhan(b, true)"
                >
                  Đồng ý
                </button>
                <button
                  nz-button
                  nzDanger
                  nzSize="small"
                  [nzLoading]="dang() === b.phienBanId"
                  (click)="xacNhan(b, false)"
                >
                  Yêu cầu nộp lại
                </button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="4">Không có bản cuối nào chờ GVHD xác nhận.</td>
            </tr>
          }
        </tbody>
      </nz-table>

      @if (ds().length > 0) {
        <label class="nhan-xet" [class.can-nhap]="canNhacLyDo()">
          <span>Nhận xét gửi sinh viên (bắt buộc khi bấm «Yêu cầu nộp lại»)</span>
          <textarea
            nz-input
            rows="2"
            maxlength="1000"
            placeholder="Ghi rõ nội dung cần chỉnh sửa nếu yêu cầu sinh viên nộp lại bản cuối..."
            [ngModel]="lyDo()"
            (ngModelChange)="lyDo.set($event); canNhacLyDo.set(false)"
          ></textarea>
        </label>
      }
    </section>
  `,
  styles: `
    .khu-ban-cuoi {
      margin-top: 4px;
    }
    .khu-ban-cuoi.co-viec {
      padding: 12px 14px;
      border-radius: 10px;
      border: 1px solid #fcd34d;
      background: #fffbeb;
    }
    .muc-dau {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 10px;
    }
    .muc-dau h4 {
      margin: 0;
      font-size: 14.5px;
      font-weight: 700;
    }
    .cum-nut {
      white-space: nowrap;
    }
    .cum-nut button + button {
      margin-left: 6px;
    }
    .nhan-xet {
      display: grid;
      gap: 4px;
      margin-top: 10px;
      font-size: 12.5px;
      color: var(--upm-muted);
    }
    .nhan-xet.can-nhap span {
      color: #dc2626;
      font-weight: 600;
    }
    .nhan-xet.can-nhap textarea {
      border-color: #dc2626;
    }
  `,
})
export class BanCuoiGvhdComponent {
  readonly dotId = input.required<number>();
  readonly soLuongThayDoi = output<number>();

  private readonly api = inject(QuyenDocDuyetService);
  private readonly viecCho = inject(ViecChoXuLyService, { optional: true });
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly ds = signal<BanCuoiChoTiepNhanItem[]>([]);
  protected readonly dang = signal<number | null>(null);
  protected readonly lyDo = signal('');
  protected readonly canNhacLyDo = signal(false);

  constructor() {
    effect(() => {
      this.dotId();
      untracked(() => {
        this.tai();
      });
    });
  }

  protected xacNhan(b: BanCuoiChoTiepNhanItem, dongY: boolean): void {
    const nhanXet = this.lyDo().trim();
    if (!dongY && !nhanXet) {
      this.canNhacLyDo.set(true);
      this.message.warning('Yêu cầu nộp lại bản cuối phải có nhận xét.');
      return;
    }

    this.dang.set(b.phienBanId);
    this.api
      .quyenBanCuoiGvhd({ id: b.phienBanId, body: { dongY, nhanXet: dongY ? null : nhanXet } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dang.set(null);
          this.lyDo.set('');
          this.canNhacLyDo.set(false);
          this.message.success(
            dongY ? 'Đã xác nhận bản cuối.' : 'Đã yêu cầu sinh viên nộp lại bản cuối.',
          );
          this.tai();
          this.viecCho?.lamMoi();
        },
        error: (e: unknown) => {
          this.dang.set(null);
          this.message.error(thongBaoLoi(e));
        },
      });
  }

  private tai(): void {
    this.api
      .quyenBanCuoiChoGvhd({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => {
        this.ds.set(ds);
        this.soLuongThayDoi.emit(ds.length);
      });
  }
}
