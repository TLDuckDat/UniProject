import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';

import { Quyen } from '../../core/auth/quyen';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';

@Component({
  selector: 'app-quan-tri-layout',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    NzButtonModule,
    CoQuyenDirective,
    HuongDanNoteComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav aria-label="Quản trị">
      <a
        nz-button
        nzType="link"
        routerLink="/quan-tri"
        routerLinkActive="active"
        [routerLinkActiveOptions]="{ exact: true }"
        >Danh mục</a
      >
      <a nz-button nzType="link" routerLink="/quan-tri/rule-set" routerLinkActive="active"
        >RuleSet & tham số</a
      >
      <a nz-button nzType="link" routerLink="/quan-tri/import" routerLinkActive="active"
        >Import đồng bộ</a
      >
      <a nz-button nzType="link" routerLink="/quan-tri/tai-khoan" routerLinkActive="active"
        >Tài khoản</a
      >
      <a nz-button nzType="link" routerLink="/quan-tri/phong-bao-ve" routerLinkActive="active"
        >Phòng bảo vệ</a
      >
      <a
        *coQuyen="quyen.HeThongChuyenVaiTro"
        nz-button
        nzType="link"
        routerLink="/quan-tri/chuyen-vai-tro"
        routerLinkActive="active"
        >Chuyển vai trò</a
      >
    </nav>
    <app-huong-dan-note muc="quan-tri" />
    <router-outlet />
  `,
  styles: `
    nav {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
      border-bottom: 1px solid var(--upm-border);
      padding: 8px 20px;
      margin-bottom: 16px;
    }
    .active {
      font-weight: 600;
      color: var(--upm-sunset-strong);
      box-shadow: inset 0 -2px 0 var(--upm-sunset);
    }
  `,
})
export class QuanTriLayout {
  protected readonly quyen = Quyen;
}
