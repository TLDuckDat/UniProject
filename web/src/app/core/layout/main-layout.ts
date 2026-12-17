import { HttpContext } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { NzAvatarModule } from 'ng-zorro-antd/avatar';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDropDownModule } from 'ng-zorro-antd/dropdown';
import { NzLayoutModule } from 'ng-zorro-antd/layout';
import { NzMenuModule } from 'ng-zorro-antd/menu';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { NzTooltipModule } from 'ng-zorro-antd/tooltip';
import { filter } from 'rxjs';

import { CoSoResponse } from '../../api/models';
import type { ChuyenVaiTroUngVienItem } from '../../api/models/chuyen-vai-tro-ung-vien-item';
import { ChuyenVaiTroService } from '../../api/services/chuyen-vai-tro.service';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { AuthService } from '../auth/auth.service';
import { Quyen } from '../auth/quyen';
import { SKIP_ERROR_MESSAGE } from '../http/problem-details.interceptor';
import { DoiVaiDialog } from './doi-vai-dialog';
import { DotLamViecService } from './dot-lam-viec.service';
import { taoMenu } from './menu';
import { ViecChoXuLyService } from './viec-cho-xu-ly.service';

const MOBILE_BREAKPOINT_PX = 992;

/** Tên ngắn hiển thị của cơ sở. */
export function tenNganCoSo(coSo: CoSoResponse | null): string {
  if (!coSo) {
    return '';
  }
  return coSo.tenCoSo || coSo.maCoSo;
}

@Component({
  selector: 'app-main-layout',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    RouterOutlet,
    RouterLink,
    NzAvatarModule,
    NzButtonModule,
    NzDropDownModule,
    NzLayoutModule,
    NzMenuModule,
    NzSelectModule,
    NzTagModule,
    NzTooltipModule,
    DoiVaiDialog,
    SvgIconComponent,
  ],
  host: {
    '(document:keydown)': 'phimTat($event)',
    '(window:resize)': 'capNhatManHinhNho()',
  },
  templateUrl: './main-layout.html',
  styleUrl: './main-layout.scss',
})
export class MainLayout {
  protected readonly auth = inject(AuthService);
  protected readonly dotLamViec = inject(DotLamViecService);
  protected readonly viecCho = inject(ViecChoXuLyService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly message = inject(NzMessageService);
  private readonly chuyenVaiTroApi = inject(ChuyenVaiTroService);
  private readonly routeChildren = inject(ActivatedRoute).routeConfig?.children;

  protected readonly laManHinhNho = signal(
    typeof window !== 'undefined' ? window.innerWidth < MOBILE_BREAKPOINT_PX : false,
  );
  protected readonly thuGon = signal(
    typeof window !== 'undefined' ? window.innerWidth < MOBILE_BREAKPOINT_PX : false,
  );
  protected readonly tenNganCoSo = tenNganCoSo;

  /** Menu tính lại khi quyền người dùng thay đổi (signal). */
  protected readonly menu = computed(() => {
    this.auth.quyen();
    this.auth.nguoiDung();
    return taoMenu(
      this.routeChildren,
      (...q) => this.auth.coQuyen(...q),
      (...v) => this.auth.coVaiTro(...v),
    );
  });

  /** Tên vai trò (không trùng) của tài khoản đang dùng – hiện trên banner đóng vai & hộp user. */
  protected readonly vaiTroHienThi = computed(() =>
    [...new Set((this.auth.nguoiDung()?.vaiTro ?? []).map((v) => v.tenVaiTro))].join(', '),
  );

  /** Hộp «Đổi vai» đang mở. */
  protected readonly moDoiVai = signal(false);
  /** Máy chủ bật chuyển vai trò (QuanTri:ChoPhepChuyenVaiTro) – hỏi một lần khi người dùng có quyền. */
  private readonly doiVaiDuocBat = signal(false);
  private daHoiDoiVai = false;
  /** Nút «Đổi vai» + Ctrl+K: Quản trị (khi chức năng bật) hoặc đang đóng vai. */
  protected readonly coDoiVai = computed(
    () =>
      this.auth.dongVai() !== null ||
      (this.doiVaiDuocBat() && this.auth.coQuyen(Quyen.HeThongChuyenVaiTro)),
  );

  constructor() {
    effect(() => {
      if (this.daHoiDoiVai || !this.auth.coQuyen(Quyen.HeThongChuyenVaiTro)) return;
      this.daHoiDoiVai = true;
      untracked(() =>
        this.chuyenVaiTroApi
          .chuyenVaiTroTrangThai(undefined, new HttpContext().set(SKIP_ERROR_MESSAGE, true))
          .subscribe({ next: (bat) => this.doiVaiDuocBat.set(bat), error: () => undefined }),
      );
    });

    // Trên điện thoại / tablet: tự đóng ngăn menu khi người dùng chọn chuyển trang.
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => {
        if (this.laManHinhNho()) {
          this.thuGon.set(true);
        }
      });
  }

  protected capNhatManHinhNho(): void {
    if (typeof window === 'undefined') return;
    const nho = window.innerWidth < MOBILE_BREAKPOINT_PX;
    if (nho !== this.laManHinhNho()) {
      this.laManHinhNho.set(nho);
      this.thuGon.set(nho);
    }
  }

  protected dongMenuMobile(): void {
    if (this.laManHinhNho()) {
      this.thuGon.set(true);
    }
  }

  protected soBadge(duongDan: string): number {
    return this.viecCho.badgeMenu()[duongDan] ?? 0;
  }

  /** Ctrl+K (⌘K trên Mac) mở hộp «Đổi vai». */
  protected phimTat(e: KeyboardEvent): void {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k' && this.coDoiVai()) {
      e.preventDefault();
      this.moDoiVai.set(true);
    }
  }

  protected sauKhiDoiVai(u: ChuyenVaiTroUngVienItem): void {
    this.message.success(`Đang đóng vai ${u.hoTen ?? u.tenDangNhap}.`);
    this.taiLaiTrangHienTai();
  }

  /** Kết thúc đóng vai, trở lại phiên Quản trị – ở lại trang đang xem nếu Quản trị được vào. */
  protected quayVe(): void {
    this.auth.quayVeQuanTri().subscribe({
      next: () => {
        this.message.success('Đã quay về Quản trị.');
        this.taiLaiTrangHienTai();
      },
      error: () => this.auth.hetPhien(false),
    });
  }

  private taiLaiTrangHienTai(): void {
    const url = this.router.url;
    void this.router
      .navigateByUrl('/', { skipLocationChange: true })
      .then(() => this.router.navigateByUrl(url))
      .then(() => {
        if (this.router.url.startsWith('/403')) void this.router.navigateByUrl('/');
      });
  }

  protected readonly tenHienThi = computed(() => {
    const nd = this.auth.nguoiDung();
    return nd?.hoTen || nd?.tenDangNhap || '';
  });

  protected chonCoSo(id: number): void {
    this.auth.chonCoSo(id);
    const url = this.router.url;
    void this.router
      .navigateByUrl('/', { skipLocationChange: true })
      .then(() => this.router.navigateByUrl(url));
  }

  protected dangXuat(): void {
    this.auth.dangXuat().subscribe();
  }
}
