import {
  ChangeDetectionStrategy,
  OnInit,
  Component,
  DestroyRef,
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
import { NzDescriptionsModule } from 'ng-zorro-antd/descriptions';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzProgressModule } from 'ng-zorro-antd/progress';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTabsModule } from 'ng-zorro-antd/tabs';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, of, Subscription, switchMap, takeWhile, timer } from 'rxjs';

import type { XetBaoVeHoSoItem } from '../../api/models/xet-bao-ve-ho-so-item';
import type { XetBaoVeJobItem } from '../../api/models/xet-bao-ve-job-item';
import type { XetBaoVeLoiItem } from '../../api/models/xet-bao-ve-loi-item';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { XetBaoVeService } from '../../api/services/xet-bao-ve.service';
import {
  BangServerComponent,
  CotBang,
  ThaoTacBang,
} from '../../shared/components/bang-server/bang-server.component';
import {
  jobDangChay,
  nhanTrangThaiJob,
} from '../../shared/components/snapshot-xet-giao/xet-giao-nhan';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';

export type KhoaK = 'k1' | 'k2' | 'k3' | 'k4' | 'k5' | 'k6';
export type NhomKetQua = 'DUOC_BAO_VE' | 'HOAN_BAO_VE' | 'PHAI_LAM_LAI';

/** Nhãn K1–K6 theo đặc tả xét bảo vệ. */
export const NHAN_K: { key: KhoaK; label: string }[] = [
  { key: 'k1', label: 'K1 · Kỷ luật' },
  { key: 'k2', label: 'K2 · GVHD đồng ý' },
  { key: 'k3', label: 'K3 · GVĐD đọc duyệt' },
  { key: 'k4', label: 'K4 · Đủ tín chỉ' },
  { key: 'k5', label: 'K5 · GPA đạt ngưỡng' },
  { key: 'k6', label: 'K6 · Đủ điều kiện TTTN' },
];

/** GPA hiển thị 2 chữ số, dấu phẩy (CLAUDE.md §5.1). */
export function formatGpa(v: number | null | undefined): string {
  return v === null || v === undefined ? '—' : v.toFixed(2).replace('.', ',');
}

/** Gom hồ sơ theo kết luận xét bảo vệ; hồ sơ chưa xét không thuộc nhóm nào. */
export function gomTheoKetLuan(ds: XetBaoVeHoSoItem[]): Record<NhomKetQua, XetBaoVeHoSoItem[]> {
  const nhom: Record<NhomKetQua, XetBaoVeHoSoItem[]> = {
    DUOC_BAO_VE: [],
    HOAN_BAO_VE: [],
    PHAI_LAM_LAI: [],
  };
  for (const h of ds) {
    if (
      h.ketLuan === 'DUOC_BAO_VE' ||
      h.ketLuan === 'HOAN_BAO_VE' ||
      h.ketLuan === 'PHAI_LAM_LAI'
    ) {
      nhom[h.ketLuan].push(h);
    }
  }
  return nhom;
}

const COT: CotBang[] = [
  { key: 'maSV', label: 'MSSV' },
  { key: 'hoTen', label: 'Họ tên' },
  { key: 'canhBao', label: 'Cảnh báo GPA' },
  { key: 'hanHoan', label: 'Hạn hoãn' },
];

const THAO_TAC: ThaoTacBang[] = [{ ma: 'chiTiet', nhan: 'Chi tiết' }];

const PAGE_SIZE = 20;

/**
 * Xét điều kiện bảo vệ của đợt (Phòng ĐT): chạy job, theo dõi tiến độ, xem kết quả theo 3 nhóm và K1–K6 từng SV.
 */
@Component({
  selector: 'app-xet-bao-ve-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    CoQuyenDirective,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzDescriptionsModule,
    NzDrawerModule,
    NzProgressModule,
    NzTableModule,
    NzTabsModule,
    NzTagModule,
    BangServerComponent,
    HuongDanNoteComponent,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Xét bảo vệ</nz-breadcrumb-item>
    </nz-breadcrumb>

    <section class="head">
      <h1>Xét điều kiện bảo vệ</h1>
      <button
        *coQuyen="'XetDieuKien.Chay'"
        nz-button
        nzType="primary"
        [disabled]="dangChay()"
        (click)="chayXet()"
      >
        Chạy xét bảo vệ
      </button>
    </section>

    <app-huong-dan-note muc="xet-bao-ve" />

    @if (job(); as j) {
      <div class="job" role="status" aria-live="polite">
        <span
          >Lượt xét gần nhất: <strong>{{ trangThaiJob(j.trangThai) }}</strong> – {{ j.daXuLy }}/{{
            j.tongSo
          }}
          hồ sơ</span
        >
        <nz-progress
          [nzPercent]="tienDo()"
          [nzStatus]="j.trangThai === 'Failed' ? 'exception' : 'normal'"
        />
      </div>
    }

    @if (loiLuot().length > 0) {
      <nz-alert
        nzType="warning"
        nzShowIcon
        [nzMessage]="'Có ' + loiLuot().length + ' hồ sơ lỗi trong lượt chạy'"
      />
      <nz-table class="loi" nzSize="small" [nzData]="loiLuot()" [nzShowPagination]="false">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Lỗi</th>
          </tr>
        </thead>
        <tbody>
          @for (e of loiLuot(); track e.svTrongDotId) {
            <tr>
              <td>{{ e.maSV }}</td>
              <td>{{ e.message }}</td>
            </tr>
          }
        </tbody>
      </nz-table>
    }

    <nz-tabs [nzSelectedIndex]="tabIndex()" (nzSelectedIndexChange)="tabIndex.set($event)">
      <nz-tab [nzTitle]="tieuDe('DUOC_BAO_VE', 'Được bảo vệ')">
        <app-bang-server
          [columns]="cot"
          [rows]="rowsCua('DUOC_BAO_VE')"
          [total]="tongCua('DUOC_BAO_VE')"
          [page]="trang()"
          [pageSize]="pageSize"
          [coSua]="false"
          [coXoa]="false"
          [thaoTacKhac]="thaoTac"
          (truyVan)="trang.set($event.page)"
          (chonThaoTac)="moChiTiet($event.row)"
        />
      </nz-tab>
      <nz-tab [nzTitle]="tieuDe('HOAN_BAO_VE', 'Hoãn')">
        <app-bang-server
          [columns]="cot"
          [rows]="rowsCua('HOAN_BAO_VE')"
          [total]="tongCua('HOAN_BAO_VE')"
          [page]="trang()"
          [pageSize]="pageSize"
          [coSua]="false"
          [coXoa]="false"
          [thaoTacKhac]="thaoTac"
          (truyVan)="trang.set($event.page)"
          (chonThaoTac)="moChiTiet($event.row)"
        />
      </nz-tab>
      <nz-tab [nzTitle]="tieuDe('PHAI_LAM_LAI', 'Phải làm lại')">
        <app-bang-server
          [columns]="cot"
          [rows]="rowsCua('PHAI_LAM_LAI')"
          [total]="tongCua('PHAI_LAM_LAI')"
          [page]="trang()"
          [pageSize]="pageSize"
          [coSua]="false"
          [coXoa]="false"
          [thaoTacKhac]="thaoTac"
          (truyVan)="trang.set($event.page)"
          (chonThaoTac)="moChiTiet($event.row)"
        />
      </nz-tab>
    </nz-tabs>

    <nz-drawer
      [nzVisible]="chon() !== null"
      [nzTitle]="'Chi tiết xét bảo vệ' + (chon() ? ' – ' + chon()?.maSV : '')"
      [nzWidth]="560"
      (nzOnClose)="chon.set(null)"
    >
      <ng-container *nzDrawerContent>
        @if (chon(); as h) {
          <nz-descriptions nzBordered nzSize="small" [nzColumn]="1">
            <nz-descriptions-item nzTitle="Kết luận">{{ h.ketLuan ?? '—' }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Lý do">{{ h.lyDo ?? '—' }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Mã ngoại lệ">{{
              h.maNgoaiLe ?? '—'
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="TC chưa tích lũy">{{
              h.tcChuaTichLuy ?? '—'
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="GPA tính lại">{{
              formatGpa(h.gpaTinhLai)
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="GPA tích lũy (đang dùng cho K5)">{{
              formatGpa(h.gpaTichLuy)
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="GPA chính thức">{{
              formatGpa(h.gpaChinhThuc)
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Cảnh báo lệch GPA">
              @if (h.canhBaoGpa) {
                <nz-tag nzColor="orange">{{ h.canhBaoGpa }}</nz-tag>
              } @else {
                —
              }
            </nz-descriptions-item>
            <nz-descriptions-item nzTitle="Hạn hoãn">{{
              h.ngayHanHoanBaoVe ?? '—'
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Thời điểm xét">{{
              h.thoiDiemXet ?? '—'
            }}</nz-descriptions-item>
          </nz-descriptions>

          <h3>K1–K6</h3>
          <ul class="kl">
            @for (k of nhanK; track k.key) {
              <li>
                <nz-tag [nzColor]="colorK(h[k.key])">{{ textK(h[k.key]) }}</nz-tag>
                {{ k.label }}
              </li>
            }
          </ul>
        }
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .head {
        display: flex;
        justify-content: space-between;
        align-items: center;
        margin: 12px 0;
      }
      .job {
        margin: 12px 0;
        max-width: 560px;
      }
      .loi {
        margin: 12px 0;
      }
      .kl {
        list-style: none;
        padding: 0;
      }
      .kl li {
        margin-bottom: 6px;
      }
    `,
  ],
})
export class XetBaoVePage implements OnInit {
  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  private readonly dotApi = inject(DotDatnService);
  private readonly xetApi = inject(XetBaoVeService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private theoDoi?: Subscription;

  protected readonly cot = COT;
  protected readonly thaoTac = THAO_TAC;
  protected readonly pageSize = PAGE_SIZE;
  protected readonly nhanK = NHAN_K;
  protected readonly trangThaiJob = nhanTrangThaiJob;
  protected readonly formatGpa = formatGpa;

  readonly job = signal<XetBaoVeJobItem | null>(null);
  readonly hoSo = signal<XetBaoVeHoSoItem[]>([]);
  readonly chon = signal<XetBaoVeHoSoItem | null>(null);
  readonly tabIndex = signal(0);
  readonly trang = signal(1);

  readonly dangChay = computed(() => jobDangChay(this.job()?.trangThai));
  readonly tienDo = computed(() => {
    const j = this.job();
    if (!j || j.tongSo === 0) return 0;
    return Math.round((j.daXuLy / j.tongSo) * 100);
  });
  readonly loiLuot = computed<XetBaoVeLoiItem[]>(() => this.job()?.loi ?? []);
  private readonly nhom = computed(() => gomTheoKetLuan(this.hoSo()));

  ngOnInit(): void {
    this.taiLai();
  }

  tieuDe(nhom: NhomKetQua, nhan: string): string {
    return `${nhan} (${this.nhom()[nhom].length})`;
  }

  rowsCua(nhom: NhomKetQua): Record<string, unknown>[] {
    const ds = this.nhom()[nhom];
    return ds.slice((this.trang() - 1) * PAGE_SIZE, this.trang() * PAGE_SIZE).map((h) => ({
      id: h.svTrongDotId,
      maSV: h.maSV,
      hoTen: h.hoTen,
      canhBao: h.canhBaoGpa ?? '',
      hanHoan: h.ngayHanHoanBaoVe ?? '',
    }));
  }

  tongCua(nhom: NhomKetQua): number {
    return this.nhom()[nhom].length;
  }

  moChiTiet(row: Record<string, unknown>): void {
    this.chon.set(this.hoSo().find((h) => h.svTrongDotId === row['id']) ?? null);
  }

  textK(v: boolean | null | undefined): string {
    return v === true ? 'Đạt' : v === false ? 'Không đạt' : 'Chưa xét';
  }

  colorK(v: boolean | null | undefined): string {
    return v === true ? 'green' : v === false ? 'red' : 'default';
  }

  chayXet(): void {
    this.dotApi
      .dotDatnXetBaoVe({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((j) => {
        this.job.set(j);
        this.theoDoiJob(j.jobId);
      });
  }

  private taiLai(): void {
    this.xetApi
      .xetBaoVeHoSoDanhSach({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.hoSo.set(ds));
    this.dotApi
      .dotDatnXetBaoVeGanNhat({ id: this.id() })
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((j) => {
        if (!j) return;
        this.job.set(j);
        if (jobDangChay(j.trangThai)) this.theoDoiJob(j.jobId);
      });
  }

  /** Poll tiến độ mỗi giây tới khi job kết thúc, rồi tải lại kết quả. */
  private theoDoiJob(jobId: string): void {
    this.theoDoi?.unsubscribe();
    this.theoDoi = timer(1000, 1000)
      .pipe(
        switchMap(() => this.dotApi.dotDatnTienDoXetBaoVe({ id: this.id(), jobId })),
        takeWhile((j) => jobDangChay(j.trangThai), true),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (j) => this.job.set(j),
        complete: () => {
          this.message.info('Đã xét xong. Kết quả đã được cập nhật.');
          this.trang.set(1);
          this.taiLai();
        },
      });
  }
}
