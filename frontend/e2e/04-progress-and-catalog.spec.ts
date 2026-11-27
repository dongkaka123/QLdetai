import { expect, test } from '@playwright/test';

test.describe('Tầng 4 (E2E) - Bảng theo dõi tiến độ & Bảo vệ khóa ngoại danh mục Cán bộ', () => {
  test('Ban QLKHQS chuyển đổi góc nhìn tiến độ Khoa/Tiểu đoàn và Quản trị dữ liệu tự khóa nút Xóa cán bộ có liên kết', async ({
    page,
  }) => {
    // Phần A: Ban Quản lý KHQS xem bảng theo dõi tiến độ
    await page.goto('/');
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('ql.khqs');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    await page.getByRole('button', { name: 'Tiến độ', exact: true }).click();
    await expect(page.getByText('Tổng đề tài thực hiện')).toBeVisible();
    await expect(
      page.getByRole('heading', { name: /Bảng tổng hợp tiến độ theo Khoa, Viện chủ trì/i })
    ).toBeVisible();

    await page.getByRole('button', { name: 'Lọc theo Tiểu đoàn' }).click();
    await expect(
      page.getByRole('heading', { name: /Bảng tổng hợp tiến độ theo Tiểu đoàn/i })
    ).toBeVisible();

    await page.getByRole('button', { name: 'Đăng xuất' }).click();

    // Phần B: Quản trị dữ liệu kiểm tra khóa nút Xóa với cán bộ đã hướng dẫn đề tài (CB0412)
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('admin.data');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    await expect(page.getByText(/Danh sách Cán bộ hướng dẫn/i)).toBeVisible();
    const lockedDeleteBtn = page.getByRole('button', { name: /Xóa \(Đã khóa\)/i });
    await expect(lockedDeleteBtn).toBeVisible();
    await expect(lockedDeleteBtn).toBeDisabled();

    // Bấm Làm mới sang chế độ thêm cán bộ mới chưa liên kết -> nút Xóa không còn báo Đã khóa
    await page.getByRole('button', { name: 'Làm mới' }).click();
    await expect(page.getByRole('button', { name: /Xóa cán bộ/i })).toBeDisabled();
  });
});
