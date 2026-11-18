import { expect, test, type Page } from '@playwright/test';

/**
 * Quyết định (Phần 13.5) trên trình duyệt: PĐT tạo nháp và kiểm lý do chưa ban hành.
 * Không bấm «Ban hành» trong bộ này: ban hành khóa dữ liệu, không hoàn tác được trên CSDL dev.
 * Mỗi lần chạy tạo một nháp mới với số duy nhất (tiền tố E2E-) trên CSDL dev.
 */

const MAT_KHAU = process.env['UPM_E2E_MAT_KHAU'] ?? 'Upm@123456';

async function dangNhap(page: Page, tenDangNhap: string): Promise<void> {
  await page.goto('/dang-nhap');
  await page.locator('#tenDangNhap').fill(tenDangNhap);
  await page.locator('#matKhau').fill(MAT_KHAU);
  await page.getByRole('button', { name: 'Đăng nhập' }).click();
  await expect(page).not.toHaveURL(/\/dang-nhap/);
}

test.describe('Quyết định (PĐT)', () => {
  test('Tạo quyết định nháp, thấy thiếu bản scan và nút Ban hành bị khóa', async ({ page }) => {
    await dangNhap(page, 'pdt.hn');

    await page.goto('/quan-ly-pdt/quyet-dinh');
    await expect(page.getByRole('heading', { name: 'Quyết định' })).toBeVisible();
    await page.getByRole('button', { name: 'Tạo quyết định nháp' }).click();

    const form = page.locator('form').filter({
      has: page.getByRole('button', { name: 'Tạo nháp' }),
    });
    const soQuyetDinh = `E2E-${Date.now()}`;
    await form.getByLabel('Số quyết định').fill(soQuyetDinh);

    // Ngày ký: mở lịch và chọn ô «hôm nay» (gõ tay không được nz-date-picker ghi nhận trong bộ này).
    await form.locator('nz-date-picker input').click();
    await page.locator('.ant-picker-dropdown:visible .ant-picker-cell-today').click();

    // Loại quyết định: chọn mục đầu tiên trong danh sách.
    await form.locator('nz-select').click();
    await page.locator('.ant-select-dropdown:visible .ant-select-item-option').first().click();

    await form.getByRole('button', { name: 'Tạo nháp' }).click();

    await expect(page).toHaveURL(/\/quan-ly-pdt\/quyet-dinh\/\d+$/);
    await expect(page.getByRole('heading', { name: new RegExp(soQuyetDinh) })).toBeVisible();
    await expect(page.locator('nz-tag', { hasText: 'Nháp' }).first()).toBeVisible();

    // Chưa gắn bản scan: lý do hiện rõ và nút Ban hành khóa.
    await expect(page.getByText('Thiếu bản scan: gắn bản scan trước khi ban hành.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Ban hành' })).toBeDisabled();
  });

  test('Sinh viên không vào được trang quyết định của PĐT (phân quyền phía giao diện)', async ({
    page,
  }) => {
    await dangNhap(page, 'sv.65hn001');

    await page.goto('/quan-ly-pdt/quyet-dinh');
    await expect(page).toHaveURL(/\/403$/);
  });
});
