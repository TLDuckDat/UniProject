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
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzStatisticModule } from 'ng-zorro-antd/statistic';

import type { ThongKeDotItem } from '../../api/models/thong-ke-dot-item';
import { ThongKeService } from '../../api/services/thong-ke.service';
import { thongBaoLoi } from './hoi-dong.page';
import {
  chiSoTongQuan,
  optionPhanBoDiem,
  optionTheoCoSo,
  optionTheoTrangThai,
} from './thong-ke-dot.options';

echarts.use([BarChart, PieChart, GridComponent, LegendComponent, TooltipComponent, CanvasRenderer]);

/**
 * Thống kê đợt (Phần 14.2): số liệu tổng hợp từ máy chủ (GROUP BY phía SQL, theo phạm vi quyền).
 * Biểu đồ dựng bằng hàm thuần ở thong-ke-dot.options.ts để kiểm thử được không cần DOM.
 */
@Component({
  selector: 'app-thong-ke-dot-page',
  imports: [
    NgxEchartsDirective,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzCardModule,
    NzStatisticModule,
  ],
  providers: [provideEchartsCore({ echarts })],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Thống kê</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Thống kê đợt</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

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
        <nz-card nzTitle="Theo cơ sở">
          <div echarts [options]="optCoSo()" class="bieu-do"></div>
        </nz-card>
      </div>
    } @else if (!loi()) {
      <p>Đang tải số liệu…</p>
    }
  `,
  styles: `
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
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  readonly tk = signal<ThongKeDotItem | null>(null);
  readonly loi = signal<string | null>(null);

  readonly chiSo = computed(() => {
    const t = this.tk();
    return t ? chiSoTongQuan(t) : { tong: 0, dat: 0, hoanOrLamLai: 0, khongDuDieuKien: 0 };
  });
  readonly optTrangThai = computed(() => optionTheoTrangThai(this.tk()?.theoTrangThai ?? []));
  readonly optDiem = computed(() => optionPhanBoDiem(this.tk()?.phanBoDiemChu ?? []));
  readonly optCoSo = computed(() => optionTheoCoSo(this.tk()?.theoCoSo ?? []));

  ngOnInit(): void {
    this.api
      .thongKeDot({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (t) => this.tk.set(t),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }
}
