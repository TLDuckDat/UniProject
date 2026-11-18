import { defineConfig, devices } from '@playwright/test';

/**
 * E2E trình duyệt (Phần 15.1). Chạy khi đã có API (http://localhost:5080, Development, CSDL dev đã seed)
 * và web dev server (http://localhost:4200, proxy /api). Xem docs/TRIEN-KHAI.md mục 10.
 *
 * Trình duyệt: mặc định dùng Chromium của Playwright (npx playwright install chromium). Nếu máy đã có
 * Chromium khác, đặt PW_CHROMIUM_PATH tới tệp chạy được.
 */
const duongChromium = process.env['PW_CHROMIUM_PATH'];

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
  webServer: {
    command: 'npm start',
    url: 'http://localhost:4200',
    reuseExistingServer: true,
    timeout: 180_000,
  },
});
