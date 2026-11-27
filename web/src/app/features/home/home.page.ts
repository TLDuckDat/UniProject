import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { PingResponse } from '../../api/models';
import { SystemService } from '../../api/services';
import { AuthService } from '../../core/auth/auth.service';
import { taoMenu } from '../../core/layout/menu';

type PingState = { status: 'loading' } | { status: 'ok'; data: PingResponse } | { status: 'error' };

/**
 * Trang chủ: lời chào theo người dùng và vai trò, lối tắt tới các khu chức năng (lấy từ menu đã lọc theo quyền – đúng cả khi
 * Quản trị đang đóng vai), và một dòng trạng thái máy chủ (GET /api/v1/ping).
 */
@Component({
  selector: 'app-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, RouterLink, NzButtonModule, NzIconModule, NzTagModule],
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  private readonly system = inject(SystemService);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  private readonly reloadCount = signal(0);

  protected readonly ten = computed(() => {
    const nd = this.auth.nguoiDung();
    return nd?.hoTen || nd?.tenDangNhap || '';
  });

  protected readonly vaiTro = computed(() => [
    ...new Set((this.auth.nguoiDung()?.vaiTro ?? []).map((v) => v.tenVaiTro)),
  ]);

  /** Lối tắt = các mục menu (trừ Trang chủ) của route layout, lọc theo quyền hiện tại. */
  protected readonly loiTat = computed(() => {
    this.auth.quyen();
    this.auth.nguoiDung();
    const layout = this.router.config.find((r) => r.path === '' && r.children?.length);
    return taoMenu(
      layout?.children,
      (...q) => this.auth.coQuyen(...q),
      (...v) => this.auth.coVaiTro(...v),
    ).filter((m) => m.duongDan !== '/');
  });

  /** Trạng thái gọi GET /api/v1/ping; gọi lại mỗi khi `reloadCount` thay đổi. */
  protected readonly ping = toSignal(
    toObservable(this.reloadCount).pipe(
      switchMap(() =>
        this.system.ping().pipe(
          map((data): PingState => ({ status: 'ok', data })),
          // Interceptor đã hiển thị nz-message; ở đây chỉ chuyển sang trạng thái lỗi.
          catchError(() => of<PingState>({ status: 'error' })),
          startWith<PingState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as PingState },
  );

  protected reload(): void {
    this.reloadCount.update((n) => n + 1);
  }
}
