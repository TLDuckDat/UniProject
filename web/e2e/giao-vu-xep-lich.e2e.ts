import { expect, test, type Browser, type Page } from '@playwright/test';

/**
 * Giáo vụ xếp lịch bảo vệ (quyền hẹp LichBaoVe.QuanLy, không có Dot.QuanLy – docs/PHAN-QUYEN.md mục 1b).
 * Chạy trên CSDL demo mới (Seed:Demo). Test «ghi»: lưu lịch cho SV DUOC_BAO_VE chưa có lịch (6551019110, 6551019119)
 * vào Hội đồng B (chưa chốt) – chỉ chạy đúng một lần trên CSDL mới.
 */

const MAT_KHAU = process.env['UPM_E2E_MAT_KHAU'] ?? 'Upm@123456';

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

/** yyyy-MM-dd theo giờ máy, cách hôm nay n ngày (tránh trùng ngày của lịch demo đã lưu). */
function ngaySau(n: number): string {
  const d = new Date();
  d.setDate(d.getDate() + n);
  const p = (x: number) => String(x).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

test.describe('Giáo vụ xếp lịch bảo vệ (quyền hẹp)', () => {
  test('vào đợt chỉ thấy lịch – hội đồng – phòng; trang khác của đợt bị chặn', async ({
    browser,
  }) => {
    const gv = await moVaiTro(browser, 'giaovu.ct');
    try {
      const page = gv.page;
      await page.goto('/dot-datn');
      await page.getByRole('link', { name: 'DEMO-HK1-26-27-HCM' }).first().click();
      await expect(page).toHaveURL(/\/dot-datn\/\d+$/);
      const dotUrl = page.url();

      await expect(page.getByRole('link', { name: 'Xếp lịch bảo vệ' })).toBeVisible();
      await expect(page.getByRole('link', { name: 'Hội đồng bảo vệ' })).toBeVisible();
      await expect(page.getByRole('link', { name: 'Phòng bảo vệ' })).toBeVisible();
      await expect(page.getByRole('link', { name: 'Chấm điểm bảo vệ' })).toHaveCount(0);
      await expect(page.getByRole('link', { name: 'Hồ sơ làm lại' })).toHaveCount(0);
      await expect(page.getByRole('tab', { name: 'Sinh viên & xét giao' })).toHaveCount(0);
      await expect(page.getByRole('tab', { name: 'Quyết định giao' })).toHaveCount(0);

      await page.goto(dotUrl + '/cham-diem');
      await expect(page).toHaveURL(/\/403$/);
      await page.goto(dotUrl + '/lam-lai');
      await expect(page).toHaveURL(/\/403$/);

      await page.goto(dotUrl + '/phong');
      await expect(page).toHaveURL(/\/phong$/);
      await page.goto(dotUrl + '/hoi-dong');
      await expect(page.getByText('DEMO-HDB-HCM').first()).toBeVisible();
      await expect(page.getByRole('button', { name: 'Đề xuất Hội đồng' })).toHaveCount(0);
    } finally {
      await gv.dong();
    }
  });

  test('gợi ý và lưu lịch cho SV chờ xếp vào Hội đồng B', async ({ browser }) => {
    const gv = await moVaiTro(browser, 'giaovu.ct');
    try {
      const page = gv.page;
      await page.goto('/dot-datn');
      await page.getByRole('link', { name: 'DEMO-HK1-26-27-HCM' }).first().click();
      await page.getByRole('link', { name: 'Xếp lịch bảo vệ' }).click();
      await expect(page).toHaveURL(/\/xep-lich$/);

      const cho = page.locator('aside.cho');
      await expect(cho.getByText(/6551019110/)).toBeVisible();
      await expect(cho.getByText(/6551019119/)).toBeVisible();

      await page.getByRole('button', { name: 'Gợi ý xếp' }).click();
      const drawer = page.locator('.ant-drawer-content', { hasText: 'Gợi ý xếp lịch' });
      await drawer.locator('input[type=date]').fill(ngaySau(30));
      await drawer.locator('nz-select', { hasText: 'Hội đồng' }).click();
      await page.locator('.ant-select-item-option', { hasText: 'DEMO-HDB-HCM' }).click();
      await drawer.locator('.ant-drawer-title').click();
      await drawer.locator('nz-select', { hasText: 'Phòng' }).click();
      await page.locator('.ant-select-item-option').first().click();
      await drawer.locator('.ant-drawer-title').click();
      await drawer.getByRole('button', { name: 'Gợi ý', exact: true }).click();
      await expect(drawer.getByText(/Xếp được [1-9]\d* suất/)).toBeVisible();
      await drawer.getByRole('button', { name: 'Đưa vào lưới (chưa lưu)' }).click();

      await page.getByRole('button', { name: /Lưu lịch \([1-9]\d* suất mới\)/ }).click();
      await expect(page.getByText('Đã lưu lịch bảo vệ.')).toBeVisible();
      await expect(cho.getByText('Không còn SV chờ xếp.')).toBeVisible();
    } finally {
      await gv.dong();
    }
  });
});
