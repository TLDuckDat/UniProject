import { defineConfig, devices } from '@playwright/test';

import { chuoiKetNoi, donCsdlCu, taoTenCsdl, xoaCsdl } from './e2e/csdl-e2e';

/**
 * E2E trình duyệt (Phần 15.1) – TỰ QUẢN CSDL: mỗi lần `npm run e2e` tạo một CSDL tên duy nhất (`UpmE2E_<thời điểm>_<pid>`),
 * khởi động API trên CSDL đó (Development, migration + Seed:Demo) và web dev server, rồi XÓA CSDL khi tiến trình
 * Playwright kết thúc – kể cả khi test lỗi hoặc bị dừng. Lần chạy sau dọn CSDL E2E bỏ sót cũ hơn 6 giờ.
 * Cần: Docker (container `upm-sqlserver` của docker-compose.yml), cổng 5080 và 4200 trống.
 * Đặt UPM_E2E_GIU_CSDL=1 để giữ CSDL lại khi cần điều tra.
 *
 * Trình duyệt: mặc định dùng Chromium của Playwright (npx playwright install chromium). Nếu máy đã có
 * Chromium khác, đặt PW_CHROMIUM_PATH tới tệp chạy được.
 */
const duongChromium = process.env['PW_CHROMIUM_PATH'];

// Tiến trình chính chọn tên CSDL một lần; worker nạp lại tệp cấu hình và nhận tên qua biến môi trường kế thừa.
const laTienTrinhChinh = !process.env['UPM_E2E_CSDL'];
if (laTienTrinhChinh) process.env['UPM_E2E_CSDL'] = taoTenCsdl();
const tenCsdl = process.env['UPM_E2E_CSDL']!;

if (laTienTrinhChinh) {
  for (const ten of donCsdlCu(tenCsdl)) console.log(`[e2e] Đã dọn CSDL E2E bỏ sót: ${ten}`);
  console.log(`[e2e] CSDL của lần chạy này: ${tenCsdl}`);
  if (process.env['UPM_E2E_GIU_CSDL'] !== '1') {
    // 'exit' chạy cả khi test lỗi, khi webServer không khởi động được, hoặc khi Ctrl+C (Playwright thoát có kiểm soát).
    process.on('exit', () => {
      try {
        xoaCsdl(tenCsdl);
        console.log(`[e2e] Đã xóa CSDL ${tenCsdl}`);
      } catch (e) {
        console.error(`[e2e] KHÔNG xóa được CSDL ${tenCsdl}: ${String(e)}`);
      }
    });
  }
}

export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.e2e.ts',
  timeout: 60_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  workers: 1,
  retries: 0,
  reporter: [['list']],
  use: {
    baseURL: process.env['UPM_E2E_URL'] ?? 'http://localhost:4200',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    launchOptions: duongChromium ? { executablePath: duongChromium } : {},
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
  ],
  webServer: [
    {
      // API trên CSDL riêng của lần chạy: migration tạo CSDL, seed mẫu + bộ demo; /health trả 200 khi đã seed xong.
      command:
        'dotnet run --project ../src/Upm.Api --no-launch-profile --urls http://localhost:5080',
      url: 'http://localhost:5080/health',
      reuseExistingServer: false,
      timeout: 600_000,
      env: {
        ...(process.env as Record<string, string>),
        ASPNETCORE_ENVIRONMENT: 'Development',
        ConnectionStrings__Upm: chuoiKetNoi(tenCsdl),
        Seed__Demo: 'true',
      },
    },
    {
      command: 'npm start',
      url: 'http://localhost:4200',
      reuseExistingServer: true,
      timeout: 180_000,
    },
  ],
});
