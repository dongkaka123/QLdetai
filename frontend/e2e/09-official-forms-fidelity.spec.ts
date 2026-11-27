import { expect, test } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';

const API_BASE = 'http://localhost:5180';

interface FormSpec {
  id: string;
  name: string;
  url: string;
  sections: ('portrait' | 'landscape')[];
  mustContain: string[];
  tablePt?: 12 | 13;
}

const OFFICIAL_FORMS: FormSpec[] = [
  {
    id: '01-mau01-danh-muc-de-xuat',
    name: 'Mẫu 01 - Danh mục đề tài đề xuất của Khoa',
    url: '/api/m1/proposals/export?maNamHoc=2025-2026&maDonVi=V4',
    sections: ['landscape'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'VIỆN CÔNG NGHỆ THÔNG TIN VÀ TT',
      'TỔNG HỢP ĐỀ XUẤT',
      'Mục tiêu, nội dung nghiên cứu, sản phẩm dự kiến',
      'Quân hàm, học hàm, học vị',
      'Yêu cầu đối với học viên (sinh viên) thực hiện',
      'VIỆN TRƯỞNG',
    ],
    tablePt: 12,
  },
  {
    id: '02-bm03-phieu-dang-ky',
    name: 'BM03.KHQS.04 / Mẫu 02 - Phiếu đăng ký đề tài',
    url: '/api/m1/registrations/PDK-25-07/export',
    sections: ['portrait'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'TIỂU ĐOÀN 1',
      'PHIẾU ĐĂNG KÝ',
      'ĐỀ TÀI NCKH CỦA HỌC VIÊN (SINH VIÊN)',
      'I. THÔNG TIN ĐỀ TÀI',
      'II. THÔNG TIN CÁN BỘ HƯỚNG DẪN',
      'III. THÔNG TIN HỌC VIÊN (SINH VIÊN) THỰC HIỆN',
      'Nguyễn Hoàng Nam - CT',
      'CÁN BỘ HƯỚNG DẪN',
      'CHỈ HUY KHOA (VIỆN, TT)',
      'CHỈ HUY ĐƠN VỊ',
      'HỌC VIÊN (SINH VIÊN)',
    ],
    tablePt: 13,
  },
  {
    id: '03-qd-phe-duyet-danh-muc',
    name: 'Quyết định phê duyệt danh mục đề tài (kèm Phụ lục ngang)',
    url: '/api/m1/decisions/1920%2FQ%C4%90-HVKTQS',
    sections: ['portrait', 'landscape'],
    mustContain: [
      'BỘ QUỐC PHÒNG',
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'QUYẾT ĐỊNH',
      'GIÁM ĐỐC HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'Điều 1.',
      'Phụ lục',
      'DANH MỤC ĐỀ TÀI NCKH CỦA HỌC VIÊN THỰC HIỆN TRONG NĂM HỌC',
      '25.V4.01',
    ],
    tablePt: 12,
  },
  {
    id: '04-bm08-phieu-bao-cao-tien-do',
    name: 'BM08.KHQS.04 - Phiếu báo cáo tiến độ',
    url: '/api/m2/progress/PTD-25-D1-01/export',
    sections: ['portrait'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'PHIẾU BÁO CÁO TIẾN ĐỘ LẦN 1',
      'Chủ trì đề tài',
      'Tham gia đề tài',
      '3. Khoa chủ quản:',
      '4.1. Phần tự báo cáo của học viên:',
      '4.2. Nhận xét, đánh giá của cán bộ hướng dẫn:',
      'XÁC NHẬN CỦA CÁN BỘ HƯỚNG DẪN',
      'HỌC VIÊN CHỦ TRÌ',
    ],
    tablePt: 13,
  },
  {
    id: '05-qd-dieu-chinh-de-tai',
    name: 'Quyết định điều chỉnh đề tài (kèm Phụ lục ngang)',
    url: '/api/m2/adjustments/export/2105%2FQ%C4%90-HVKTQS',
    sections: ['portrait', 'landscape'],
    mustContain: [
      'BỘ QUỐC PHÒNG',
      'Dừng thực hiện, điều chỉnh và mở bổ sung',
      'DANH MỤC ĐỀ TÀI NCKH DỪNG NGHIÊN CỨU, ĐIỀU CHỈNH VÀ MỞ BỔ SUNG',
      '25.V4.02',
    ],
    tablePt: 12,
  },
  {
    id: '06-bm16b-tom-tat-bao-cao',
    name: 'BM16b.KHQS.04 - Tóm tắt báo cáo đề tài',
    url: '/api/m3/reports/BC-25-01/export-summary',
    sections: ['portrait'],
    mustContain: [
      'BỘ QUỐC PHÒNG',
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'TÓM TẮT BÁO CÁO',
      'ĐỀ TÀI NCKH CỦA HỌC VIÊN, SINH VIÊN',
      'Học viên thực hiện',
      'Giáo viên hướng dẫn',
      '3. Tóm tắt đề tài:',
    ],
    tablePt: 13,
  },
  {
    id: '07-qd-thanh-lap-tieu-ban',
    name: 'Quyết định thành lập Tiểu ban nghiệm thu',
    url: '/api/m3/councils/export-decision?maNamHoc=2025-2026',
    sections: ['portrait', 'portrait'],
    mustContain: [
      'BỘ QUỐC PHÒNG',
      'Thành lập tiểu ban KH&CN nghiệm thu, đánh giá kết quả',
      'DANH SÁCH TIỂU BAN NGHIỆM THU, ĐÁNH GIÁ KẾT QUẢ ĐỀ TÀI NCKH CỦA HỌC VIÊN',
      'Danh sách thành viên Tiểu ban:',
      'Danh sách đề tài bảo vệ tại Tiểu ban:',
    ],
    tablePt: 12,
  },
  {
    id: '08-bm17-bien-ban-nghiem-thu',
    name: 'BM17.KHQS.04 - Biên bản họp Tiểu ban nghiệm thu (9 cột x 2 dòng tiêu đề)',
    url: '/api/m3/scoring/2001/export',
    sections: ['portrait'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'TIỂU BAN SỐ 01',
      'BIÊN BẢN',
      'Họp Tiểu ban nghiệm thu, đánh giá đề tài NCKH',
      'Mức tối đa',
      'Thành viên 1',
      'Thành viên 5',
      'TBC',
      '92,40',
      'Xuất sắc',
      'THƯ KÝ',
      'TRƯỞNG TIỂU BAN',
      'XÁC NHẬN CỦA CƠ QUAN QUẢN LÝ',
    ],
    tablePt: 12,
  },
  {
    id: '09-bm18-phieu-danh-gia',
    name: 'BM18.KHQS.04 - Phiếu đánh giá đề tài của 5 thành viên Tiểu ban',
    url: '/api/m3/scoring/2001/evaluation-sheets',
    sections: ['portrait', 'portrait', 'portrait', 'portrait', 'portrait'],
    mustContain: [
      'PHIẾU ĐÁNH GIÁ',
      '3. Chuyên gia đánh giá:',
      '4. Điểm đánh giá:',
      '5. Xếp loại:',
      'NGƯỜI ĐÁNH GIÁ',
    ],
    tablePt: 12,
  },
  {
    id: '10-ky-yeu-hoi-nghi',
    name: 'Kỷ yếu Hội nghị Tuổi trẻ sáng tạo khoa học',
    url: '/api/m3/proceedings?maNamHoc=2025-2026',
    sections: ['portrait', 'portrait'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'KỶ YẾU',
      'HỘI NGHỊ "TUỔI TRẺ SÁNG TẠO KHOA HỌC"',
      'PHIÊN TIỂU BAN – NĂM HỌC 2025-2026',
      'LĨNH VỰC:',
      'Nhóm thực hiện:',
      'Cán bộ hướng dẫn:',
      'Tóm tắt:',
    ],
  },
  {
    id: '11-qd-khen-thuong',
    name: 'Quyết định khen thưởng NCKH năm học (kèm Phụ lục ngang)',
    url: '/api/m4/decisions/1120%2FQ%C4%90-HVKTQS',
    sections: ['portrait', 'landscape'],
    mustContain: [
      'BỘ QUỐC PHÒNG',
      'Khen thưởng các nhóm học viên, sinh viên, tập thể, cá nhân',
      '1.500.000',
      'GIÁM ĐỐC',
      'DANH SÁCH KHEN THƯỞNG CÁC NHÓM HỌC VIÊN, SINH VIÊN, TẬP THỂ VÀ CÁ NHÂN',
      '24.V4.01',
    ],
    tablePt: 12,
  },
  {
    id: '12-vb-de-cu-du-giai',
    name: 'Văn bản đề cử đề tài tham dự giải thưởng',
    url: '/api/m5/nominations/680%2FVB-HVKTQS',
    sections: ['portrait'],
    mustContain: [
      'BỘ QUỐC PHÒNG',
      'VĂN BẢN ĐỀ CỬ DỰ GIẢI',
      'Giải thưởng Tuổi trẻ sáng tạo trong Quân đội',
      '24.V4.01',
    ],
    tablePt: 12,
  },
  {
    id: '13-qd-cong-diem-hoc-phan',
    name: 'Quyết định cộng điểm học phần của Khoa (có xác nhận KHQS)',
    url: '/api/m5/bonus-decisions/export/95%2FQ%C4%90-V4',
    sections: ['portrait'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'VIỆN CÔNG NGHỆ THÔNG TIN VÀ TT',
      'Về việc cộng điểm học phần cho học viên, sinh viên đạt giải thưởng KH&CN',
      'Nguyễn Hoàng Nam',
      '+2,0',
      'XÁC NHẬN CỦA PHÒNG KHQS',
    ],
    tablePt: 12,
  },
  {
    id: '14-bc1-ket-qua-dang-ky',
    name: 'Báo cáo 1 (902/BC-KHQS) - Kết quả đăng ký, thẩm định',
    url: '/api/m6/export/dangky?maNamHoc=2025-2026',
    sections: ['portrait', 'landscape'],
    mustContain: [
      'HỌC VIỆN KỸ THUẬT QUÂN SỰ',
      'PHÒNG KHOA HỌC QUÂN SỰ',
      '902/BC-KHQS',
      'Tổng hợp kết quả đăng ký, thẩm định đề tài NCKH của học viên',
      'THỐNG KÊ KẾT QUẢ ĐĂNG KÝ, THẨM ĐỊNH ĐỀ TÀI NCKH NĂM HỌC',
    ],
    tablePt: 13,
  },
  {
    id: '15-bc2-kiem-tra-tien-do',
    name: 'Báo cáo 2 (1582/BC-KHQS) - Kết quả kiểm tra tiến độ',
    url: '/api/m6/export/tiendo?maNamHoc=2025-2026&dot=1',
    sections: ['portrait', 'landscape'],
    mustContain: [
      'PHÒNG KHOA HỌC QUÂN SỰ',
      '1582/BC-KHQS',
      'Kết quả kiểm tra tiến độ (lần 1) các đề tài NCKH',
      'THỐNG KÊ TÌNH HÌNH THỰC HIỆN CÁC ĐỀ TÀI NCKH CỦA HỌC VIÊN NĂM HỌC',
      'KT. TRƯỞNG PHÒNG',
    ],
    tablePt: 13,
  },
  {
    id: '16-bc3-tong-ket-nam-hoc',
    name: 'Báo cáo 3 (480/BC-KHQS) - Kết quả nghiệm thu và đề nghị khen thưởng năm học',
    url: '/api/m6/export/namhoc?maNamHoc=2025-2026',
    sections: ['portrait', 'landscape'],
    mustContain: [
      'PHÒNG KHOA HỌC QUÂN SỰ',
      '480/BC-KHQS',
      'Kết quả nghiệm thu và đề nghị khen thưởng đề tài, tập thể, cá nhân',
      'KẾT QUẢ NGHIỆM THU ĐỀ TÀI THEO KHOA, VIỆN',
      'TRƯỞNG PHÒNG',
    ],
    tablePt: 13,
  },
];

function extractPdfMediaBoxes(pdfBuffer: Buffer): { widthPt: number; heightPt: number }[] {
  const raw = pdfBuffer.toString('latin1');
  const regex = /\/MediaBox\s*\[\s*0\s+0\s+([\d.]+)\s+([\d.]+)\s*\]/g;
  const boxes: { widthPt: number; heightPt: number }[] = [];
  let match: RegExpExecArray | null;
  while ((match = regex.exec(raw)) !== null) {
    boxes.push({ widthPt: parseFloat(match[1]), heightPt: parseFloat(match[2]) });
  }
  return boxes;
}

test.describe('Kiểm thử 100% Chuẩn hóa Mẫu biểu & Báo cáo Hành chính Học viện (16 văn bản)', () => {
  for (const form of OFFICIAL_FORMS) {
    test(`[Fidelity] ${form.name}`, async ({ page }) => {
      await page.setViewportSize({ width: 1440, height: 1000 });
      const res = await page.goto(`${API_BASE}${form.url}`, { waitUntil: 'networkidle' });
      expect(res?.status()).toBe(200);

      const bodyText = await page.locator('#docRoot').innerText();
      for (const expectedText of form.mustContain) {
        expect(bodyText).toContain(expectedText);
      }
      // Tuyệt đối không rò rỉ mã đặc tả nội bộ ra văn bản hành chính
      expect(bodyText).not.toMatch(/\b(MB0\d|MT1\d|MT21|BP[1-4]|Hình 4\.\d|mục 4\.\d)\b/);

      // Kiểm tra trực tiếp Computed Styles trên trình duyệt thật (phông chữ, cỡ chữ pt->px, màu đen, bảng nền trắng viền đen 1px, khổ giấy A4 không tràn ngang)
      const audit = await page.evaluate((expectedTablePt) => {
        const root = document.getElementById('docRoot')!;
        const allNodes = Array.from(root.querySelectorAll('*'));
        const nonTimesElements = allNodes
          .filter((el) => !getComputedStyle(el).fontFamily.toLowerCase().includes('times new roman'))
          .map((el) => el.tagName);

        const nonBlackElements = allNodes
          .filter((el) => getComputedStyle(el).color !== 'rgb(0, 0, 0)')
          .map((el) => el.tagName);

        const sections = Array.from(root.querySelectorAll('.doc-section')).map((sec) => {
          const el = sec as HTMLElement;
          return {
            isLandscape: el.classList.contains('landscape'),
            clientWidth: el.clientWidth,
            scrollWidth: el.scrollWidth,
          };
        });

        const thList = Array.from(root.querySelectorAll('table.grid th'));
        const tdList = Array.from(root.querySelectorAll('table.grid td'));
        const badThBg = thList.filter((th) => getComputedStyle(th).backgroundColor !== 'rgb(255, 255, 255)').length;
        const badTdBg = tdList.filter((td) => getComputedStyle(td).backgroundColor !== 'rgb(255, 255, 255)').length;
        const badThWeight = thList.filter((th) => {
          const fw = getComputedStyle(th).fontWeight;
          return fw !== '700' && fw !== 'bold';
        }).length;
        const badBorders = [...thList, ...tdList].filter((cell) => {
          const cs = getComputedStyle(cell);
          return (
            cs.borderTopStyle !== 'solid' ||
            cs.borderTopColor !== 'rgb(0, 0, 0)' ||
            Math.abs(parseFloat(cs.borderTopWidth) - 1) > 0.25
          );
        }).length;

        const firstTable = root.querySelector('table.grid');
        const tableFontPx = firstTable ? parseFloat(getComputedStyle(firstTable).fontSize) : null;
        const titleEl = root.querySelector('.doc-title-main');
        const titleFontPx = titleEl ? parseFloat(getComputedStyle(titleEl).fontSize) : null;
        const hdrAgency = root.querySelector('.hdr-agency');
        const hdrFontPx = hdrAgency ? parseFloat(getComputedStyle(hdrAgency).fontSize) : null;
        const mottoUpper = root.querySelector('.hdr-motto-upper') as HTMLElement | null;
        const mottoHeight = mottoUpper ? mottoUpper.clientHeight : null;
        const hdrUpper = root.querySelector('.hdr-upper') as HTMLElement | null;
        const hdrUpperHeight = hdrUpper ? hdrUpper.clientHeight : null;

        return {
          nonTimesCount: nonTimesElements.length,
          nonBlackCount: nonBlackElements.length,
          sections,
          thCount: thList.length,
          badThBg,
          badTdBg,
          badThWeight,
          badBorders,
          tableFontPx,
          expectedTablePx: expectedTablePt ? (expectedTablePt * 4) / 3 : null,
          titleFontPx,
          hdrFontPx,
          mottoHeight,
          hdrUpperHeight,
        };
      }, form.tablePt);

      expect(audit.nonTimesCount).toBe(0);
      expect(audit.nonBlackCount).toBe(0);
      expect(audit.badThBg).toBe(0);
      expect(audit.badTdBg).toBe(0);
      expect(audit.badThWeight).toBe(0);
      expect(audit.badBorders).toBe(0);

      // Cả dòng cơ quan chủ quản lẫn Quốc hiệu bắt buộc nằm gọn trên 1 dòng duy nhất
      if (audit.mottoHeight !== null) {
        expect(audit.mottoHeight).toBeLessThanOrEqual(28);
      }
      if (audit.hdrUpperHeight !== null) {
        expect(audit.hdrUpperHeight).toBeLessThanOrEqual(28);
      }

      if (audit.hdrFontPx !== null) {
        // 13pt = 17.333px
        expect(Math.abs(audit.hdrFontPx - 17.333)).toBeLessThan(0.35);
      }
      if (audit.titleFontPx !== null) {
        // 14pt = 18.667px
        expect(Math.abs(audit.titleFontPx - 18.667)).toBeLessThan(0.35);
      }
      if (audit.expectedTablePx !== null && audit.tableFontPx !== null) {
        expect(Math.abs(audit.tableFontPx - audit.expectedTablePx)).toBeLessThan(0.35);
      }

      expect(audit.sections.length).toBe(form.sections.length);
      audit.sections.forEach((sec, idx) => {
        const expectedLand = form.sections[idx] === 'landscape';
        expect(sec.isLandscape).toBe(expectedLand);
        // A4 Portrait 210mm ≈ 793.7px; A4 Landscape 297mm ≈ 1122.5px
        expect(Math.abs(sec.clientWidth - (expectedLand ? 1122.5 : 793.7))).toBeLessThan(3);
        // Tuyệt đối không tràn lề ngang
        expect(sec.scrollWidth).toBeLessThanOrEqual(sec.clientWidth + 2);
      });

      // Kiểm chứng xuất PDF thật với preferCSSPageSize (khổ A4 dọc 595x842pt & A4 ngang 842x595pt trong cùng 1 tệp PDF)
      const pdfBytes = await page.pdf({ preferCSSPageSize: true, printBackground: true });
      expect(pdfBytes.subarray(0, 5).toString('ascii')).toBe('%PDF-');
      const mediaBoxes = extractPdfMediaBoxes(pdfBytes);
      expect(mediaBoxes.length).toBeGreaterThanOrEqual(form.sections.length);

      const hasExpectedPortrait = form.sections.includes('portrait');
      const hasExpectedLandscape = form.sections.includes('landscape');
      if (hasExpectedPortrait) {
        expect(
          mediaBoxes.some(
            (b) => Math.abs(b.widthPt - 595.3) < 4 && Math.abs(b.heightPt - 841.9) < 4
          )
        ).toBe(true);
      }
      if (hasExpectedLandscape) {
        expect(
          mediaBoxes.some(
            (b) => Math.abs(b.widthPt - 841.9) < 4 && Math.abs(b.heightPt - 595.3) < 4
          )
        ).toBe(true);
      }

      // Lưu ảnh chụp trực quan trang giấy A4 của từng mẫu biểu phục vụ đối chiếu bằng mắt
      const outDir = path.resolve(process.cwd(), '../test-results/forms-preview');
      fs.mkdirSync(outDir, { recursive: true });
      await page.locator('#docRoot').screenshot({
        path: path.join(outDir, `${form.id}.png`),
      });
    });
  }

  test('[UI Wiring] Bấm nút In mẫu biểu từ giao diện Web mở đúng cửa sổ văn bản chuẩn', async ({
    page,
    context,
  }) => {
    await page.goto('/');
    await page.getByPlaceholder('Nhập tên đăng nhập...').fill('hv.nam');
    await page.getByPlaceholder('Nhập mật khẩu...').fill('123456');
    await page.getByRole('button', { name: 'Đăng nhập' }).click();

    await expect(page.getByRole('button', { name: 'In phiếu', exact: true }).first()).toBeVisible();
    const [popup] = await Promise.all([
      context.waitForEvent('page'),
      page.getByRole('button', { name: 'In phiếu', exact: true }).first().click(),
    ]);
    await expect(popup).toHaveURL(/\/api\/m1\/registrations\/.*\/export/);
    await expect(popup.locator('#docRoot')).toContainText('PHIẾU ĐĂNG KÝ');
    await popup.close();
  });
});
