import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  apiDelete,
  apiGet,
  apiPost,
  apiPut,
  clearSession,
  getSavedUser,
  getToken,
  openPrintUrl,
  ROLE_MENUS,
  ROLE_PERMISSIONS,
  saveSession,
  UserSession,
} from '../api';

// Bộ lưu trữ localStorage giả lập gọn nhẹ trên bộ nhớ cho môi trường Node của Vitest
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

describe('Tầng 1 (Frontend Unit Tests) - Menu vai trò, Quản lý phiên & HTTP Client', () => {
  const expectedRoles = ['HV', 'CB', 'TK', 'TD', 'TB', 'QL', 'LD', 'DT', 'QTDL', 'QTND'];

  beforeEach(() => {
    vi.stubGlobal('localStorage', createMemoryStorage());
    vi.restoreAllMocks();
  });

  it('Cấu hình đầy đủ menu và đặc tả phạm vi cho đúng 10 vai trò người dùng', () => {
    expect(Object.keys(ROLE_MENUS).sort()).toEqual([...expectedRoles].sort());
    expect(Object.keys(ROLE_PERMISSIONS).sort()).toEqual([...expectedRoles].sort());

    for (const role of expectedRoles) {
      expect(ROLE_MENUS[role].length).toBeGreaterThan(0);
      for (const item of ROLE_MENUS[role]) {
        expect(item.key.trim().length).toBeGreaterThan(0);
        expect(item.label.trim().length).toBeGreaterThan(0);
        expect(item.module.trim().length).toBeGreaterThan(0);
      }
    }
  });

  it('Tách biệt rõ menu chức năng giữa Học viên (HV), Quản trị dữ liệu (QTDL) và Quản trị người dùng (QTND)', () => {
    const hvKeys = ROLE_MENUS.HV.map((m) => m.key);
    const qtdlKeys = ROLE_MENUS.QTDL.map((m) => m.key);
    const qtndKeys = ROLE_MENUS.QTND.map((m) => m.key);

    expect(hvKeys).toContain('dang-ky');
    expect(hvKeys).not.toContain('quan-tri-tk');
    expect(hvKeys).not.toContain('dm-can-bo');

    expect(qtdlKeys).toContain('dm-can-bo');
    expect(qtdlKeys).toContain('danh-muc-tham-so');
    expect(qtdlKeys).not.toContain('quan-tri-tk');

    expect(qtndKeys).toContain('quan-tri-tk');
    expect(qtndKeys).not.toContain('dm-can-bo');
  });

  it('Lưu trữ, đọc lại và xóa phiên đăng nhập an toàn (kể cả khi JSON hỏng)', () => {
    const sampleUser: UserSession = {
      MaTaiKhoan: 'TK_QL01',
      TenDangNhap: 'ql.khqs',
      HoTen: 'Trịnh Xuân Bách',
      MaVaiTro: 'QL',
      TenVaiTro: 'Trợ lý Ban Quản lý KHQS',
      MaDonVi: 'HVKTQS',
      TenDonVi: 'Học viện Kỹ thuật Quân sự',
      MaCanBo: 'CB0701',
      MaHocVien: null,
    };

    expect(getToken()).toBeNull();
    expect(getSavedUser()).toBeNull();

    saveSession('jwt-sample-token', sampleUser);
    expect(getToken()).toBe('jwt-sample-token');
    expect(getSavedUser()).toEqual(sampleUser);

    // Dữ liệu JSON hỏng không làm sập ứng dụng
    localStorage.setItem('ql_nckh_user', '{json-bi-hong');
    expect(getSavedUser()).toBeNull();

    clearSession();
    expect(getToken()).toBeNull();
    expect(getSavedUser()).toBeNull();
  });

  it('Kiểm chứng đầy đủ apiPost, apiPut, apiDelete, openPrintUrl và các nhánh xử lý lỗi văn bản thô / rỗng', async () => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);

    // 1. Khi chưa đăng nhập -> không gắn Authorization nhưng luôn có Content-Type: application/json
    fetchMock.mockResolvedValueOnce({
      ok: true,
      status: 200,
      text: async () => '',
    });
    const emptyRes = await apiPost('/api/test-empty');
    expect(emptyRes).toBeNull();
    expect(fetchMock).toHaveBeenLastCalledWith(
      'http://localhost:5180/api/test-empty',
      expect.objectContaining({
        method: 'POST',
        body: '{}',
        headers: { 'Content-Type': 'application/json' },
      })
    );

    // 2. Kiểm tra apiPut có body và không có body
    fetchMock.mockResolvedValueOnce({
      ok: true,
      status: 200,
      text: async () => JSON.stringify({ updated: true }),
    });
    expect(await apiPut('/api/item/1', { name: 'NCKH' })).toEqual({ updated: true });
    expect(fetchMock).toHaveBeenLastCalledWith(
      'http://localhost:5180/api/item/1',
      expect.objectContaining({
        method: 'PUT',
        body: '{"name":"NCKH"}',
      })
    );

    fetchMock.mockResolvedValueOnce({
      ok: true,
      status: 200,
      text: async () => JSON.stringify({ updatedEmpty: true }),
    });
    await apiPut('/api/item/2');
    expect(fetchMock).toHaveBeenLastCalledWith(
      'http://localhost:5180/api/item/2',
      expect.objectContaining({ method: 'PUT', body: '{}' })
    );

    // 3. Kiểm tra apiDelete
    fetchMock.mockResolvedValueOnce({
      ok: true,
      status: 200,
      text: async () => JSON.stringify({ deleted: true }),
    });
    expect(await apiDelete('/api/item/1')).toEqual({ deleted: true });
    expect(fetchMock).toHaveBeenLastCalledWith(
      'http://localhost:5180/api/item/1',
      expect.objectContaining({ method: 'DELETE' })
    );

    // 4. Lỗi trả về dạng văn bản thuần (không phải JSON) -> lấy nguyên văn bản làm message
    fetchMock.mockResolvedValueOnce({
      ok: false,
      status: 502,
      text: async () => 'Máy chủ đang bảo trì',
    });
    await expect(apiGet('/api/plain-err')).rejects.toMatchObject({
      message: 'Máy chủ đang bảo trì',
      status: 502,
    });

    // 5. Lỗi trả về rỗng -> sinh thông báo mặc định "Lỗi HTTP <status>"
    fetchMock.mockResolvedValueOnce({
      ok: false,
      status: 503,
      text: async () => '',
    });
    await expect(apiGet('/api/empty-err')).rejects.toMatchObject({
      message: 'Lỗi HTTP 503',
      status: 503,
    });

    // 6. Kiểm tra mở cửa sổ in biểu mẫu hành chính
    const openSpy = vi.fn();
    vi.stubGlobal('window', { open: openSpy });
    openPrintUrl('/api/m6/export/tiendo');
    expect(openSpy).toHaveBeenCalledWith('http://localhost:5180/api/m6/export/tiendo', '_blank');
  });

  it('Tự động đính kèm Bearer Token vào header và chuyển mã lỗi HTTP thành ngoại lệ có status', async () => {
    const sampleUser: UserSession = {
      MaTaiKhoan: 'TK_HV01',
      TenDangNhap: 'hv.nam',
      HoTen: 'Nguyễn Hoàng Nam',
      MaVaiTro: 'HV',
      TenVaiTro: 'Học viên chủ trì',
      MaDonVi: 'CNTT59C',
      TenDonVi: 'Lớp CNTT59C',
    };
    saveSession('my-secret-jwt', sampleUser);

    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);

    fetchMock.mockResolvedValueOnce({
      ok: true,
      status: 200,
      text: async () => JSON.stringify({ ok: true, total: 3 }),
    });

    const data = await apiGet('/api/m1/registrations?maNamHoc=2025-2026');
    expect(data).toEqual({ ok: true, total: 3 });
    expect(fetchMock).toHaveBeenCalledWith(
      'http://localhost:5180/api/m1/registrations?maNamHoc=2025-2026',
      expect.objectContaining({
        method: 'GET',
        headers: expect.objectContaining({
          Authorization: 'Bearer my-secret-jwt',
        }),
      })
    );

    fetchMock.mockResolvedValueOnce({
      ok: false,
      status: 400,
      text: async () => JSON.stringify({ message: 'Dữ liệu đầu vào không hợp lệ.' }),
    });

    await expect(apiPost('/api/m1/registrations/save', {})).rejects.toMatchObject({
      message: 'Dữ liệu đầu vào không hợp lệ.',
      status: 400,
    });
  });
});
