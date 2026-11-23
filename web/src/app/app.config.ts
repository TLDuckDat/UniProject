import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import localeVi from '@angular/common/locales/vi';
import {
  ApplicationConfig,
  inject,
  LOCALE_ID,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideNzConfig } from 'ng-zorro-antd/core/config';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { provideNzIcons } from 'ng-zorro-antd/icon';

import { provideApiConfiguration } from './api/api-configuration';
import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AuthService } from './core/auth/auth.service';
import { problemDetailsInterceptor } from './core/http/problem-details.interceptor';
import { APP_ICONS } from './core/icons';

// Định dạng số/ngày theo locale "vi" (dấu phẩy thập phân, dd/MM/yyyy).
registerLocaleData(localeVi);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    // Thứ tự: problemDetails (ngoài) → auth (trong). Response 401 tới authInterceptor trước để refresh;
    // chỉ lỗi cuối cùng mới tới problemDetails để hiển thị nz-message.
    provideHttpClient(withFetch(), withInterceptors([problemDetailsInterceptor, authInterceptor])),
    // rootUrl rỗng: gọi tương đối /api/... – dev đi qua proxy.conf.json, prod cùng origin với API.
    provideApiConfiguration(''),
    // Tải lại trang: khôi phục phiên từ cookie refresh trước khi router chạy guard.
    provideAppInitializer(() => inject(AuthService).khoiPhucPhien()),
    { provide: LOCALE_ID, useValue: 'vi' },
    provideNzI18n(vi_VN),
    // Theme «Hoàng hôn & bầu trời» (styles.scss): NG-ZORRO tự sinh dải hover/active/nền nhạt từ các màu này
    // (cần ng-zorro-antd.variable.min.css). Màu chính đậm để chữ trắng trên nút đạt tương phản ≥ 4,5:1.
    provideNzConfig({
      theme: {
        primaryColor: '#c4532f',
        infoColor: '#3d7ab8',
        processingColor: '#3d7ab8',
        successColor: '#2f8f5b',
        warningColor: '#d98a1f',
        errorColor: '#c43a3a',
      },
    }),
    provideNzIcons(APP_ICONS),
  ],
};
