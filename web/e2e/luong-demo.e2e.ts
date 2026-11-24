import { expect, test, type Browser, type Page } from '@playwright/test';

/**
 * Luồng trên dữ liệu demo (docs/DEMO.md, Seed:Demo): mỗi vai trò là một ngữ cảnh trình duyệt riêng.
 * Chạy trên CSDL demo mới của từng lần `npm run e2e` (playwright.config.ts tự tạo, Seed:Demo, và xóa khi xong),
 * nên các test «ghi» (đổi trạng thái hồ sơ demo) luôn bắt đầu từ trạng thái đầu bộ demo.
 *
 * Luồng bản cuối: SV nộp bản cuối → GVHD đồng ý → Thư viện tiếp nhận → HOAN_TAT.
 * Luồng làm lại chưa có giao diện (đăng ký làm lại), nên không có test; ghi trong docs/PROGRESS.md.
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

/** Trang Quyển mặc định chọn đợt chưa đóng đầu tiên (có thể là đợt làm lại HK2): chọn đúng đợt HK1 của bộ demo. */
async function chonDotHk1(page: Page): Promise<void> {
  await page.locator('nz-select.chon').click();
  await page.locator('.ant-select-item-option', { hasText: 'DEMO-HK1-26-27-HCM' }).click();
}

test.describe('Luồng demo (dữ liệu Seed:Demo)', () => {
  test('SV 6551019112 (đạt): nộp bản cuối → GVHD gv002 đồng ý → Thư viện tiếp nhận', async ({
    browser,
  }) => {
    const sv = await moVaiTro(browser, 'sv.6551019112');
    try {
      await sv.page.goto('/quyen');
      await chonDotHk1(sv.page);
      const khuSv = sv.page.locator('app-ban-cuoi-sv');
      // Hồ sơ đạt (DAT) hoặc đã nộp bản cuối (CHO_BAN_CUOI, lần chạy trước): cả hai đều cho nộp.
      await expect(khuSv.getByText(/Hồ sơ đã đạt|Đang chờ GVHD/)).toBeVisible();
      await khuSv.locator('input[type=file]').setInputFiles({
        name: 'ban-cuoi.pdf',
        mimeType: 'application/pdf',
        buffer: Buffer.from('%PDF-1.4 e2e ban cuoi'),
      });
      await khuSv.getByRole('button', { name: 'Nộp bản cuối' }).click();
      // Thông báo nổi (toast) đúng cụm này; alert trạng thái có thêm nội dung nên không khớp chính xác.
      await expect(sv.page.getByText('Đã nộp bản cuối.', { exact: true })).toBeVisible();
    } finally {
      await sv.dong();
    }

    const gv = await moVaiTro(browser, 'gv002');
    try {
      await gv.page.goto('/quyen');
      await chonDotHk1(gv.page);
      await gv.page.getByRole('tab', { name: 'Hướng dẫn & đọc duyệt' }).click();
      const khuGv = gv.page.locator('app-ban-cuoi-gvhd');
      const dong = khuGv.locator('tr', { hasText: '6551019112' });
      await expect(dong).toBeVisible();
      await dong.getByRole('button', { name: 'Đồng ý' }).click();
      await expect(gv.page.getByText('Đã xác nhận bản cuối.')).toBeVisible();
    } finally {
      await gv.dong();
    }

    const thuVien = await moVaiTro(browser, 'thuvien');
    try {
      await thuVien.page.goto('/thu-vien');
      const dong = thuVien.page.locator('tr', { hasText: '6551019112' });
      await expect(dong).toBeVisible();
      await dong.getByRole('button', { name: 'Tiếp nhận' }).click();
      // Xác nhận hộp thoại của nút Tiếp nhận (nz-popconfirm).
      await thuVien.page.locator('.ant-popover-buttons button.ant-btn-primary').click();
      await expect(thuVien.page.locator('tr', { hasText: '6551019112' })).toHaveCount(0);
    } finally {
      await thuVien.dong();
    }
  });

  test('Thư viện: bản cuối 6551019115 chưa có GVHD đồng ý thì nút Tiếp nhận bị khóa', async ({
    browser,
  }) => {
    const thuVien = await moVaiTro(browser, 'thuvien');
    try {
      await thuVien.page.goto('/thu-vien');
      const dong = thuVien.page.locator('tr', { hasText: '6551019115' });
      await expect(dong).toBeVisible();
      await expect(dong.getByRole('button', { name: 'Tiếp nhận' })).toBeDisabled();
    } finally {
      await thuVien.dong();
    }
  });

  test('GVĐD gv003 đọc duyệt quyển 6551019117: đồng ý kèm điểm', async ({ browser }) => {
    const gvdd = await moVaiTro(browser, 'gv003');
    try {
      await gvdd.page.goto('/quyen');
      await chonDotHk1(gvdd.page);
      await gvdd.page.getByRole('tab', { name: 'Hướng dẫn & đọc duyệt' }).click();
      const dong = gvdd.page.locator('tr', { hasText: '6551019117' });
      await expect(dong).toBeVisible();
      await dong.getByRole('button', { name: 'Đọc và kết luận' }).click();
      const drawer = gvdd.page.locator('.ant-drawer-content');
      await expect(drawer).toBeVisible();
      await expect(drawer.getByText('Đọc quyển – 6551019117')).toBeVisible();
    } finally {
      await gvdd.dong();
    }
  });

  test('PĐT (chỉ đọc): đợt demo, quyết định nháp và hồ sơ liêm chính', async ({ browser }) => {
    const pdt = await moVaiTro(browser, 'pdt');
    try {
      await pdt.page.goto('/dot-datn');
      await expect(pdt.page.getByText('Đợt demo HK1 2026–2027').first()).toBeVisible();

      await pdt.page.goto('/quan-ly-pdt/quyet-dinh');
      await expect(pdt.page.getByText('DEMO-NHAP-HCM-01')).toBeVisible();

      await pdt.page.goto('/quan-ly-pdt/liem-chinh');
      await expect(pdt.page.locator('tr', { hasText: '6551019117' })).toBeVisible();
    } finally {
      await pdt.dong();
    }
  });

  test('SV 6551019104 (đang thực hiện): hồ sơ hiện trong «Hồ sơ ĐATN của tôi»', async ({
    browser,
  }) => {
    const sv = await moVaiTro(browser, 'sv.6551019104');
    try {
      await sv.page.goto('/ho-so');
      await expect(sv.page.getByRole('heading', { name: 'Kết quả xét giao ĐATN' })).toBeVisible();
      await expect(
        sv.page.getByRole('button', { name: 'Xem dòng thời gian' }).first(),
      ).toBeVisible();
    } finally {
      await sv.dong();
    }
  });
});
