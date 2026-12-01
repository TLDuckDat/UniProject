import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { ResizeManagerService } from './shared/services/resize-manager.service';

/** Gốc ứng dụng: chỉ chứa router-outlet; khung trang (menu, header) nằm ở MainLayout. */
@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterOutlet],
  template: '<router-outlet />',
})
export class App {
  constructor() {
    inject(ResizeManagerService);
  }
}
