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
import { FormsModule } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzPaginationModule } from 'ng-zorro-antd/pagination';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { LoaiQuyetDinh } from '../../api/models/loai-quyet-dinh';
import type { QuyetDinhItem } from '../../api/models/quyet-dinh-item';
import { QuyetDinhService } from '../../api/services/quyet-dinh.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { tenLoaiQuyetDinh } from './quan-ly-pdt.helpers';

const CO_TRANG = 20;
const LOAI: LoaiQuyetDinh[] = ['GiaoDATN', 'DieuChinh', 'ThanhLapHD', 'SuaDiem', 'Khac'];

/** Quản lý tập trung quyết định (Phần 13.5): danh sách theo loại trong phạm vi cơ sở. Tạo mới và gắn scan làm ở bước sau. */
@Component({
  selector: 'app-quyet-dinh-danh-sach-page',
  imports: [
    DatePipe,
    FormsModule,
    NzAlertModule,
    NzBreadCrumbModule,
    NzPaginationModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item>Quản lý PĐT</nz-breadcrumb-item>
      <nz-breadcrumb-item>Quyết định</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Quyết định</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <div class="loc">
      <nz-select
        [ngModel]="loai()"
        (ngModelChange)="doiLoai($event)"
        nzPlaceHolder="Tất cả loại"
        nzAllowClear
        style="min-width: 220px"
      >
        @for (l of loaiChon; track l) {
          <nz-option [nzValue]="l" [nzLabel]="tenLoai(l)"></nz-option>
        }
      </nz-select>
    </div>

    @if (!dangTai() && ds().length === 0) {
      <p>Chưa có quyết định nào.</p>
    } @else {
      <nz-table [nzShowPagination]="false" [nzLoading]="dangTai()" nzSize="small">
        <thead>
          <tr>
            <th>Số quyết định</th>
            <th>Loại</th>
            <th>Ngày ký</th>
            <th>Người ký</th>
            <th>Đối tượng</th>
            <th>Trạng thái</th>
            <th>Bản scan</th>
          </tr>
        </thead>
        <tbody>
          @for (qd of ds(); track qd.id) {
            <tr>
              <td>{{ qd.soQuyetDinh }}</td>
              <td>{{ tenLoai(qd.loaiQD) }}</td>
              <td>{{ qd.ngayKy | date: 'dd/MM/yyyy' }}</td>
              <td>{{ qd.nguoiKy ?? '—' }}</td>
              <td>{{ qd.soDoiTuong }}</td>
              <td>
                @if (qd.trangThai === 'BanHanh') {
                  <nz-tag nzColor="gold">Ban hành (đã khóa)</nz-tag>
                } @else {
                  <nz-tag>Nháp</nz-tag>
                }
              </td>
              <td>{{ qd.fileScanId ? 'Có' : '—' }}</td>
            </tr>
          }
        </tbody>
      </nz-table>

      <nz-pagination
        class="phan-trang"
        [nzPageIndex]="trang()"
        [nzPageSize]="coTrang"
        [nzTotal]="tong()"
        (nzPageIndexChange)="chuyenTrang($event)"
      />
    }
  `,
  styles: `
    .loc {
      margin: 12px 0;
    }
    .phan-trang {
      margin-top: 12px;
      text-align: right;
    }
  `,
})
export class QuyetDinhDanhSachPage implements OnInit {
  private readonly api = inject(QuyetDinhService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loaiChon = LOAI;
  protected readonly tenLoai = tenLoaiQuyetDinh;
  readonly coTrang = CO_TRANG;

  readonly ds = signal<QuyetDinhItem[]>([]);
  readonly tong = signal(0);
  readonly trang = signal(1);
  readonly loai = signal<LoaiQuyetDinh | null>(null);
  readonly dangTai = signal(false);
  readonly loi = signal<string | null>(null);

  ngOnInit(): void {
    this.tai();
  }

  doiLoai(loai: LoaiQuyetDinh | null): void {
    this.loai.set(loai);
    this.trang.set(1);
    this.tai();
  }

  chuyenTrang(trang: number): void {
    this.trang.set(trang);
    this.tai();
  }

  tai(): void {
    this.dangTai.set(true);
    this.loi.set(null);
    this.api
      .quyetDinhDanhSach({
        loai: this.loai() ?? undefined,
        page: this.trang(),
        pageSize: this.coTrang,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.ds.set([...kq.items]);
          this.tong.set(kq.total);
          this.dangTai.set(false);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangTai.set(false);
        },
      });
  }
}
