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
import { TabBmQuyenComponent } from './tab-bm-quyen.component';
import { TabGvQuyenComponent } from './tab-gv-quyen.component';
import { TabSvQuyenComponent } from './tab-sv-quyen.component';

type MaTabQuyen = 'sv' | 'gv' | 'bm';

/** UC-3b · Nộp quyển, ý kiến GVHD, đọc duyệt GVĐD, xác nhận bản cuối & xử lý GVĐD trễ hạn. */
@Component({
  selector: 'app-quyen-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzAlertModule,
    NzSelectModule,
    NzTabsModule,
    TabSvQuyenComponent,
    TabGvQuyenComponent,
    TabBmQuyenComponent,
  ],
  template: `
    <section class="page-head">
      <div>
        <h2>Nộp &amp; đọc quyển</h2>
        <p>
          Nộp quyển, ghi ý kiến hướng dẫn, đọc duyệt phản biện và xác nhận bản cuối. Quá hạn đọc
          được Bộ môn xử lý.
        </p>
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
          <nz-tab nzTitle="Quyển của tôi">
            <app-tab-sv-quyen [dotId]="id" />
          </nz-tab>
        }
        @if (laGv()) {
          <nz-tab [nzTitle]="tieuDeGv">
            <ng-template #tieuDeGv>
              <span class="upm-tab-label">
                <span>Hướng dẫn &amp; đọc duyệt</span>
                @if (soViecGv() > 0) {
                  <span
                    class="upm-tab-badge"
                    aria-hidden="true"
                    [title]="soViecGv() + ' quyển / bản cuối chờ xử lý'"
                  >
                    {{ soViecGv() }}
                  </span>
                }
              </span>
            </ng-template>
            <app-tab-gv-quyen [dotId]="id" />
          </nz-tab>
        }
        @if (laBm()) {
          <nz-tab [nzTitle]="tieuDeBm">
            <ng-template #tieuDeBm>
              <span class="upm-tab-label">
                <span>Bộ môn – GVĐD trễ hạn</span>
                @if (soViecBm() > 0) {
                  <span
                    class="upm-tab-badge"
                    aria-hidden="true"
                    [title]="soViecBm() + ' GVĐD trễ hạn đọc quyển'"
                  >
                    {{ soViecBm() }}
                  </span>
                }
              </span>
            </ng-template>
            <app-tab-bm-quyen [dotId]="id" />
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
export class QuyenPage implements OnInit {
  protected readonly dotLamViec = inject(DotLamViecService);
  private readonly viecCho = inject(ViecChoXuLyService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly dots = computed(() => this.dotLamViec.dots());
  protected readonly dotId = computed(() => this.dotLamViec.dotId());
  protected readonly laSv = computed(() => this.auth.nguoiDung()?.sinhVienId != null);
  protected readonly laGv = computed(() => this.auth.nguoiDung()?.giangVienId != null);
  protected readonly laBm = computed(() => this.auth.coQuyen(Quyen.PhanCongQuanLy));

  protected readonly soViecGv = computed(
    () => this.viecCho.gvQuyenCanDoc().length + this.viecCho.gvBanCuoiCho().length,
  );
  protected readonly soViecBm = computed(() => this.viecCho.bmGvddTreHan().length);

  protected readonly tabYeuCau = signal<MaTabQuyen | null>(null);
  protected readonly daChonThuCong = signal(false);

  protected readonly danhSachTab = computed<MaTabQuyen[]>(() => {
    const ds: MaTabQuyen[] = [];
    if (this.laSv()) ds.push('sv');
    if (this.laGv()) ds.push('gv');
    if (this.laBm()) ds.push('bm');
    return ds;
  });

  protected readonly tabIndex = computed(() => {
    const ds = this.danhSachTab();
    const yeuCau = this.tabYeuCau();
    if (yeuCau) {
      const idx = ds.indexOf(yeuCau);
      if (idx >= 0) return idx;
    }
    if (
      !this.daChonThuCong() &&
      ds.includes('bm') &&
      this.soViecGv() === 0 &&
      this.soViecBm() > 0
    ) {
      return ds.indexOf('bm');
    }
    return 0;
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

      const tab = params.get('tab') as MaTabQuyen | null;
      if (tab === 'sv' || tab === 'gv' || tab === 'bm') {
        this.tabYeuCau.set(tab);
      }
    });
  }

  protected doiTab(index: number): void {
    const ma = this.danhSachTab()[index];
    if (ma) {
      this.daChonThuCong.set(true);
      this.tabYeuCau.set(ma);
    }
  }
}
