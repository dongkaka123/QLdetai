import { expect, test } from '@playwright/test';

test.describe('Mục 2 (Visual Regression) - Đối chiếu Ảnh chụp Màn hình Chuẩn từng Pixel', () => {
  test('Khớp giao diện chuẩn trên Desktop (1440x900) và Tablet (768x1024) cho các màn hình trọng tâm', async ({
    page,
  }) => {
    // 1. Cổng đăng nhập Desktop 1440x900
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto('/');
    await expect(page.getByRole('heading', { name: /Đăng nhập hệ thống/i })).toBeVisible();
    await expect(page).toHaveScreenshot('01-login-desktop-1440x900.png', {
      animations: 'disabled',
      maxDiffPixelRatio: 0.015,
    });

    // 2. Cổng đăng nhập Tablet 768x1024 (kiểm chứng tương thích đa màn hình)
    await page.setViewportSize({ width: 768, height: 1024 });
    await expect(page).toHaveScreenshot('02-login-tablet-768x1024.png', {
      animations: 'disabled',
      maxDiffPixelRatio: 0.015,
    });

    // Khôi phục khung nhìn chuẩn Desktop 1440x900 cho các phân hệ nghiệp vụ
    await page.setViewportSize({ width: 1440, height: 900 });

    // 3. Màn hình Đăng ký đề tài 3 bước (hv.nam)
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('hv.nam');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByRole('cell', { name: '20210012' })).toBeVisible();
    await expect(page).toHaveScreenshot('03-student-registration-1440x900.png', {
      animations: 'disabled',
      maxDiffPixelRatio: 0.015,
    });
    await page.getByRole('button', { name: 'Đăng xuất' }).click();

    // 4. Màn hình Nhập điểm nghiệm thu 6 tiêu chí (tb.tb05)
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('tb.tb05');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByText('25.K11.03 · Khoa Vũ khí')).toBeVisible();
    await expect(page).toHaveScreenshot('04-acceptance-scoring-1440x900.png', {
      animations: 'disabled',
      maxDiffPixelRatio: 0.015,
    });
    await page.getByRole('button', { name: 'Đăng xuất' }).click();

    // 5. Màn hình Theo dõi tiến độ toàn Học viện (ql.khqs)
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('ql.khqs');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await page.getByRole('button', { name: 'Tiến độ', exact: true }).click();
    await expect(page.getByText('Tổng đề tài thực hiện')).toBeVisible();
    await expect(page).toHaveScreenshot('05-progress-dashboard-1440x900.png', {
      animations: 'disabled',
      maxDiffPixelRatio: 0.015,
    });
    await page.getByRole('button', { name: 'Đăng xuất' }).click();

    // 6. Màn hình Quản lý danh mục Cán bộ hướng dẫn (admin.data)
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('admin.data');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();
    await expect(page.getByRole('button', { name: /Xóa \(Đã khóa\)/i })).toBeVisible();
    await expect(page).toHaveScreenshot('06-advisor-catalog-1440x900.png', {
      animations: 'disabled',
      maxDiffPixelRatio: 0.015,
    });
  });
});
