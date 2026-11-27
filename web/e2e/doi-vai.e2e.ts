import { expect, type Locator, type Page, test } from '@playwright/test';

/**
 * Quản trị đổi vai để kiểm thử từ mọi trang: nút «Đổi vai» / Ctrl+K, đổi thẳng sang vai khác, giữ vai khi tải lại trang,
 * ở lại trang đang xem nếu vai mới được vào (không được thì về Trang chủ).
 */
const MAT_KHAU = process.env['UPM_E2E_MAT_KHAU'] ?? 'Upm@123456';

async function dangNhap(page: Page, tenDangNhap: string): Promise<void> {
  await page.goto('/dang-nhap');
  await page.locator('#tenDangNhap').fill(tenDangNhap);
  await page.locator('#matKhau').fill(MAT_KHAU);
  await page.getByRole('button', { name: 'Đăng nhập' }).click();
  await expect(page).not.toHaveURL(/\/dang-nhap/);
}

function hop(page: Page): Locator {
  return page.locator('.ant-modal').filter({ hasText: 'Đổi vai để kiểm thử' });
}

/** Gõ tên đăng nhập vào hộp «Đổi vai» và chọn đúng dòng có tên đó. */
async function chonTaiKhoan(page: Page, tenDangNhap: string): Promise<void> {
  const h = hop(page);
  await expect(h).toBeVisible();
  await h.getByRole('combobox', { name: 'Tìm tài khoản để đóng vai' }).fill(tenDangNhap);
  const dong = h.getByRole('option').filter({
    has: page.locator('.tk', {
      hasText: new RegExp(`^\\s*${tenDangNhap.replace('.', '\\.')}\\s*$`),
    }),
  });
  await dong.first().click();
  await expect(h).toBeHidden();
}

const banner = (page: Page) => page.getByRole('status').filter({ hasText: 'Đang đóng vai' });

test('Quản trị: Ctrl+K đóng vai, tải lại vẫn giữ vai, đổi thẳng vai khác, quay về ở lại trang', async ({
  page,
}) => {
  await dangNhap(page, 'admin');
  await page.goto('/tai-khoan');
  await expect(page.getByRole('button', { name: /Đổi vai/ })).toBeVisible();

  // Ctrl+K → gõ «gv00» → Enter chọn dòng đầu (gv001), kể cả khi con trỏ chuột đứng yên trên danh sách đang vẽ lại.
  // Ở lại trang /tai-khoan (mọi vai trò đều vào được).
  const vp = page.viewportSize();
  await page.mouse.move((vp?.width ?? 1280) / 2, (vp?.height ?? 720) / 2);
  await page.keyboard.press('Control+k');
  await hop(page).getByRole('combobox', { name: 'Tìm tài khoản để đóng vai' }).fill('gv00');
  await expect(hop(page).locator('[role="option"][aria-selected="true"] .tk')).toHaveText('gv001');
  await page.keyboard.press('Enter');
  await expect(hop(page)).toBeHidden();
  await expect(banner(page)).toBeVisible();
  await expect(page).toHaveURL(/\/tai-khoan$/);
  const tenGv = (await page.locator('.user-name').textContent())?.trim();
  expect(tenGv).not.toBe('admin');

  // Tải lại trang: vẫn đóng vai gv001.
  await page.reload();
  await expect(banner(page)).toBeVisible();
  await expect(page.locator('.user-name')).toHaveText(tenGv ?? '');

  // Đổi thẳng sang pdt từ banner (không quay về Quản trị trước).
  await banner(page).getByRole('button', { name: 'Đổi vai khác' }).click();
  await chonTaiKhoan(page, 'pdt');
  await expect(banner(page)).toBeVisible();
  await expect(page.locator('.user-name')).not.toHaveText(tenGv ?? '');
  await expect(page).toHaveURL(/\/tai-khoan$/);

  // Quay về Quản trị: ở lại trang, tải lại không còn đóng vai.
  await banner(page).getByRole('button', { name: 'Quay về Quản trị' }).click();
  await expect(banner(page)).toBeHidden();
  await expect(page.locator('.user-name')).toHaveText('admin');
  await expect(page).toHaveURL(/\/tai-khoan$/);
  await page.reload();
  await expect(page.locator('.user-name')).toHaveText('admin');
  await expect(banner(page)).toBeHidden();
});

test('Quản trị: đổi vai trên trang vai mới không được vào → về Trang chủ, không dừng ở 403', async ({
  page,
}) => {
  await dangNhap(page, 'admin');
  await page.goto('/quan-tri/chuyen-vai-tro');
  await page.getByRole('button', { name: /Đổi vai/ }).click();
  await chonTaiKhoan(page, 'sv.6551019101');
  await expect(banner(page)).toBeVisible();
  await expect(page).toHaveURL(/\/$/);
  await banner(page).getByRole('button', { name: 'Quay về Quản trị' }).click();
  await expect(banner(page)).toBeHidden();
});

test('Vai trò không phải Quản trị: không có nút «Đổi vai», Ctrl+K không mở hộp', async ({
  page,
}) => {
  await dangNhap(page, 'pdt');
  await expect(page.getByRole('button', { name: /Đổi vai/ })).toHaveCount(0);
  await page.keyboard.press('Control+k');
  await expect(hop(page)).toBeHidden();
});
