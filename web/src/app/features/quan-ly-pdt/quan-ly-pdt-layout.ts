import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

/**
 * Thanh điều hướng dạng Tab chuẩn UTC2 cho khu Quản lý PĐT (`/quan-ly-pdt`):
 * giúp người dùng chuyển nhanh giữa Hộp đơn chờ xử lý, Hồ sơ liêm chính và Quyết định.
 */
@Component({
  selector: 'app-quan-ly-pdt-layout',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav class="upm-subtabs" aria-label="Quản lý Phòng Đào tạo">
      <a class="upm-subtab" routerLink="/quan-ly-pdt/hop-don" routerLinkActive="is-active"
        >Hộp đơn chờ xử lý</a
      >
      <a class="upm-subtab" routerLink="/quan-ly-pdt/liem-chinh" routerLinkActive="is-active"
        >Hồ sơ liêm chính</a
      >
      <a class="upm-subtab" routerLink="/quan-ly-pdt/quyet-dinh" routerLinkActive="is-active"
        >Quyết định</a
      >
    </nav>
    <router-outlet />
  `,
})
export class QuanLyPdtLayout {}
