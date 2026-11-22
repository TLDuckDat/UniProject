import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzTableModule } from 'ng-zorro-antd/table';

import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

/**
 * GVHD xác nhận bản cuối (13.1): danh sách bản cuối chờ GVHD trong đợt (chỉ hồ sơ GV hướng dẫn);
 * «Đồng ý» hoặc «Yêu cầu nộp lại» (bắt buộc có nhận xét).
 */
@Component({
  selector: 'app-ban-cuoi-gvhd',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FormsModule, NzButtonModule, NzInputModule, NzTableModule],
  template: `
    <h4>Bản cuối chờ xác nhận (GVHD)</h4>
    <nz-table nzSize="small" [nzData]="ds()" [nzShowPagination]="false">
      <thead>
        <tr>
          <th>MSSV</th>
          <th>Họ tên</th>
          <th>Ngày nộp</th>
          <th>Xác nhận</th>
        </tr>
      </thead>
      <tbody>
        @for (b of ds(); track b.phienBanId) {
          <tr>
            <td>{{ b.maSV }}</td>
            <td>{{ b.hoTen }}</td>
            <td>{{ b.ngayNop | date: 'dd/MM/yyyy HH:mm' }}</td>
            <td>
              <button
                nz-button
                nzType="primary"
                nzSize="small"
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
    <label class="nhan-xet">
      Nhận xét (bắt buộc khi yêu cầu nộp lại)
      <textarea
        nz-input
        rows="2"
        maxlength="1000"
        [ngModel]="lyDo()"
        (ngModelChange)="lyDo.set($event)"
      ></textarea>
    </label>
  `,
  styles: `
    .nhan-xet {
      display: block;
      margin-top: 8px;
    }
    h4 {
      margin: 16px 0 8px;
    }
  `,
})
export class BanCuoiGvhdComponent {
  readonly dotId = input.required<number>();

  private readonly api = inject(QuyenDocDuyetService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly ds = signal<BanCuoiChoTiepNhanItem[]>([]);
  protected readonly dang = signal<number | null>(null);
  protected readonly lyDo = signal('');

  constructor() {
    // Đổi đợt (dotId) thì tải lại dữ liệu của đợt mới.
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
          this.message.success(
            dongY ? 'Đã xác nhận bản cuối.' : 'Đã yêu cầu sinh viên nộp lại bản cuối.',
          );
          this.tai();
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
      .subscribe((ds) => this.ds.set(ds));
  }
}
