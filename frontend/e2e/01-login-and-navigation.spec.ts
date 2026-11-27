import { expect, test } from '@playwright/test';

test.describe('Tầng 4 (E2E) - Cổng Đăng nhập nội bộ & Điều hướng theo vai trò', () => {
  test('Trang đăng nhập chuẩn cổng nội bộ MTA, báo lỗi khi sai tài khoản và đăng nhập/đăng xuất trơn tru', async ({
    page,
  }) => {
    await page.goto('/');

    // 1. Giao diện cổng nội bộ sạch, không lộ danh sách tài khoản mẫu hay ký hiệu thiết kế
    await expect(page.getByRole('heading', { name: /Đăng nhập hệ thống/i })).toBeVisible();
    await expect(
      page.getByRole('heading', { name: /Kế hoạch hoạt động NCKH năm học 2025–2026/i })
    ).toBeVisible();
    await expect(page.getByText('Tài khoản mẫu')).toHaveCount(0);
    await expect(page.getByText(/Quy tắc R\d/i)).toHaveCount(0);

    // 2. Nhập thử tài khoản không tồn tại -> thông báo lỗi rõ ràng
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('khong.ton.tai');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByText('Tên đăng nhập hoặc mật khẩu không đúng.')).toBeVisible();

    // 3. Đăng nhập hợp lệ với vai trò Ban Quản lý KHQS -> điều hướng vào cổng chính -> Đăng xuất
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('ql.khqs');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    await expect(page.getByText('Trịnh Xuân Bách')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Đăng xuất' })).toBeVisible();

    await page.getByRole('button', { name: 'Đăng xuất' }).click();
    await expect(page.getByRole('heading', { name: /Đăng nhập hệ thống/i })).toBeVisible();
  });
});
