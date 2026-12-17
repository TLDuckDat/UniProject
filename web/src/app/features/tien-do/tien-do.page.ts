import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTabsModule } from 'ng-zorro-antd/tabs';

import { AuthService } from '../../core/auth/auth.service';
import { Quyen } from '../../core/auth/quyen';
import { DotLamViecService } from '../../core/layout/dot-lam-viec.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import { TabBmTienDoComponent } from './tab-bm-tien-do.component';
import { TabGvTienDoComponent } from './tab-gv-tien-do.component';
import { TabMocTienDoComponent } from './tab-moc-tien-do.component';
import { TabSvTienDoComponent } from './tab-sv-tien-do.component';

type MaTabTienDo = 'sv' | 'gv' | 'moc' | 'bm';

/** UC-3a · Tiến độ 3 mốc: đồng bộ Đợt làm việc toàn cục, hiển thị badge việc chờ trên Tab và hỗ trợ deep-link `?tab=`. */
@Component({
  selector: 'app-tien-do-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzAlertModule,
    NzSelectModule,
    NzTabsModule,
    TabSvTienDoComponent,
    TabGvTienDoComponent,
    TabBmTienDoComponent,
    TabMocTienDoComponent,
  ],
  template: `
    <section class="page-head">
      <div>
        <h2>Tiến độ ĐATN (3 mốc)</h2>
        <p>Mốc tuần 3–4 (đề cương), tuần 8–9 (60–70%), tuần 12–13 (duyệt 100% và nộp quyển).</p>
      </div>
      @if (dots().length > 1) {
        <div class="chon-dot">
          <nz-select
            class="chon"
            nzSize="small"
            [ngModel]="dotId()"
            (ngModelChange)="dotLamViec.chonDot($event)"
            aria-label="Chọn đợt"
          >
            @for (d of dots(); track d.id) {
              <nz-option [nzValue]="d.id" [nzLabel]="d.maDot + ' – ' + d.tenDot" />
            }
          </nz-select>
        </div>
      }
    </section>

    @if (dots().length === 0 && !dotLamViec.dangTai()) {
      <nz-alert nzType="info" nzShowIcon nzMessage="Chưa có đợt ĐATN nào cho tài khoản này." />
    } @else if (dotId(); as id) {
      <nz-tabs
        [nzSelectedIndex]="tabIndex()"
        (nzSelectedIndexChange)="doiTab($event)"
        [nzAnimated]="false"
      >
        @if (laSv()) {
          <nz-tab nzTitle="Tiến độ của tôi">
            <app-tab-sv-tien-do [dotId]="id" />
          </nz-tab>
        }
        @if (laGv()) {
          <nz-tab [nzTitle]="tieuDeGv">
            <ng-template #tieuDeGv>
              <span class="upm-tab-label">
                <span>Hướng dẫn – nhận xét</span>
                @if (viecCho.gvTienDoCanXuLy() > 0) {
                  <span
                    class="upm-tab-badge"
                    aria-hidden="true"
                    [title]="viecCho.gvTienDoCanXuLy() + ' sinh viên cần lập phiếu hoặc có đơn chờ'"
                  >
                    {{ viecCho.gvTienDoCanXuLy() }}
                  </span>
                }
              </span>
            </ng-template>
            <app-tab-gv-tien-do [dotId]="id" />
          </nz-tab>
        }
        @if (laPhongDaoTao() || laBm()) {
          <nz-tab nzTitle="Mốc tiến độ">
            <app-tab-moc-tien-do
              [dotId]="id"
              [laPhongDaoTao]="laPhongDaoTao()"
              [laTruongBoMon]="laBm()"
            />
          </nz-tab>
        }
        @if (laBm()) {
          <nz-tab nzTitle="Bộ môn – theo dõi">
            <app-tab-bm-tien-do [dotId]="id" />
          </nz-tab>
        }
      </nz-tabs>
    }
  `,
  styles: `
    .chon-dot {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .chon-dot-nhan {
      font-size: 13px;
      font-weight: 600;
      color: var(--upm-muted);
    }
    .chon {
      min-width: 340px;
      max-width: 100%;
    }
    @media (max-width: 640px) {
      .chon {
        min-width: 240px;
      }
    }
  `,
})
export class TienDoPage implements OnInit {
  protected readonly dotLamViec = inject(DotLamViecService);
  protected readonly viecCho = inject(ViecChoXuLyService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly dots = computed(() => this.dotLamViec.dots());
  protected readonly dotId = computed(() => this.dotLamViec.dotId());
  protected readonly laSv = computed(() => this.auth.nguoiDung()?.sinhVienId != null);
  protected readonly laGv = computed(() => this.auth.nguoiDung()?.giangVienId != null);
  protected readonly laBm = computed(() => this.auth.coQuyen(Quyen.PhanCongQuanLy));
  protected readonly laPhongDaoTao = computed(() => this.auth.coQuyen(Quyen.DotQuanLy));

  protected readonly tabYeuCau = signal<MaTabTienDo | null>(null);

  protected readonly danhSachTab = computed<MaTabTienDo[]>(() => {
    const ds: MaTabTienDo[] = [];
    if (this.laSv()) ds.push('sv');
    if (this.laGv()) ds.push('gv');
    if (this.laPhongDaoTao() || this.laBm()) ds.push('moc');
    if (this.laBm()) ds.push('bm');
    return ds;
  });

  protected readonly tabIndex = computed(() => {
    const yeuCau = this.tabYeuCau();
    if (!yeuCau) return 0;
    const idx = this.danhSachTab().indexOf(yeuCau);
    return idx >= 0 ? idx : 0;
  });

  constructor() {
    effect(() => {
      untracked(() => this.dotLamViec.damBaoTai());
    });
  }

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const qDot = params.get('dotId');
      this.dotLamViec.damBaoTai(qDot ? Number(qDot) : undefined);

      const tab = params.get('tab') as MaTabTienDo | null;
      if (tab === 'sv' || tab === 'gv' || tab === 'moc' || tab === 'bm') {
        this.tabYeuCau.set(tab);
      }
    });
  }

  protected doiTab(index: number): void {
    const ma = this.danhSachTab()[index];
    if (ma) this.tabYeuCau.set(ma);
  }
}
