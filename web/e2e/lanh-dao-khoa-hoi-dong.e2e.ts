import { expect, test, type Browser, type Page } from '@playwright/test';

/**
 * Lãnh đạo Khoa đề xuất Hội đồng (quyền hẹp HoiDong.DeXuat – docs/PHAN-QUYEN.md mục 1c). Chạy trên CSDL demo mới
 * (Seed:Demo). Test «ghi»: tạo một đề xuất Hội đồng nháp mới rồi sửa tên – mã ngẫu nhiên nên chạy lại được.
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

/** Chọn mục thứ `i` (0-based) của một nz-select đang mở. */
async function chonMuc(page: Page, select: ReturnType<Page['locator']>, i: number): Promise<void> {
  await select.click();
  const muc = page.locator('.ant-select-dropdown:visible .ant-select-item-option');
  await expect(muc.nth(i)).toBeVisible();
  await muc.nth(i).click();
}

test.describe('Lãnh đạo Khoa đề xuất Hội đồng (quyền hẹp)', () => {
  test('vào đợt chỉ thấy Hội đồng; trang lịch – phòng – khác bị chặn', async ({ browser }) => {
    const ldk = await moVaiTro(browser, 'ldk.ct.hn');
    try {
      const page = ldk.page;
      await page.goto('/dot-datn');
      await page.getByRole('link', { name: 'DEMO-HK1-26-27-HN' }).first().click();
      await expect(page).toHaveURL(/\/dot-datn\/\d+$/);
      const dotUrl = page.url();
      await expect(page.getByRole('link', { name: 'Hội đồng bảo vệ' })).toBeVisible();
      await expect(page.getByRole('link', { name: 'Xếp lịch bảo vệ' })).toHaveCount(0);
      await expect(page.getByRole('link', { name: 'Phòng bảo vệ' })).toHaveCount(0);
      await expect(page.getByRole('link', { name: 'Chấm điểm bảo vệ' })).toHaveCount(0);
      await expect(page.getByRole('tab', { name: 'Sinh viên & xét giao' })).toHaveCount(0);

      for (const trang of ['xep-lich', 'phong', 'cham-diem', 'lam-lai']) {
        await page.goto(`${dotUrl}/${trang}`);
        await expect(page).toHaveURL(/\/403$/);
      }
    } finally {
      await ldk.dong();
    }
  });

  test('đề xuất Hội đồng nháp, sửa đề xuất; không có nút ghi nhận QĐ', async ({ browser }) => {
    const ldk = await moVaiTro(browser, 'ldk.ct.hn');
    try {
      const page = ldk.page;
      await page.goto('/dot-datn');
      await page.getByRole('link', { name: 'DEMO-HK1-26-27-HN' }).first().click();
      await page.getByRole('link', { name: 'Hội đồng bảo vệ' }).click();
      await expect(page).toHaveURL(/\/hoi-dong$/);

      const ma = `E2E-L${Date.now().toString().slice(-8)}`;
      await page.getByRole('button', { name: 'Đề xuất Hội đồng' }).click();
      const drawer = page.locator('.ant-drawer-content', { hasText: 'Đề xuất Hội đồng bảo vệ' });
      await drawer.locator('input[formcontrolname=maHD]').fill(ma);
      await drawer.locator('input[formcontrolname=tenHD]').fill('Hội đồng do LĐK đề xuất (E2E)');
      await chonMuc(page, drawer.locator('nz-select[formcontrolname=khoaId]'), 0);
      const hang = drawer.locator('.tv-row');
      for (let i = 0; i < 3; i++) {
        await chonMuc(page, hang.nth(i).locator('nz-select[formcontrolname=giangVienId]'), i);
      }
      await chonMuc(page, hang.nth(0).locator('nz-select[formcontrolname=chucDanh]'), 0); // Chủ tịch
      await chonMuc(page, hang.nth(1).locator('nz-select[formcontrolname=chucDanh]'), 1); // Thư ký
      await drawer.getByRole('button', { name: 'Lưu đề xuất' }).click();

      const dong = page.locator('tr', { hasText: ma });
      await expect(dong).toBeVisible();
      await expect(dong).toContainText('Đề xuất (chưa có QĐ)');
      await dong.getByRole('button', { name: 'Chi tiết' }).click();
      await expect(page.getByRole('button', { name: 'Ghi nhận QĐ thành lập' })).toHaveCount(0);

      await page.getByRole('button', { name: 'Sửa đề xuất' }).click();
      const sua = page.locator('.ant-drawer-content', { hasText: 'Sửa đề xuất Hội đồng' });
      await sua.locator('#sua-ten-hd').fill('Hội đồng LĐK đã sửa (E2E)');
      await sua.getByRole('button', { name: 'Lưu' }).click();
      await expect(page.getByText('Đã sửa đề xuất Hội đồng.')).toBeVisible();
      await expect(page.locator('tr', { hasText: ma })).toContainText('Hội đồng LĐK đã sửa (E2E)');
    } finally {
      await ldk.dong();
    }
  });
});
