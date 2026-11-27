import fc from 'fast-check';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  apiGet,
  apiPost,
  clearSession,
  getSavedUser,
  getToken,
  ROLE_MENUS,
  ROLE_PERMISSIONS,
  saveSession,
  UserSession,
} from '../api';

function createMemoryStorage(): Storage {
  const store = new Map<string, string>();
  return {
    get length() {
      return store.size;
    },
    clear: () => store.clear(),
    getItem: (key: string) => (store.has(key) ? store.get(key)! : null),
    key: (index: number) => Array.from(store.keys())[index] ?? null,
    removeItem: (key: string) => {
      store.delete(key);
    },
    setItem: (key: string, value: string) => {
      store.set(key, String(value));
    },
  };
}

describe('Mục 5 (Property-Based & Fuzz Testing - Frontend với fast-check)', () => {
  beforeEach(() => {
    vi.stubGlobal('localStorage', createMemoryStorage());
    vi.restoreAllMocks();
  });

  it('Fuzzing 500 chuỗi rác ngẫu nhiên vào localStorage không bao giờ làm getSavedUser() ném ngoại lệ', () => {
    fc.assert(
      fc.property(fc.string(), (corruptedRaw) => {
        localStorage.setItem('ql_nckh_user', corruptedRaw);
        expect(() => getSavedUser()).not.toThrow();
      }),
      { numRuns: 500 }
    );
  });

  it('Bất biến lưu & đọc phiên UserSession hoàn toàn bảo toàn dữ liệu với 500 tổ hợp thông tin người dùng ngẫu nhiên', () => {
    const roleArb = fc.constantFrom(...Object.keys(ROLE_MENUS));
    const userArb: fc.Arbitrary<UserSession> = fc.record({
      MaTaiKhoan: fc.string({ minLength: 1, maxLength: 15 }),
      TenDangNhap: fc.string({ minLength: 1, maxLength: 30 }),
      HoTen: fc.string({ minLength: 1, maxLength: 60 }),
      MaVaiTro: roleArb,
      TenVaiTro: fc.string({ minLength: 1, maxLength: 50 }),
      MaDonVi: fc.string({ minLength: 1, maxLength: 10 }),
      TenDonVi: fc.string({ minLength: 1, maxLength: 80 }),
      MaCanBo: fc.option(fc.string({ minLength: 1, maxLength: 10 }), { nil: null }),
      MaHocVien: fc.option(fc.string({ minLength: 1, maxLength: 10 }), { nil: null }),
    });

    fc.assert(
      fc.property(fc.string({ minLength: 10, maxLength: 120 }), userArb, (token, user) => {
        saveSession(token, user);
        expect(getToken()).toBe(token);
        expect(getSavedUser()).toEqual(user);
        expect(ROLE_MENUS[user.MaVaiTro].length).toBeGreaterThan(0);
        expect(ROLE_PERMISSIONS[user.MaVaiTro]).toBeDefined();
        clearSession();
        expect(getToken()).toBeNull();
      }),
      { numRuns: 500 }
    );
  });

  it('Fuzzing 200 phản hồi HTTP lỗi (400..599) với nội dung văn bản hoặc JSON bất kỳ luôn trả về Error có mã status chuẩn', async () => {
    await fc.assert(
      fc.asyncProperty(
        fc.integer({ min: 400, max: 599 }),
        fc.string(),
        async (httpStatus, rawBody) => {
          const fetchMock = vi.fn().mockResolvedValueOnce({
            ok: false,
            status: httpStatus,
            text: async () => rawBody,
          });
          vi.stubGlobal('fetch', fetchMock);

          await expect(apiPost('/api/test-fuzz', { q: rawBody })).rejects.toMatchObject({
            status: httpStatus,
          });

          fetchMock.mockResolvedValueOnce({
            ok: true,
            status: 200,
            text: async () => rawBody,
          });
          const okResult = await apiGet('/api/test-fuzz');
          expect(okResult !== undefined).toBe(true);
        }
      ),
      { numRuns: 200 }
    );
  });
});
