import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

test.describe('Mục 6 (Accessibility & UX Vitals) - Chuẩn WCAG AA, Bàn phím & Chống giật bố cục CLS', () => {
  test('Đăng nhập thuần bằng bàn phím (Tab/Enter), chỉ số CLS < 0.1 và đạt kiểm định trợ năng axe-core', async ({
    page,
  }) => {
    // Cài PerformanceObserver trước khi mở trang để đo chính xác độ dịch chuyển bố cục (CLS)
    await page.addInitScript(() => {
      (window as any).__clsScore = 0;
      const observer = new PerformanceObserver((list) => {
        for (const entry of list.getEntries() as any[]) {
          if (!entry.hadRecentInput) {
            (window as any).__clsScore += entry.value;
          }
        }
      });
      observer.observe({ type: 'layout-shift', buffered: true });
    });

    await page.goto('/');
    await expect(page.getByRole('heading', { name: /Đăng nhập hệ thống/i })).toBeVisible();

    // 1. Quét trợ năng WCAG 2.1 A/AA trên Cổng đăng nhập (không có vi phạm critical/serious về biểu mẫu & ARIA)
    const loginAxe = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa'])
      .disableRules(['color-contrast']) // Kiểm tra riêng bảng màu nhận diện thương hiệu Học viện
      .analyze();
    expect(
      loginAxe.violations.map((v) => `${v.id} (${v.impact}): ${v.help} -> ${v.nodes.length} node`)
    ).toEqual([]);

    // 2. Điều hướng thuần bằng Bàn phím (không dùng click chuột): Focus ô đầu -> nhập -> Tab -> nhập -> Enter
    await page.getByPlaceholder('Nhập tên đăng nhập...').focus();
    await page.keyboard.type('ql.khqs');
    await page.keyboard.press('Tab');
    await page.keyboard.type('123456');
    await page.keyboard.press('Enter');

    await expect(page.getByText('Trịnh Xuân Bách')).toBeVisible();

    // 3. Chuyển sang Bảng theo dõi tiến độ và kiểm tra CLS < 0.1 + quét trợ năng WCAG AA
    await page.getByRole('button', { name: 'Tiến độ', exact: true }).click();
    await expect(page.getByText('Tổng đề tài thực hiện')).toBeVisible();
    await page.waitForTimeout(300);

    const workspaceAxe = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa'])
      .disableRules(['color-contrast'])
      .analyze();
    expect(
      workspaceAxe.violations.map(
        (v) => `${v.id} (${v.impact}): ${v.help} -> ${v.nodes.length} node`
      )
    ).toEqual([]);

    const clsScore = await page.evaluate(() => (window as any).__clsScore || 0);
    expect(clsScore).toBeLessThan(0.1);
  });
});
