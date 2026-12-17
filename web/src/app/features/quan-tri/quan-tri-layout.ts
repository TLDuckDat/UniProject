import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { Quyen } from '../../core/auth/quyen';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';

@Component({
  selector: 'app-quan-tri-layout',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, CoQuyenDirective],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav class="upm-subtabs" aria-label="Quản trị">
      <a
        class="upm-subtab"
        routerLink="/quan-tri"
        routerLinkActive="is-active"
        [routerLinkActiveOptions]="{ exact: true }"
        >Danh mục</a
      >
      <a class="upm-subtab" routerLink="/quan-tri/rule-set" routerLinkActive="is-active"
        >RuleSet &amp; tham số</a
      >
      <a class="upm-subtab" routerLink="/quan-tri/import" routerLinkActive="is-active"
        >Import đồng bộ</a
      >
      <a class="upm-subtab" routerLink="/quan-tri/tai-khoan" routerLinkActive="is-active"
        >Tài khoản</a
      >
      <a class="upm-subtab" routerLink="/quan-tri/phong-bao-ve" routerLinkActive="is-active"
        >Phòng bảo vệ</a
      >
      <a
        *coQuyen="quyen.HeThongChuyenVaiTro"
        class="upm-subtab"
        routerLink="/quan-tri/chuyen-vai-tro"
        routerLinkActive="is-active"
        >Chuyển vai trò</a
      >
    </nav>
    <router-outlet />
  `,
})
export class QuanTriLayout {
  protected readonly quyen = Quyen;
}
