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
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzPaginationModule } from 'ng-zorro-antd/pagination';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { HoSoLiemChinhItem } from '../../api/models/ho-so-liem-chinh-item';
import type { TrangThaiLiemChinh } from '../../api/models/trang-thai-liem-chinh';
import { LiemChinhService } from '../../api/services/liem-chinh.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { tenTrangThaiLiemChinh } from './quan-ly-pdt.helpers';

const CO_TRANG = 20;

/** Danh sách hồ sơ liêm chính trong phạm vi cơ sở của PĐT, lọc theo trạng thái, phân trang. */
@Component({
  selector: 'app-liem-chinh-danh-sach-page',
  imports: [
    DatePipe,
    FormsModule,
    RouterLink,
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
      <nz-breadcrumb-item>Hồ sơ liêm chính</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Hồ sơ liêm chính</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <div class="loc">
      <nz-select
        [ngModel]="trangThai()"
        (ngModelChange)="doiTrangThai($event)"
        nzPlaceHolder="Tất cả trạng thái"
        nzAllowClear
        style="min-width: 220px"
      >
        <nz-option nzValue="DangXuLy" nzLabel="Đang xử lý"></nz-option>
        <nz-option nzValue="DaKetLuan" nzLabel="Đã kết luận"></nz-option>
      </nz-select>
    </div>

    @if (!dangTai() && ds().length === 0) {
      <p>Chưa có hồ sơ liêm chính nào.</p>
    } @else {
      <nz-table [nzShowPagination]="false" [nzLoading]="dangTai()" nzSize="small">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ và tên</th>
            <th>Trạng thái</th>
            <th>Ngày mở</th>
            <th>Lý do mở</th>
            <th>Hậu kiểm</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          @for (hs of ds(); track hs.id) {
            <tr>
              <td>{{ hs.maSV }}</td>
              <td>{{ hs.hoTen }}</td>
              <td>
                <nz-tag [nzColor]="hs.trangThai === 'DangXuLy' ? 'processing' : 'default'">
                  {{ tenTrangThai(hs.trangThai) }}
                </nz-tag>
              </td>
              <td>{{ hs.ngayMo | date: 'dd/MM/yyyy' }}</td>
              <td>{{ hs.lyDoMo }}</td>
              <td>{{ hs.hauKiemSauTotNghiep ? 'Có' : '—' }}</td>
              <td><a [routerLink]="['/quan-ly-pdt/liem-chinh', hs.id]">Xem</a></td>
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
export class LiemChinhDanhSachPage implements OnInit {
  private readonly api = inject(LiemChinhService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tenTrangThai = tenTrangThaiLiemChinh;
  readonly coTrang = CO_TRANG;

  readonly ds = signal<HoSoLiemChinhItem[]>([]);
  readonly tong = signal(0);
  readonly trang = signal(1);
  readonly trangThai = signal<TrangThaiLiemChinh | null>(null);
  readonly dangTai = signal(false);
  readonly loi = signal<string | null>(null);

  ngOnInit(): void {
    this.tai();
  }

  doiTrangThai(tt: TrangThaiLiemChinh | null): void {
    this.trangThai.set(tt);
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
      .liemChinhDanhSach({
        trangThai: this.trangThai() ?? undefined,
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
