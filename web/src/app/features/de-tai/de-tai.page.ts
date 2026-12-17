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
import { TabBmComponent, PhanMucBm } from './tab-bm.component';
import { BoLocDeTaiGv, TabGvComponent } from './tab-gv.component';
import { TabSvComponent } from './tab-sv.component';

type MaTabDeTai = 'gv' | 'sv' | 'bm';

/**
 * UC-2 · Đề tài & phân công.
 * Đồng bộ với Đợt làm việc toàn cục, hiển thị huy hiệu đếm việc chờ xác nhận trên từng Tab,
 * và hỗ trợ điều hướng sâu (`?tab=gv|sv|bm&loc=...&phan=...`) từ Trang chủ.
 */
@Component({
  selector: 'app-de-tai-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzAlertModule,
    NzSelectModule,
    NzTabsModule,
    TabGvComponent,
    TabSvComponent,
    TabBmComponent,
  ],
  template: `
    <section class="page-head">
      <div>
        <h2>Đề tài &amp; phân công</h2>
        <p>
          Đề xuất đề tài, đăng ký nguyện vọng, xác nhận hướng dẫn và phân công giảng viên cho từng
          sinh viên.
        </p>
      </div>
      @if (dots().length > 1) {
        <div class="chon-dot">
          <nz-select
            class="chon"
            nzSize="small"
            [ngModel]="dotId()"
            (ngModelChange)="chonDot($event)"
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
        @if (laGv()) {
          <nz-tab [nzTitle]="tieuDeGv">
            <ng-template #tieuDeGv>
              <span class="upm-tab-label">
                <span>Đề tài của tôi</span>
                @if (soViecGv() > 0) {
                  <span
                    class="upm-tab-badge"
                    aria-hidden="true"
                    [title]="soViecGv() + ' mục chờ giảng viên xác nhận'"
                  >
                    {{ soViecGv() }}
                  </span>
                }
              </span>
            </ng-template>
            <app-tab-gv [dotId]="id" [locMacDinh]="locGv()" />
          </nz-tab>
        }
        @if (laSv()) {
          <nz-tab nzTitle="Đề tài & nguyện vọng">
            <app-tab-sv [dotId]="id" />
          </nz-tab>
        }
        @if (laBm()) {
          <nz-tab [nzTitle]="tieuDeBm">
            <ng-template #tieuDeBm>
              <span class="upm-tab-label">
                <span>Duyệt &amp; phân công (Bộ môn)</span>
                @if (soViecBm() > 0) {
                  <span
                    class="upm-tab-badge"
                    aria-hidden="true"
                    [title]="soViecBm() + ' mục chờ Bộ môn xử lý'"
                  >
                    {{ soViecBm() }}
                  </span>
                }
              </span>
            </ng-template>
            <app-tab-bm [dotId]="id" [phanMacDinh]="phanBm()" />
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
export class DeTaiPage implements OnInit {
  protected readonly dotLamViec = inject(DotLamViecService);
  private readonly viecCho = inject(ViecChoXuLyService);
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly dots = computed(() => this.dotLamViec.dots());
  protected readonly dotId = computed(() => this.dotLamViec.dotId());

  protected readonly laGv = computed(() => this.auth.nguoiDung()?.giangVienId != null);
  protected readonly laSv = computed(() => this.auth.nguoiDung()?.sinhVienId != null);
  protected readonly laBm = computed(() => this.auth.coQuyen(Quyen.PhanCongQuanLy));

  protected readonly soViecGv = computed(
    () => this.viecCho.gvSvDeXuatCho() + this.viecCho.gvSvDangKyCho(),
  );
  protected readonly soViecBm = computed(
    () =>
      this.viecCho.bmDeTaiChoDuyet() +
      this.viecCho.bmChuaCoGvhd() +
      this.viecCho.bmDonDieuChinhCho(),
  );

  protected readonly tabYeuCau = signal<MaTabDeTai | null>(null);
  protected readonly daChonThuCong = signal(false);
  protected readonly locGv = signal<BoLocDeTaiGv | null>(null);
  protected readonly phanBm = signal<PhanMucBm | null>(null);

  protected readonly danhSachTab = computed<MaTabDeTai[]>(() => {
    const ds: MaTabDeTai[] = [];
    if (this.laGv()) ds.push('gv');
    if (this.laSv()) ds.push('sv');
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
    // Nếu người dùng kiêm Trưởng BM + GV và chưa chọn tab thủ công: ưu tiên mở tab đang có việc chờ xác nhận.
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
      // Đảm bảo danh sách đợt được tải khi vào trang trực tiếp.
      untracked(() => this.dotLamViec.damBaoTai());
    });
  }

  ngOnInit(): void {
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const qDot = params.get('dotId');
      this.dotLamViec.damBaoTai(qDot ? Number(qDot) : undefined);

      const tab = params.get('tab') as MaTabDeTai | null;
      if (tab === 'gv' || tab === 'sv' || tab === 'bm') {
        this.tabYeuCau.set(tab);
      }

      const loc = params.get('loc') as BoLocDeTaiGv | null;
      if (loc) this.locGv.set(loc);

      const phan = params.get('phan') as PhanMucBm | null;
      if (phan) this.phanBm.set(phan);
    });
  }

  protected chonDot(id: number): void {
    this.dotLamViec.chonDot(id);
  }

  protected doiTab(index: number): void {
    const ma = this.danhSachTab()[index];
    if (ma) {
      this.daChonThuCong.set(true);
      this.tabYeuCau.set(ma);
    }
  }
}
