import { expect, test } from '@playwright/test';

test.describe('Mục 1 (Video Test & Trace) - Hành trình Nghiệp vụ Toàn diện 1440x900', () => {
  test('Quay video kiểm chứng xuyên suốt 3 vai trò trọng tâm: Học viên -> Thư ký Tiểu ban -> Ban Quản lý KHQS', async ({
    page,
  }) => {
    // 1. Cổng đăng nhập nội bộ Học viện
    await page.goto('/');
    await expect(page.getByRole('heading', { name: /Đăng nhập hệ thống/i })).toBeVisible();
    await page.waitForTimeout(400);

    // 2. Vai trò Học viên (hv.nam): Kiểm tra cảnh báo tức thời khi thêm học viên dưới chuẩn
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('hv.nam');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByText('Danh sách học viên tham gia đề tài')).toBeVisible();
    await page.waitForTimeout(450);

    await page.getByRole('button', { name: /\+ Thêm thành viên/i }).click();
    await expect(page.getByText('Không đạt', { exact: true })).toBeVisible();
    await page.waitForTimeout(550);

    await page.locator('tr', { hasText: '20210089' }).getByRole('button', { name: 'Bỏ' }).click();
    await expect(page.getByRole('cell', { name: '20210089' })).toHaveCount(0);
    await page.waitForTimeout(400);

    await page.getByRole('button', { name: 'Đăng xuất' }).click();
    await page.waitForTimeout(350);

    // 3. Vai trò Thư ký Tiểu ban (tb.tb05): Lưới chấm điểm 6 tiêu chí & bắt lỗi vượt trần
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('tb.tb05');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByText('25.K11.03 · Khoa Vũ khí')).toBeVisible();
    await page.waitForTimeout(450);

    const tc2Input = page.locator('tbody tr').first().locator('input[type="number"]').nth(1);
    const oldVal = await tc2Input.inputValue();
    await tc2Input.fill('22');
    await expect(page.getByText('Đang có ô điểm lỗi')).toBeVisible();
    await page.waitForTimeout(550);

    await tc2Input.fill(oldVal || '18');
    await expect(page.getByText('Đang có ô điểm lỗi')).toHaveCount(0);
    await page.waitForTimeout(400);

    await page.getByRole('button', { name: 'Đăng xuất' }).click();
    await page.waitForTimeout(350);

    // 4. Vai trò Ban Quản lý KHQS (ql.khqs): Theo dõi tiến độ & Đối chiếu khen thưởng
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('ql.khqs');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByText('Trịnh Xuân Bách')).toBeVisible();
    await page.waitForTimeout(400);

    await page.getByRole('button', { name: 'Tiến độ', exact: true }).click();
    await expect(page.getByText('Tổng đề tài thực hiện')).toBeVisible();
    await page.waitForTimeout(500);

    await page.getByRole('button', { name: 'Khen thưởng', exact: true }).click();
    await expect(
      page.getByRole('heading', { name: /Đối chiếu & Xét duyệt khen thưởng/i })
    ).toBeVisible();
    await page.waitForTimeout(550);

    await page.getByRole('button', { name: 'Đăng xuất' }).click();
    await expect(page.getByRole('heading', { name: /Đăng nhập hệ thống/i })).toBeVisible();
    await page.waitForTimeout(350);
  });
});
