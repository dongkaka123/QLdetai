import { expect, test } from '@playwright/test';

test.describe('Tầng 4 (E2E) - Luồng Nhập điểm nghiệm thu 6 tiêu chí của Tiểu ban', () => {
  test('Thư ký tiểu ban nhập điểm vượt trần tiêu chí sẽ bị cảnh báo tức thời và tự tính lại khi sửa đúng', async ({
    page,
  }) => {
    await page.goto('/');
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('tb.tb05');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    await expect(page.getByText('25.K11.03 · Khoa Vũ khí')).toBeVisible();
    await expect(
      page.getByRole('heading', { name: /Bảng tổng hợp điểm đánh giá theo 6 tiêu chí/i })
    ).toBeVisible();

    // Lấy ô điểm TC2 (tối đa 20 điểm) của thành viên đầu tiên trong bảng
    const firstMemberInputs = page.locator('tbody tr').first().locator('input[type="number"]');
    const tc2Input = firstMemberInputs.nth(1);
    const originalVal = await tc2Input.inputValue();

    // Nhập 22 (> trần 20 của TC2) -> báo lỗi tức thời
    await tc2Input.fill('22');
    await expect(page.getByText('Đang có ô điểm lỗi')).toBeVisible();
    await expect(page.getByText(/vượt mức tối đa 20/i)).toBeVisible();

    // Trả về điểm hợp lệ ban đầu -> hết lỗi, hiển thị lại xếp loại nghiệm thu
    await tc2Input.fill(originalVal || '18');
    await expect(page.getByText('Đang có ô điểm lỗi')).toHaveCount(0);
  });
});
