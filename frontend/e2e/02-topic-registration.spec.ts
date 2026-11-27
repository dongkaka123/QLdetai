import { expect, test } from '@playwright/test';

test.describe('Tầng 4 (E2E) - Luồng Đăng ký đề tài 3 bước & Kiểm tra tiêu chuẩn học viên', () => {
  test('Học viên chủ trì thêm thành viên dưới ngưỡng điểm TBC sẽ nhận cảnh báo tức thời và khôi phục khi bỏ chọn', async ({
    page,
  }) => {
    await page.goto('/');
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('hv.nam');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    await expect(page.getByText('Danh sách học viên tham gia đề tài')).toBeVisible();
    await expect(page.getByRole('cell', { name: '20210012' })).toBeVisible();

    // Thêm học viên 20210089 (điểm TBC 6.20 < ngưỡng 6.5 của hệ Thường) đang được chọn sẵn ở ô thêm thành viên
    await page.getByRole('button', { name: /\+ Thêm thành viên/i }).click();

    await expect(page.getByRole('cell', { name: '20210089' })).toBeVisible();
    await expect(page.getByText('Không đạt', { exact: true })).toBeVisible();
    await expect(page.getByText(/thấp hơn ngưỡng tối thiểu/i)).toBeVisible();

    // Bỏ thành viên 20210089 khỏi nhóm -> cảnh báo biến mất, nhóm hợp lệ trở lại
    const badRow = page.locator('tr', { hasText: '20210089' });
    await badRow.getByRole('button', { name: 'Bỏ' }).click();

    await expect(page.getByRole('cell', { name: '20210089' })).toHaveCount(0);
    await expect(page.getByText(/thấp hơn ngưỡng tối thiểu/i)).toHaveCount(0);
  });
});
