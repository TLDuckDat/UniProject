import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';

import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';

/**
 * Thanh điều hướng cho khu Quản lý PĐT (`/quan-ly-pdt`): giúp người dùng chuyển nhanh giữa
 * Hộp đơn chờ xử lý, Hồ sơ liêm chính và Quyết định mà không cần gõ URL thủ công.
 */
@Component({
  selector: 'app-quan-ly-pdt-layout',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, NzButtonModule, HuongDanNoteComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav aria-label="Quản lý Phòng Đào tạo">
      <a nz-button nzType="link" routerLink="/quan-ly-pdt/hop-don" routerLinkActive="active"
        >Hộp đơn chờ xử lý</a
      >
      <a nz-button nzType="link" routerLink="/quan-ly-pdt/liem-chinh" routerLinkActive="active"
        >Hồ sơ liêm chính</a
      >
      <a nz-button nzType="link" routerLink="/quan-ly-pdt/quyet-dinh" routerLinkActive="active"
        >Quyết định</a
      >
    </nav>
    <app-huong-dan-note muc="quan-ly-pdt" />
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
export class QuanLyPdtLayout {}
