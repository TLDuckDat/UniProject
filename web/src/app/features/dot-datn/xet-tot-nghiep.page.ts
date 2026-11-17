import { DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  numberAttribute,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { DuKienTotNghiepItem } from '../../api/models/du-kien-tot-nghiep-item';
import type { XepLoaiTotNghiep } from '../../api/models/xep-loai-tot-nghiep';
import { XetTotNghiepService } from '../../api/services/xet-tot-nghiep.service';
import { Quyen } from '../../core/auth/quyen';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { luuTepVeMay } from './bang-diem-excel.service';
import { thongBaoLoi } from './hoi-dong.page';
import { XetTotNghiepExcelService } from './xet-tot-nghiep-excel.service';

const TEN_XEP_LOAI: Record<XepLoaiTotNghiep, string> = {
  XuatSac: 'Xuất sắc',
  Gioi: 'Giỏi',
  Kha: 'Khá',
  TrungBinh: 'Trung bình',
};

/** Tên xếp loại hiển thị tiếng Việt. */
export function tenXepLoai(xepLoai: XepLoaiTotNghiep): string {
  return TEN_XEP_LOAI[xepLoai];
}

/** Gợi ý G05 khác xếp loại theo GPA: chỉ hạ hạng (Xuất sắc → Giỏi, Giỏi → Khá). */
export function coGoiYHaHang(m: DuKienTotNghiepItem): boolean {
  return m.xepLoaiGoiY !== m.xepLoai;
}

export interface TomTatDayXet {
  readonly tong: number;
  readonly duDieuKien: number;
  readonly coCanhBao: number;
  readonly goiYHaHang: number;
}

/** Số liệu đầu trang: tổng, đủ điều kiện, có cảnh báo G03, có gợi ý hạ hạng G05. */
export function tomTatDayXet(ds: readonly DuKienTotNghiepItem[]): TomTatDayXet {
  return {
    tong: ds.length,
    duDieuKien: ds.filter((m) => m.duDieuKienDayXet).length,
    coCanhBao: ds.filter((m) => m.canhBao.length > 0).length,
    goiYHaHang: ds.filter(coGoiYHaHang).length,
  };
}

/**
 * Xét tốt nghiệp (Phần 13.2): danh sách SV đã đạt ĐATN với điều kiện G01/G02, cảnh báo G03 và gợi ý G05.
 * Nút "Đẩy xét" chỉ xuất danh sách Excel; hệ thống không đổi trạng thái hồ sơ (quyết định tạm, xem PROGRESS.md).
 */
@Component({
  selector: 'app-xet-tot-nghiep-page',
  imports: [
    DecimalPipe,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzTableModule,
    NzTagModule,
    CoQuyenDirective,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Xét tốt nghiệp</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Xét tốt nghiệp</h1>

    <nz-alert
      nzType="info"
      nzShowIcon
      nzMessage="Quyết định tạm – chờ BA xác nhận"
      nzDescription="Đặc tả chưa mô tả thao tác đẩy sang bước xét tốt nghiệp. Nút «Đẩy xét» chỉ xuất danh sách (Excel) để Phòng ĐT chuyển đi; hệ thống KHÔNG đổi trạng thái hồ sơ. Xếp loại và gợi ý hạ hạng chỉ là gợi ý."
    />

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <div class="thanh">
      <span>
        Tổng: {{ tk().tong }} · Đủ điều kiện: {{ tk().duDieuKien }} · Có cảnh báo G03:
        {{ tk().coCanhBao }} · Gợi ý hạ hạng G05: {{ tk().goiYHaHang }}
      </span>
      <button
        *coQuyen="quyen.DotQuanLy"
        nz-button
        nzType="primary"
        [nzLoading]="dangXuat()"
        (click)="dayXet()"
      >
        Đẩy xét (xuất Excel)
      </button>
    </div>

    @if (!dangTai() && ds().length === 0) {
      <p class="phu">Chưa có sinh viên đã đạt ĐATN trong đợt này.</p>
    } @else {
      <div class="bang-cuon">
        <nz-table
          [nzShowPagination]="false"
          [nzFrontPagination]="false"
          [nzLoading]="dangTai()"
          nzSize="small"
        >
          <thead>
            <tr>
              <th>MSSV</th>
              <th>Họ và tên</th>
              <th>GPA</th>
              <th>Điều kiện</th>
              <th>Xếp loại (GPA)</th>
              <th>Gợi ý xếp loại</th>
              <th>Lý do / cảnh báo</th>
            </tr>
          </thead>
          <tbody>
            @for (m of ds(); track m.svTrongDotId) {
              <tr>
                <td>{{ m.maSV }}</td>
                <td>{{ m.hoTen }}</td>
                <td>{{ m.gpa | number: '1.2-2' }}</td>
                <td>
                  @if (m.duDieuKienDayXet) {
                    <nz-tag nzColor="success">Đủ điều kiện</nz-tag>
                  } @else {
                    <nz-tag nzColor="error">Chưa đủ</nz-tag>
                  }
                </td>
                <td>{{ tenXepLoai(m.xepLoai) }}</td>
                <td>
                  @if (coGoiYHaHang(m)) {
                    <nz-tag nzColor="warning">{{ tenXepLoai(m.xepLoaiGoiY) }}</nz-tag>
                    @for (cc of m.canCuGoiY; track cc) {
                      <div class="phu">{{ cc }}</div>
                    }
                  } @else {
                    <span class="phu">Không</span>
                  }
                </td>
                <td>
                  @for (ly of m.lyDo; track ly) {
                    <div>{{ ly }}</div>
                  }
                  @for (cb of m.canhBao; track cb) {
                    <div class="canh-bao">{{ cb }}</div>
                  }
                </td>
              </tr>
            }
          </tbody>
        </nz-table>
      </div>
    }
  `,
  styles: `
    .thanh {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
      align-items: center;
      justify-content: space-between;
      margin: 12px 0;
    }
    .bang-cuon {
      overflow-x: auto;
    }
    .phu {
      color: rgba(0, 0, 0, 0.55);
      font-size: 12px;
    }
    .canh-bao {
      color: #d46b08;
    }
  `,
})
export class XetTotNghiepPage implements OnInit {
  private readonly api = inject(XetTotNghiepService);
  private readonly excelApi = inject(XetTotNghiepExcelService);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<number, unknown>({ transform: numberAttribute });
  protected readonly quyen = Quyen;
  protected readonly tenXepLoai = tenXepLoai;
  protected readonly coGoiYHaHang = coGoiYHaHang;

  readonly ds = signal<DuKienTotNghiepItem[]>([]);
  readonly dangTai = signal(false);
  readonly dangXuat = signal(false);
  readonly loi = signal<string | null>(null);
  readonly tk = computed(() => tomTatDayXet(this.ds()));

  ngOnInit(): void {
    this.tai();
  }

  tai(): void {
    this.dangTai.set(true);
    this.loi.set(null);
    this.api
      .xetTotNghiepDanhSach({ dotId: this.id() })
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

  /** Đẩy xét: tải danh sách .xlsx. Server kiểm phạm vi; không đổi trạng thái hồ sơ. */
  dayXet(): void {
    this.loi.set(null);
    this.dangXuat.set(true);
    this.excelApi
      .taiDanhSachDayXet(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => {
          luuTepVeMay(tep);
          this.dangXuat.set(false);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangXuat.set(false);
        },
      });
  }
}
