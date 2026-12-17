import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzPopconfirmModule } from 'ng-zorro-antd/popconfirm';
import { NzTableModule } from 'ng-zorro-antd/table';

import type { DonTuTongQuatItem } from '../../api/models/don-tu-tong-quat-item';
import { DonTuTongQuatService } from '../../api/services/don-tu-tong-quat.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { coQuaHan, ngayHomNay, tenLoaiDon } from './quan-ly-pdt.helpers';

/**
 * Hộp đơn chờ xử lý (Phần 13.4/13.8): Phòng ĐT đồng ý hoặc từ chối đơn thuộc khung đơn tổng quát.
 * Đồng ý đơn tạm dừng (C03) chuyển T05 ở máy trạng thái; từ chối bắt buộc lý do.
 */
@Component({
  selector: 'app-hop-don-cho-xu-ly-page',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzInputModule,
    NzPopconfirmModule,
    NzTableModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item>Quản lý PĐT</nz-breadcrumb-item>
      <nz-breadcrumb-item>Hộp đơn chờ xử lý</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Hộp đơn chờ xử lý</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (!dangTai() && ds().length === 0) {
      <p>Không có đơn nào đang chờ xử lý.</p>
    } @else {
      <nz-table [nzShowPagination]="false" [nzLoading]="dangTai()" nzSize="small">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ và tên</th>
            <th>Loại đơn</th>
            <th>Nội dung</th>
            <th>Ngày gửi</th>
            <th>Hạn xử lý</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (don of ds(); track don.id) {
            <tr>
              <td>{{ don.maSV }}</td>
              <td>{{ don.hoTen }}</td>
              <td>{{ tenLoaiDon(don.loaiDon) }}</td>
              <td>{{ don.noiDung }}</td>
              <td>{{ don.ngayGui | date: 'dd/MM/yyyy' }}</td>
              <td>
                {{ don.hanXuLy ?? '—' }}
                @if (coQuaHan(don.hanXuLy, homNay)) {
                  <span class="qua-han">(quá hạn)</span>
                }
              </td>
              <td>
                <button
                  nz-button
                  nzType="primary"
                  nzSize="small"
                  class="upm-btn-confirm"
                  nz-popconfirm
                  nzPopconfirmTitle="Đồng ý đơn này?"
                  [nzLoading]="dangXuLyId() === don.id"
                  (nzOnConfirm)="dongY(don)"
                >
                  Đồng ý
                </button>
                <button nz-button nzDanger nzSize="small" (click)="moTuChoi(don)">Từ chối</button>
              </td>
            </tr>
            @if (tuChoiId() === don.id) {
              <tr>
                <td colspan="7">
                  <form [formGroup]="formTuChoi" class="tu-choi" (ngSubmit)="xacNhanTuChoi(don)">
                    <textarea
                      nz-input
                      formControlName="lyDo"
                      rows="2"
                      placeholder="Lý do từ chối (bắt buộc)"
                    ></textarea>
                    @if (formTuChoi.controls.lyDo.touched && formTuChoi.controls.lyDo.invalid) {
                      <div class="loi-truong">Từ chối đơn phải ghi lý do.</div>
                    }
                    <div class="hang-nut">
                      <button nz-button nzType="primary" nzDanger type="submit">
                        Xác nhận từ chối
                      </button>
                      <button nz-button type="button" (click)="huyTuChoi()">Hủy</button>
                    </div>
                  </form>
                </td>
              </tr>
            }
          }
        </tbody>
      </nz-table>
    }
  `,
  styles: `
    .qua-han {
      color: #cf1322;
      font-size: 12px;
    }
    .tu-choi {
      display: grid;
      gap: 8px;
      max-width: 560px;
    }
    .loi-truong {
      color: #cf1322;
      font-size: 12px;
    }
    .hang-nut {
      display: flex;
      gap: 8px;
    }
  `,
})
export class HopDonChoXuLyPage implements OnInit {
  private readonly api = inject(DonTuTongQuatService);
  private readonly viecCho = inject(ViecChoXuLyService, { optional: true });
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tenLoaiDon = tenLoaiDon;
  protected readonly coQuaHan = coQuaHan;
  readonly homNay = ngayHomNay();

  readonly ds = signal<DonTuTongQuatItem[]>([]);
  readonly dangTai = signal(false);
  readonly dangXuLyId = signal<number | null>(null);
  readonly tuChoiId = signal<number | null>(null);
  readonly loi = signal<string | null>(null);

  readonly formTuChoi = new FormGroup({
    lyDo: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(1000)],
    }),
  });

  ngOnInit(): void {
    this.tai();
  }

  tai(): void {
    this.dangTai.set(true);
    this.loi.set(null);
    this.api
      .donTuTongQuatChoXuLy()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.ds.set([...ds]);
          this.dangTai.set(false);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangTai.set(false);
        },
      });
  }

  dongY(don: DonTuTongQuatItem): void {
    this.loi.set(null);
    this.dangXuLyId.set(don.id);
    this.api
      .donTuTongQuatXuLy({ id: don.id, body: { dongY: true, lyDo: null } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangXuLyId.set(null);
          this.tai();
          this.viecCho?.lamMoi();
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangXuLyId.set(null);
        },
      });
  }

  moTuChoi(don: DonTuTongQuatItem): void {
    this.tuChoiId.set(don.id);
    this.formTuChoi.reset({ lyDo: '' });
  }

  huyTuChoi(): void {
    this.tuChoiId.set(null);
  }

  xacNhanTuChoi(don: DonTuTongQuatItem): void {
    if (this.formTuChoi.invalid) {
      this.formTuChoi.markAllAsTouched();
      return;
    }
    this.loi.set(null);
    this.dangXuLyId.set(don.id);
    const lyDo = this.formTuChoi.getRawValue().lyDo.trim();
    this.api
      .donTuTongQuatXuLy({ id: don.id, body: { dongY: false, lyDo } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangXuLyId.set(null);
          this.tuChoiId.set(null);
          this.tai();
          this.viecCho?.lamMoi();
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangXuLyId.set(null);
        },
      });
  }
}
