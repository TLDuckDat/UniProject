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
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzPopconfirmModule } from 'ng-zorro-antd/popconfirm';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

/**
 * Hàng đợi tiếp nhận bản cuối vào lưu trữ thư viện (Phần 13.8).
 * Chỉ hiện bản cuối chưa lưu trữ; nút tiếp nhận khóa khi GVHD chưa đồng ý cho bản cuối.
 */
@Component({
  selector: 'app-thu-vien-hang-doi-page',
  imports: [
    DatePipe,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzPopconfirmModule,
    NzTableModule,
    NzTagModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item>Thư viện</nz-breadcrumb-item>
      <nz-breadcrumb-item>Tiếp nhận bản cuối</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Hàng đợi tiếp nhận bản cuối</h1>
    <p class="ghi-chu">
      Bản cuối đã nộp, chưa lưu trữ. Chỉ tiếp nhận khi GVHD đã đồng ý cho bản cuối.
    </p>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (!dangTai() && ds().length === 0) {
      <p>Không có bản cuối nào chờ tiếp nhận.</p>
    } @else {
      <nz-table [nzShowPagination]="false" [nzLoading]="dangTai()" nzSize="small">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ và tên</th>
            <th>Đợt</th>
            <th>Ngày nộp</th>
            <th>GVHD xác nhận</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (r of ds(); track r.phienBanId) {
            <tr>
              <td>{{ r.maSV }}</td>
              <td>{{ r.hoTen }}</td>
              <td>{{ r.maDot }}</td>
              <td>{{ r.ngayNop | date: 'dd/MM/yyyy' }}</td>
              <td>
                @if (r.gvhdDongY) {
                  <nz-tag nzColor="green">
                    Đã đồng ý{{
                      r.ngayGvhdXacNhan ? ' ' + (r.ngayGvhdXacNhan | date: 'dd/MM/yyyy') : ''
                    }}
                  </nz-tag>
                } @else {
                  <nz-tag nzColor="orange">GVHD chưa đồng ý</nz-tag>
                }
              </td>
              <td>
                <button
                  nz-button
                  nzType="primary"
                  nzSize="small"
                  class="upm-btn-confirm"
                  [disabled]="!r.gvhdDongY || dangXuLyId() !== null"
                  [nzLoading]="dangXuLyId() === r.phienBanId"
                  nz-popconfirm
                  nzPopconfirmTitle="Tiếp nhận bản cuối này vào lưu trữ thư viện?"
                  (nzOnConfirm)="tiepNhan(r)"
                >
                  Tiếp nhận
                </button>
              </td>
            </tr>
          }
        </tbody>
      </nz-table>
    }
  `,
  styles: `
    .ghi-chu {
      color: rgba(0, 0, 0, 0.55);
      margin-bottom: 12px;
    }
  `,
})
export class ThuVienHangDoiPage implements OnInit {
  private readonly api = inject(QuyenDocDuyetService);
  private readonly viecCho = inject(ViecChoXuLyService, { optional: true });
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  readonly ds = signal<BanCuoiChoTiepNhanItem[]>([]);
  readonly dangTai = signal(false);
  readonly dangXuLyId = signal<number | null>(null);
  readonly loi = signal<string | null>(null);

  ngOnInit(): void {
    this.tai();
  }

  tai(): void {
    this.dangTai.set(true);
    this.loi.set(null);
    this.api
      .quyenBanCuoiChoTiepNhan()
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

  tiepNhan(r: BanCuoiChoTiepNhanItem): void {
    if (!r.gvhdDongY) {
      return;
    }
    this.loi.set(null);
    this.dangXuLyId.set(r.phienBanId);
    this.api
      .quyenBanCuoiTiepNhan({ id: r.phienBanId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangXuLyId.set(null);
          this.message.success('Đã tiếp nhận bản cuối vào lưu trữ thư viện.');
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
