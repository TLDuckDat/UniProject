import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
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
import type { LuotDayXetItem } from '../../api/models/luot-day-xet-item';
import type { XepLoaiTotNghiep } from '../../api/models/xep-loai-tot-nghiep';
import { XetTotNghiepService } from '../../api/services/xet-tot-nghiep.service';
import { Quyen } from '../../core/auth/quyen';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';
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
  readonly daDayXet: number;
}

/** Số liệu đầu trang: tổng, đủ điều kiện, có cảnh báo G03, có gợi ý hạ hạng G05, đã đẩy xét. */
export function tomTatDayXet(ds: readonly DuKienTotNghiepItem[]): TomTatDayXet {
  return {
    tong: ds.length,
    duDieuKien: ds.filter((m) => m.duDieuKienDayXet).length,
    coCanhBao: ds.filter((m) => m.canhBao.length > 0).length,
    goiYHaHang: ds.filter(coGoiYHaHang).length,
    daDayXet: ds.filter((m) => m.daDayXet).length,
  };
}

/** Mặc định chọn: SV đủ điều kiện và chưa đẩy xét lần nào. */
export function chonMacDinh(ds: readonly DuKienTotNghiepItem[]): number[] {
  return ds.filter((m) => m.duDieuKienDayXet && !m.daDayXet).map((m) => m.svTrongDotId);
}

/** Mã lỗi nghiệp vụ của phản hồi lỗi (ví dụ UPM_DAY_XET_DA_DAY), null nếu không có. */
export function maLoiNghiepVu(e: unknown): string | null {
  if (e instanceof HttpErrorResponse) {
    const body = e.error as { code?: string } | null;
    return body?.code ?? null;
  }
  return null;
}

/**
 * Xét tốt nghiệp (Phần 13.2, P2.1a): danh sách SV đạt ĐATN với G01/G02, cảnh báo G03, gợi ý G05.
 * Đẩy xét ghi một lượt (thời điểm, người đẩy, danh sách SV) và đánh dấu SV đã đẩy; đẩy lại SV đã đẩy cần xác nhận.
 * Đẩy xét không đổi trạng thái hồ sơ (quyết định BA).
 */
@Component({
  selector: 'app-xet-tot-nghiep-page',
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzTableModule,
    NzTagModule,
    CoQuyenDirective,
    HuongDanNoteComponent,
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

    <app-huong-dan-note muc="xet-tot-nghiep" />

    <nz-alert
      nzType="info"
      nzShowIcon
      nzMessage="Đẩy xét không đổi trạng thái hồ sơ"
      nzDescription="Mỗi lần đẩy xét được ghi lại thành một lượt (thời điểm, người đẩy, danh sách SV). SV đã đẩy được đánh dấu; đẩy lại cần xác nhận. Xếp loại và gợi ý hạ hạng chỉ là gợi ý."
    />

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (canXacNhanDayLai()) {
      <nz-alert
        nzType="warning"
        nzShowIcon
        nzMessage="Có SV đã đẩy xét trước đó"
        nzDescription="Xác nhận để ghi lượt đẩy mới cho các SV đã chọn. Lượt cũ vẫn được giữ."
      >
        <div nz-alert-action class="hang-nut">
          <button
            nz-button
            nzType="primary"
            nzDanger
            [nzLoading]="dangDay()"
            (click)="dayXetXacNhan()"
          >
            Xác nhận đẩy lại và ghi lượt
          </button>
          <button nz-button (click)="huyXacNhan()">Hủy</button>
        </div>
      </nz-alert>
    }

    <div class="thanh">
      <span>
        Tổng: {{ tk().tong }} · Đủ điều kiện: {{ tk().duDieuKien }} · Đã đẩy xét:
        {{ tk().daDayXet }} · Có cảnh báo G03: {{ tk().coCanhBao }} · Gợi ý hạ hạng G05:
        {{ tk().goiYHaHang }}
      </span>
      <div class="hang-nut">
        <button
          *coQuyen="quyen.DotQuanLy"
          nz-button
          nzType="primary"
          [nzLoading]="dangDay()"
          [disabled]="soChon() === 0"
          (click)="dayXet()"
        >
          Đẩy xét {{ soChon() }} SV đã chọn
        </button>
        <button
          *coQuyen="quyen.DotQuanLy"
          nz-button
          [nzLoading]="dangXuat()"
          (click)="xuatKhongGhi()"
        >
          Xuất Excel (không ghi lượt)
        </button>
      </div>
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
              <th>Chọn</th>
              <th>MSSV</th>
              <th>Họ và tên</th>
              <th>GPA</th>
              <th>Điều kiện</th>
              <th>Đã đẩy xét</th>
              <th>Xếp loại (GPA)</th>
              <th>Gợi ý xếp loại</th>
              <th>Lý do / cảnh báo</th>
            </tr>
          </thead>
          <tbody>
            @for (m of ds(); track m.svTrongDotId) {
              <tr>
                <td>
                  <input
                    type="checkbox"
                    aria-label="Chọn đẩy xét"
                    [checked]="daChon(m.svTrongDotId)"
                    [disabled]="!m.duDieuKienDayXet"
                    (change)="doiChon(m.svTrongDotId, $any($event.target).checked)"
                  />
                </td>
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
                <td>
                  @if (m.daDayXet) {
                    <nz-tag nzColor="blue"
                      >Đã đẩy {{ m.ngayDayXetGanNhat | date: 'dd/MM/yyyy HH:mm' }}</nz-tag
                    >
                  } @else {
                    <span class="phu">Chưa đẩy</span>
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

    <h2>Các lượt đẩy xét</h2>
    @if (luot().length === 0) {
      <p class="phu">Chưa có lượt đẩy xét nào.</p>
    } @else {
      <nz-table [nzShowPagination]="false" nzSize="small">
        <thead>
          <tr>
            <th>Thời điểm</th>
            <th>Người đẩy</th>
            <th>Số SV</th>
            <th></th>
          </tr>
        </thead>
        <tbody>
          @for (l of luot(); track l.id) {
            <tr>
              <td>{{ l.thoiDiem | date: 'dd/MM/yyyy HH:mm' }}</td>
              <td>{{ l.nguoiDay }}</td>
              <td>{{ l.soSinhVien }}</td>
              <td>
                <button
                  nz-button
                  nzSize="small"
                  [nzLoading]="dangTaiLuot() === l.id"
                  (click)="taiLuot(l)"
                >
                  Tải Excel
                </button>
              </td>
            </tr>
          }
        </tbody>
      </nz-table>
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
    .hang-nut {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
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
  readonly luot = signal<LuotDayXetItem[]>([]);
  readonly chonIds = signal<ReadonlySet<number>>(new Set());
  readonly dangTai = signal(false);
  readonly dangDay = signal(false);
  readonly dangXuat = signal(false);
  readonly dangTaiLuot = signal<number | null>(null);
  readonly loi = signal<string | null>(null);
  /** Có SV đã đẩy trước đó: chờ người dùng xác nhận đẩy lại. */
  readonly canXacNhanDayLai = signal(false);
  readonly tk = computed(() => tomTatDayXet(this.ds()));
  readonly soChon = computed(() => this.chonIds().size);

  ngOnInit(): void {
    this.tai();
    this.taiDanhSachLuot();
  }

  daChon(svId: number): boolean {
    return this.chonIds().has(svId);
  }

  doiChon(svId: number, chon: boolean): void {
    const moi = new Set(this.chonIds());
    if (chon) moi.add(svId);
    else moi.delete(svId);
    this.chonIds.set(moi);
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
          this.chonIds.set(new Set(chonMacDinh(ds)));
          this.dangTai.set(false);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangTai.set(false);
        },
      });
  }

  taiDanhSachLuot(): void {
    this.api
      .xetTotNghiepDanhSachLuot({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => this.luot.set([...ds]),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  /** Đẩy xét các SV đã chọn. SV đã đẩy trước đó → hỏi xác nhận đẩy lại thay vì ghi lượt ngay. */
  dayXet(): void {
    this.dayXetVoi(false);
  }

  dayXetXacNhan(): void {
    this.dayXetVoi(true);
  }

  huyXacNhan(): void {
    this.canXacNhanDayLai.set(false);
    this.loi.set(null);
  }

  private dayXetVoi(xacNhanDayLai: boolean): void {
    const ids = [...this.chonIds()];
    if (ids.length === 0) return;
    this.loi.set(null);
    this.dangDay.set(true);
    this.api
      .xetTotNghiepDayXet({ dotId: this.id(), body: { svTrongDotIds: ids, xacNhanDayLai } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (luotMoi) => {
          this.canXacNhanDayLai.set(false);
          this.dangDay.set(false);
          this.taiLuot(luotMoi);
          this.tai();
          this.taiDanhSachLuot();
        },
        error: (e: unknown) => {
          this.dangDay.set(false);
          this.loi.set(thongBaoLoi(e));
          this.canXacNhanDayLai.set(maLoiNghiepVu(e) === 'UPM_DAY_XET_DA_DAY');
        },
      });
  }

  /** Xuất danh sách đủ điều kiện không ghi lượt (giữ để đối chiếu). */
  xuatKhongGhi(): void {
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

  /** Tải Excel của một lượt đẩy xét. */
  taiLuot(l: LuotDayXetItem): void {
    this.dangTaiLuot.set(l.id);
    this.excelApi
      .taiLuot(this.id(), l.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => {
          luuTepVeMay(tep);
          this.dangTaiLuot.set(null);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangTaiLuot.set(null);
        },
      });
  }
}
