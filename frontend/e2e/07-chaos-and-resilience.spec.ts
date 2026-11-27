import { expect, test } from '@playwright/test';

test.describe('Mục 3 (Chaos & Monkey UI Resilience) - Chống Bấm đúp, Reload & Chuỗi dị biệt', () => {
  test('Ứng dụng chịu được thao tác bấm đúp, F5 giữa phiên, chuyển nhanh 8 phân hệ và chuỗi tìm kiếm 300 ký tự đặc biệt', async ({
    page,
  }) => {
    const pageErrors: string[] = [];
    const server500Urls: string[] = [];

    page.on('pageerror', (err) => pageErrors.push(err.message));
    page.on('response', (res) => {
      if (res.status() >= 500) {
        server500Urls.push(`${res.status()} ${res.url()}`);
      }
    });

    await page.goto('/');

    // 1. Chaos Double-Click: Bấm đúp liên tiếp vào nút Đăng nhập -> không văng lỗi hay treo phiên
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('ql.khqs');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).dblclick();
    await expect(page.getByText('Trịnh Xuân Bách')).toBeVisible();

    // 2. Chaos Reload (F5) giữa phiên làm việc -> khôi phục nguyên trạng từ localStorage
    await page.reload();
    await expect(page.getByText('Trịnh Xuân Bách')).toBeVisible();

    // 3. Chaos Rapid Tab Switching: Đảo liên tục qua toàn bộ 8 phân hệ của Ban Quản lý KHQS
    const allTabs = [
      'Tiến độ',
      'Nghiệm thu',
      'Tiểu ban',
      'Khen thưởng',
      'Cộng điểm',
      'Báo cáo',
      'Mốc chốt',
      'Thẩm định',
    ];
    for (const tabLabel of allTabs) {
      await page.getByRole('button', { name: tabLabel, exact: true }).click();
    }
    await expect(page.getByText('Trịnh Xuân Bách')).toBeVisible();

    // 4. Chaos Input Fuzzing: Nhập chuỗi dài 300+ ký tự tiếng Việt + ký tự SQL/HTML đặc biệt vào ô tìm kiếm
    await page.getByRole('button', { name: 'Đăng xuất' }).click();
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('admin.data');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    const weirdQuery =
      `' " <script>alert(1)</script> -- /* Đắk Lắk — Nghiên cứu Khoa học 2025–2026 % _ [ ] */ `.repeat(
        4
      );
    const searchInput = page.getByPlaceholder('Tìm theo mã cán bộ hoặc họ và tên...');
    await searchInput.fill(weirdQuery);
    await page.waitForTimeout(300);

    // Xóa bộ lọc -> danh sách cán bộ hiển thị bình thường trở lại
    await searchInput.fill('');
    await expect(page.getByRole('cell', { name: 'CB0412' })).toBeVisible();

    expect(pageErrors).toEqual([]);
    expect(server500Urls).toEqual([]);
  });
});
