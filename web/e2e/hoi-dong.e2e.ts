import { expect, type Locator, type Page, test } from '@playwright/test';

/**
 * «Hội đồng & bảo vệ» (/hoi-dong) trên bộ demo: HĐ-A đã chốt; HĐ-B đang mở phiên, thành viên gv008 (Chủ tịch), gv003 (Thư ký),
 * gv007 (Ủy viên) đã nộp phiếu cho SV 6551019111. Thành viên thao tác theo chức danh; Giáo vụ có lối vào trang của đợt;
 * sinh viên không vào được.
 */
const MAT_KHAU = process.env['UPM_E2E_MAT_KHAU'] ?? 'Upm@123456';
const SV_HD_B = '6551019111';

async function dangNhap(page: Page, tenDangNhap: string): Promise<void> {
  await page.goto('/dang-nhap');
  await page.locator('#tenDangNhap').fill(tenDangNhap);
  await page.locator('#matKhau').fill(MAT_KHAU);
  await page.getByRole('button', { name: 'Đăng nhập' }).click();
  await expect(page).not.toHaveURL(/\/dang-nhap/);
}

function theHoiDong(page: Page, ma: string): Locator {
  return page.getByRole('article', { name: `Hội đồng ${ma}` });
}

function dongSv(the: Locator, maSV: string): Locator {
  return the.getByRole('row').filter({ hasText: maSV });
}

function nganKeoMo(page: Page): Locator {
  return page.locator('.ant-drawer-open');
}

test.describe('Hội đồng & bảo vệ', () => {
  test('Thư ký (gv003, HĐ-B): vào từ menu, thấy phiếu đã nộp, lập biên bản', async ({ page }) => {
    await dangNhap(page, 'gv003');
    await page.getByRole('link', { name: 'Hội đồng & bảo vệ' }).first().click();
    await expect(page).toHaveURL(/\/hoi-dong$/);
    await expect(page.getByRole('heading', { name: 'Hội đồng tôi tham gia' })).toBeVisible();

    // gv003 là Chủ tịch HĐ-A (đã chốt) và Thư ký HĐ-B (đang mở phiên).
    const hdA = theHoiDong(page, 'DEMO-HDA-HCM');
    await expect(hdA.getByText('Đã chốt điểm')).toBeVisible();
    await expect(hdA.getByText('Tôi: Chủ tịch')).toBeVisible();

    const hdB = theHoiDong(page, 'DEMO-HDB-HCM');
    await expect(hdB.getByText('Đang mở phiên')).toBeVisible();
    await expect(hdB.getByText('Tôi: Thư ký')).toBeVisible();
    const dong = dongSv(hdB, SV_HD_B);
    await expect(dong.getByText(/Đã nộp · \d+,\d/)).toBeVisible();
    await expect(dong.getByRole('button', { name: 'Xem phiếu' })).toBeVisible();
    await expect(dong.getByRole('button', { name: 'Nhập hộ' })).toBeVisible();

    // Phiếu đã nộp: mở xem, nút lưu/nộp bị khóa.
    await dong.getByRole('button', { name: 'Xem phiếu' }).click();
    await expect(nganKeoMo(page).getByText('Phiếu đã nộp, không sửa được.')).toBeVisible();
    await expect(nganKeoMo(page).getByRole('button', { name: 'Nộp phiếu' })).toBeDisabled();
    await page.keyboard.press('Escape');
    await expect(nganKeoMo(page)).toHaveCount(0);

    // Thư ký lập biên bản.
    await dong.getByRole('button', { name: 'Biên bản' }).click();
    const bb = nganKeoMo(page);
    await expect(bb.getByText(`Biên bản buổi bảo vệ – ${SV_HD_B}`)).toBeVisible();
    await expect(bb.getByRole('button', { name: 'Chủ tịch xác nhận' })).toHaveCount(0);
    await bb.getByLabel('Nội dung biên bản').fill('Buổi bảo vệ diễn ra đúng quy chế (E2E).');
    await bb.getByRole('button', { name: 'Lưu biên bản (Thư ký)' }).click();
    await expect(page.getByText('Đã lưu biên bản.')).toBeVisible();
    await expect(bb.getByText('Chênh lệch điểm lớn nhất:')).toBeVisible();
    await expect(bb.getByRole('button', { name: 'Tải PDF' })).toBeVisible();
  });

  test('Chủ tịch (gv008, HĐ-B): xem biên bản Thư ký đã lập, có nút xác nhận, không sửa được nội dung', async ({
    page,
  }) => {
    await dangNhap(page, 'gv008');
    await page.goto('/hoi-dong');
    const dong = dongSv(theHoiDong(page, 'DEMO-HDB-HCM'), SV_HD_B);
    await expect(theHoiDong(page, 'DEMO-HDB-HCM').getByText('Tôi: Chủ tịch')).toBeVisible();
    await expect(dong.getByRole('button', { name: 'Nhập hộ' })).toHaveCount(0);

    await dong.getByRole('button', { name: 'Biên bản' }).click();
    const bb = nganKeoMo(page);
    await expect(bb.getByText('Buổi bảo vệ diễn ra đúng quy chế (E2E).')).toBeVisible();
    await expect(bb.getByRole('button', { name: 'Chủ tịch xác nhận' })).toBeVisible();
    await expect(bb.getByRole('button', { name: 'Lưu biên bản (Thư ký)' })).toHaveCount(0);
    await expect(bb.getByLabel('Nội dung biên bản')).toHaveCount(0);
  });

  test('Giáo vụ: khu quản lý theo đợt, «Xếp lịch» dẫn vào trang của đợt', async ({ page }) => {
    await dangNhap(page, 'giaovu.ct');
    await page.goto('/hoi-dong');
    await expect(page.getByRole('heading', { name: 'Quản lý Hội đồng theo đợt' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Hội đồng tôi tham gia' })).toHaveCount(0);

    const dong = page.getByRole('row').filter({ hasText: 'DEMO-HK1-26-27-HCM' });
    await expect(dong.getByRole('link', { name: 'Hội đồng' })).toBeVisible();
    await dong.getByRole('link', { name: 'Xếp lịch' }).click();
    await expect(page).toHaveURL(/\/dot-datn\/\d+\/xep-lich$/);
  });

  test('Sinh viên: không có mục menu, mở thẳng /hoi-dong về 403', async ({ page }) => {
    await dangNhap(page, 'sv.6551019101');
    await expect(page.getByRole('link', { name: 'Hội đồng & bảo vệ' })).toHaveCount(0);
    await page.goto('/hoi-dong');
    await expect(page).toHaveURL(/\/403$/);
  });
});
