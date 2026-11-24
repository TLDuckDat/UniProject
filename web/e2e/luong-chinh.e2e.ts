import { expect, test, type Page } from '@playwright/test';

/**
 * Luồng chính theo vai trò (Phần 15.1, bản rút gọn). Mỗi vai trò đăng nhập BẰNG GIAO DIỆN, vào đúng màn hình
 * của vai trò và thấy nội dung chính; kèm một kiểm phân quyền ở phía giao diện.
 * Trọn luồng một đợt (xét giao → quyển → bảo vệ → chốt điểm) và luồng làm lại cần dữ liệu đầy đủ:
 * chưa có trong bộ này, ghi là nợ trong docs/PROGRESS.md.
 */

const MAT_KHAU = process.env['UPM_E2E_MAT_KHAU'] ?? 'Upm@123456';

async function dangNhap(page: Page, tenDangNhap: string): Promise<void> {
  await page.goto('/dang-nhap');
  await page.locator('#tenDangNhap').fill(tenDangNhap);
  await page.locator('#matKhau').fill(MAT_KHAU);
  await page.getByRole('button', { name: 'Đăng nhập' }).click();
  await expect(page).not.toHaveURL(/\/dang-nhap/);
}

test.describe('Luồng chính theo vai trò', () => {
  test('Phòng ĐT: mở danh sách đợt, vào một đợt và thấy tab Sinh viên & xét giao', async ({
    page,
  }) => {
    await dangNhap(page, 'pdt');

    await page.goto('/dot-datn');
    await expect(
      page.getByRole('heading', { name: 'Đợt ĐATN & xét điều kiện giao' }),
    ).toBeVisible();

    // Mở đợt đầu tiên trong danh sách (dữ liệu dev có ít nhất một đợt).
    await page.locator('a[href^="/dot-datn/"]').first().click();
    await expect(page).toHaveURL(/\/dot-datn\/\d+$/);
    await expect(page.getByRole('tab', { name: 'Sinh viên & xét giao' })).toBeVisible();
  });

  test('Sinh viên: xem kết quả xét giao và mở dòng thời gian hồ sơ', async ({ page }) => {
    await dangNhap(page, 'sv.6551019001');

    await page.goto('/ho-so');
    await expect(page.getByRole('heading', { name: 'Kết quả xét giao ĐATN' })).toBeVisible();

    // Trang phải hiện một trong hai: danh sách hồ sơ (có nút dòng thời gian) hoặc thông báo chưa có hồ sơ.
    const coHoSo = page.getByRole('button', { name: 'Xem dòng thời gian' }).first();
    const chuaCoHoSo = page.getByText('Bạn chưa có hồ sơ trong đợt ĐATN nào.');
    await expect(coHoSo.or(chuaCoHoSo)).toBeVisible();

    if (await coHoSo.isVisible()) {
      await coHoSo.click();
      await expect(page.getByText('Dòng thời gian hồ sơ')).toBeVisible();
      await expect(page.getByRole('button', { name: 'Ẩn dòng thời gian' }).first()).toBeVisible();
    }
  });

  test('Thư viện: mở hàng đợi tiếp nhận bản cuối', async ({ page }) => {
    await dangNhap(page, 'thuvien');

    await page.goto('/thu-vien');
    await expect(page.getByRole('heading', { name: 'Hàng đợi tiếp nhận bản cuối' })).toBeVisible();
    // Hàng đợi có dòng (có nút Tiếp nhận) hoặc thông báo rỗng; không được báo lỗi.
    const trong = page.getByText('Không có bản cuối nào chờ tiếp nhận.');
    const coDong = page.locator('table tbody tr').first();
    await expect(trong.or(coDong)).toBeVisible();
    await expect(page.locator('nz-alert[nzType="error"]')).toHaveCount(0);
  });

  test('Sinh viên không vào được khu Thư viện (phân quyền phía giao diện)', async ({ page }) => {
    await dangNhap(page, 'sv.6551019001');

    await page.goto('/thu-vien');
    await expect(page).toHaveURL(/\/403$/);
  });
});
