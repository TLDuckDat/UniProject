import { expect, test, type Browser, type Page } from '@playwright/test';

/**
 * Luồng làm lại ĐATN (13.3) trên dữ liệu demo (docs/DEMO.md, Seed:Demo).
 * Test «ghi» (đăng ký làm lại của SV 6551019109, PHAI_LAM_LAI) chỉ chạy một lần trên CSDL demo mới;
 * test «chỉ đọc» chạy lại được.
 */

const MAT_KHAU = process.env['UPM_E2E_MAT_KHAU'] ?? 'Upm@123456';
const DOT_LAM_LAI = 'Đợt demo HK2 2026–2027 (làm lại)';

async function moVaiTro(
  browser: Browser,
  tenDangNhap: string,
): Promise<{ page: Page; dong: () => Promise<void> }> {
  const context = await browser.newContext();
  const page = await context.newPage();
  await page.goto('/dang-nhap');
  await page.locator('#tenDangNhap').fill(tenDangNhap);
  await page.locator('#matKhau').fill(MAT_KHAU);
  await page.getByRole('button', { name: 'Đăng nhập' }).click();
  await expect(page).not.toHaveURL(/\/dang-nhap/);
  return { page, dong: () => context.close() };
}

test.describe('Làm lại ĐATN (dữ liệu demo)', () => {
  test('SV 6551019109 (PHAI_LAM_LAI) đăng ký làm lại vào đợt HK2; PĐT thấy hồ sơ làm lại liên kết hồ sơ cũ', async ({
    browser,
  }) => {
    const sv = await moVaiTro(browser, 'sv.6551019109');
    try {
      await sv.page.goto('/ho-so');
      const the = sv.page.locator('.ant-card', { hasText: 'DEMO-HK1-26-27-HCM' });
      await expect(the).toBeVisible();
      await the.getByRole('button', { name: 'Đăng ký làm lại' }).click();

      const hop = sv.page.locator('.ant-modal-content', { hasText: 'Đăng ký làm lại ĐATN' });
      await expect(hop.getByText(DOT_LAM_LAI)).toBeVisible();
      await hop.locator('.ant-modal-footer button.ant-btn-primary').click();
      await expect(
        sv.page.getByText('Đã đăng ký làm lại. Hồ sơ mới nằm ở đợt đã chọn.', { exact: true }),
      ).toBeVisible();
    } finally {
      await sv.dong();
    }

    const pdt = await moVaiTro(browser, 'pdt');
    try {
      await pdt.page.goto('/dot-datn');
      await pdt.page.getByRole('link', { name: 'DEMO-HK2-26-27-HCM' }).first().click();
      await pdt.page.getByRole('link', { name: 'Hồ sơ làm lại' }).click();
      await expect(pdt.page).toHaveURL(/\/dot-datn\/\d+\/lam-lai$/);
      const dong = pdt.page.locator('tr', { hasText: '6551019109' });
      await expect(dong).toBeVisible();
      await expect(dong.getByRole('link', { name: 'DEMO-HK1-26-27-HCM' })).toBeVisible();
    } finally {
      await pdt.dong();
    }
  });

  test('SV 6551019101 (KHONG_DU_DK): thấy nút đăng ký làm lại và đợt HK2 đang mở (chỉ đọc)', async ({
    browser,
  }) => {
    const sv = await moVaiTro(browser, 'sv.6551019101');
    try {
      await sv.page.goto('/ho-so');
      const the = sv.page.locator('.ant-card', { hasText: 'DEMO-HK1-26-27-HCM' });
      await expect(the).toBeVisible();
      await the.getByRole('button', { name: 'Đăng ký làm lại' }).click();
      const hop = sv.page.locator('.ant-modal-content', { hasText: 'Đăng ký làm lại ĐATN' });
      await expect(hop.getByText(DOT_LAM_LAI)).toBeVisible();
      await hop.locator('.ant-modal-footer button:not(.ant-btn-primary)').click();
    } finally {
      await sv.dong();
    }
  });

  test('SV 6551019120 (CHO_XET): không có nút đăng ký làm lại (chỉ đọc)', async ({ browser }) => {
    const sv = await moVaiTro(browser, 'sv.6551019120');
    try {
      await sv.page.goto('/ho-so');
      const the = sv.page.locator('.ant-card', { hasText: 'DEMO-HK1-26-27-HCM' });
      await expect(the).toBeVisible();
      await expect(the.getByRole('button', { name: 'Đăng ký làm lại' })).toHaveCount(0);
    } finally {
      await sv.dong();
    }
  });
});
