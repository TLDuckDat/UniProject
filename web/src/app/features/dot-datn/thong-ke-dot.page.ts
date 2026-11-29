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
import * as echarts from 'echarts/core';
import { BarChart, PieChart } from 'echarts/charts';
import { GridComponent, LegendComponent, TooltipComponent } from 'echarts/components';
import { CanvasRenderer } from 'echarts/renderers';
import { NgxEchartsDirective, provideEchartsCore } from 'ngx-echarts';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzStatisticModule } from 'ng-zorro-antd/statistic';

import type { ThongKeDotItem } from '../../api/models/thong-ke-dot-item';
import { ThongKeService } from '../../api/services/thong-ke.service';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { BangDiemExcelService, luuTepVeMay } from './bang-diem-excel.service';
import { BaoCaoExcelService, LoaiBaoCao, NHAN_BAO_CAO } from './bao-cao-excel.service';
import { thongBaoLoi } from './hoi-dong.page';
import { chiSoTongQuan, optionPhanBoDiem, optionTheoTrangThai } from './thong-ke-dot.options';
import { XetTotNghiepExcelService } from './xet-tot-nghiep-excel.service';

echarts.use([BarChart, PieChart, GridComponent, LegendComponent, TooltipComponent, CanvasRenderer]);

/**
 * Thống kê & Xuất báo cáo đợt: số liệu tổng hợp từ máy chủ kèm trung tâm tải báo cáo Excel (.xlsx).
 */
@Component({
  selector: 'app-thong-ke-dot-page',
  imports: [
    NgxEchartsDirective,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzCardModule,
    NzStatisticModule,
    SvgIconComponent,
  ],
  providers: [provideEchartsCore({ echarts })],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Thống kê & Báo cáo</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Thống kê & Xuất báo cáo đợt</h1>

    @if (loi(); as l) {
      <nz-alert class="mb" nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <nz-card class="mb" nzTitle="Xuất báo cáo Excel (.xlsx)">
      <div class="ds-bao-cao">
        @for (b of baoCao; track b) {
          <button nz-button nzType="default" (click)="taiBaoCao(b)">
            <app-svg-icon name="tai-xuong" /> Báo cáo {{ nhanBaoCao[b] }}
          </button>
        }
        <button nz-button nzType="default" (click)="taiBangDiem()">
          <app-svg-icon name="tai-xuong" /> Bảng điểm toàn đợt
        </button>
        <button nz-button nzType="default" (click)="taiDsXetTotNghiep()">
          <app-svg-icon name="tai-xuong" /> Danh sách xét tốt nghiệp
        </button>
      </div>
    </nz-card>

    @if (tk(); as t) {
      <div class="kpi">
        <nz-card><nz-statistic [nzValue]="chiSo().tong" nzTitle="Tổng sinh viên" /></nz-card>
        <nz-card><nz-statistic [nzValue]="chiSo().dat" nzTitle="Đạt" /></nz-card>
        <nz-card
          ><nz-statistic [nzValue]="chiSo().hoanOrLamLai" nzTitle="Hoãn / làm lại"
        /></nz-card>
        <nz-card
          ><nz-statistic [nzValue]="chiSo().khongDuDieuKien" nzTitle="Không đủ điều kiện"
        /></nz-card>
      </div>

      <div class="bieu-do-hang">
        <nz-card nzTitle="Sinh viên theo trạng thái">
          <div echarts [options]="optTrangThai()" class="bieu-do"></div>
        </nz-card>
        <nz-card nzTitle="Phân bố điểm chữ">
          <div echarts [options]="optDiem()" class="bieu-do"></div>
        </nz-card>
      </div>
    } @else if (!loi()) {
      <p>Đang tải số liệu…</p>
    }
  `,
  styles: `
    .mb {
      margin-bottom: 16px;
    }
    .ds-bao-cao {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
    }
    .kpi {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
      gap: 12px;
      margin-bottom: 16px;
    }
    .bieu-do-hang {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));
      gap: 16px;
    }
    .bieu-do {
      width: 100%;
      height: 280px;
    }
  `,
})
export class ThongKeDotPage implements OnInit {
  private readonly api = inject(ThongKeService);
  private readonly baoCaoApi = inject(BaoCaoExcelService, { optional: true });
  private readonly bangDiemApi = inject(BangDiemExcelService, { optional: true });
  private readonly xetTotNghiepApi = inject(XetTotNghiepExcelService, { optional: true });
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  protected readonly baoCao: LoaiBaoCao[] = [
    'xet-giao',
    'phan-cong',
    'lich-bao-ve',
    'hoan-lam-lai',
  ];
  protected readonly nhanBaoCao = NHAN_BAO_CAO;
  readonly tk = signal<ThongKeDotItem | null>(null);
  readonly loi = signal<string | null>(null);

  readonly chiSo = computed(() => {
    const t = this.tk();
    return t ? chiSoTongQuan(t) : { tong: 0, dat: 0, hoanOrLamLai: 0, khongDuDieuKien: 0 };
  });
  readonly optTrangThai = computed(() => optionTheoTrangThai(this.tk()?.theoTrangThai ?? []));
  readonly optDiem = computed(() => optionPhanBoDiem(this.tk()?.phanBoDiemChu ?? []));

  ngOnInit(): void {
    this.api
      .thongKeDot({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (t) => this.tk.set(t),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  protected taiBaoCao(loai: LoaiBaoCao): void {
    if (!this.baoCaoApi) return;
    this.loi.set(null);
    this.baoCaoApi
      .taiBaoCao(this.id(), loai)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  protected taiBangDiem(): void {
    if (!this.bangDiemApi) return;
    this.loi.set(null);
    this.bangDiemApi
      .taiBangDiemDot(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  protected taiDsXetTotNghiep(): void {
    if (!this.xetTotNghiepApi) return;
    this.loi.set(null);
    this.xetTotNghiepApi
      .taiDanhSachDayXet(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }
}
