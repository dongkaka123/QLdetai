export interface UserSession {
  MaTaiKhoan: string;
  TenDangNhap: string;
  HoTen: string;
  MaVaiTro: string;
  TenVaiTro: string;
  MaDonVi: string;
  TenDonVi: string;
  MaCanBo?: string | null;
  MaHocVien?: string | null;
}

export interface MenuItem {
  key: string;
  label: string;
  fullTitle?: string;
  module: string;
}

export const ROLE_MENUS: Record<string, MenuItem[]> = {
  HV: [
    { key: 'dang-ky', label: 'Đăng ký đề tài', fullTitle: 'Đăng ký thực hiện đề tài NCKH', module: 'Đề xuất & Đăng ký' },
    { key: 'de-tai-cua-toi', label: 'Đề tài của tôi', fullTitle: 'Danh mục đề tài của tôi', module: 'Tra cứu đề tài' },
    { key: 'tien-do', label: 'Nộp tiến độ', fullTitle: 'Báo cáo tiến độ thực hiện đề tài', module: 'Theo dõi tiến độ' },
    { key: 'bao-cao-tk', label: 'Báo cáo tổng kết', fullTitle: 'Nộp báo cáo tổng kết & Sản phẩm khoa học', module: 'Nghiệm thu đề tài' },
    { key: 'cong-diem', label: 'Cộng điểm', fullTitle: 'Đơn đề nghị cộng điểm học phần', module: 'Giải thưởng & Cộng điểm' },
  ],
  CB: [
    { key: 'de-xuat', label: 'Đề xuất đề tài', fullTitle: 'Đề xuất danh mục đề tài nghiên cứu mới', module: 'Đề xuất & Đăng ký' },
    { key: 'de-tai-cua-toi', label: 'Đề tài hướng dẫn', fullTitle: 'Danh sách đề tài đang hướng dẫn', module: 'Tra cứu đề tài' },
    { key: 'tien-do', label: 'Xác nhận tiến độ', fullTitle: 'Theo dõi & Xác nhận tiến độ hướng dẫn', module: 'Theo dõi tiến độ' },
    { key: 'bao-cao-tk', label: 'Xác nhận báo cáo', fullTitle: 'Xác nhận báo cáo tổng kết đề tài', module: 'Nghiệm thu đề tài' },
  ],
  TK: [
    { key: 'de-xuat', label: 'Đề xuất khoa', fullTitle: 'Xét chọn danh mục đề tài đề xuất của Khoa, Viện', module: 'Đề xuất & Đăng ký' },
    { key: 'duyet-dang-ky', label: 'Phiếu đăng ký', fullTitle: 'Tiếp nhận & Thẩm định phiếu đăng ký đề tài', module: 'Đề xuất & Đăng ký' },
    { key: 'tien-do', label: 'Tiến độ khoa', fullTitle: 'Theo dõi tiến độ thực hiện đề tài toàn Khoa', module: 'Theo dõi tiến độ' },
    { key: 'tieu-ban', label: 'Tiểu ban', fullTitle: 'Quản lý Tiểu ban nghiệm thu & Kỷ yếu hội nghị', module: 'Nghiệm thu đề tài' },
    { key: 'khen-thuong', label: 'Khen thưởng', fullTitle: 'Đề xuất khen thưởng NCKH cấp Khoa, Viện', module: 'Thi đua & Khen thưởng' },
    { key: 'cong-diem', label: 'Cộng điểm', fullTitle: 'Xét duyệt giải thưởng & Quyết định cộng điểm', module: 'Giải thưởng & Cộng điểm' },
    { key: 'bao-cao-thong-ke', label: 'Báo cáo', fullTitle: 'Báo cáo thống kê & Tra cứu đề tài NCKH', module: 'Báo cáo & Thống kê' },
  ],
  TD: [
    { key: 'duyet-dang-ky', label: 'Xác nhận đăng ký', fullTitle: 'Xác nhận tư cách học viên đăng ký đề tài', module: 'Đề xuất & Đăng ký' },
    { key: 'khen-thuong', label: 'Rà soát rèn luyện', fullTitle: 'Rà soát kỷ luật, học tập & Đề xuất khen thưởng', module: 'Thi đua & Khen thưởng' },
    { key: 'tien-do', label: 'Tiến độ đơn vị', fullTitle: 'Theo dõi tiến độ NCKH theo Tiểu đoàn, Hệ', module: 'Theo dõi tiến độ' },
    { key: 'bao-cao-thong-ke', label: 'Báo cáo đơn vị', fullTitle: 'Thống kê kết quả NCKH của đơn vị quản lý', module: 'Báo cáo & Thống kê' },
  ],
  TB: [
    { key: 'nhap-diem', label: 'Nhập điểm nghiệm thu', fullTitle: 'Nhập điểm đánh giá & Chốt biên bản nghiệm thu', module: 'Nghiệm thu đề tài' },
    { key: 'tieu-ban', label: 'Tiểu ban & Kỷ yếu', fullTitle: 'Danh sách thành viên Tiểu ban & Đề tài phân công', module: 'Nghiệm thu đề tài' },
    { key: 'bao-cao-tk', label: 'Hồ sơ báo cáo', fullTitle: 'Kho báo cáo tổng kết & Sản phẩm đề tài', module: 'Nghiệm thu đề tài' },
  ],
  QL: [
    { key: 'duyet-dang-ky', label: 'Thẩm định', fullTitle: 'Thẩm định phiếu đăng ký & Quyết định phê duyệt', module: 'Đề xuất & Đăng ký' },
    { key: 'tien-do', label: 'Tiến độ', fullTitle: 'Theo dõi tiến độ & Quyết định điều chỉnh đề tài', module: 'Theo dõi tiến độ' },
    { key: 'nhap-diem', label: 'Nghiệm thu', fullTitle: 'Tổng hợp điểm đánh giá & Biên bản nghiệm thu', module: 'Nghiệm thu đề tài' },
    { key: 'tieu-ban', label: 'Tiểu ban', fullTitle: 'Quản lý Tiểu ban nghiệm thu & Kỷ yếu hội nghị', module: 'Nghiệm thu đề tài' },
    { key: 'khen-thuong', label: 'Khen thưởng', fullTitle: 'Đối chiếu & Xét duyệt khen thưởng NCKH năm học', module: 'Thi đua & Khen thưởng' },
    { key: 'cong-diem', label: 'Cộng điểm', fullTitle: 'Quản lý giải thưởng KH&CN & Xác nhận cộng điểm', module: 'Giải thưởng & Cộng điểm' },
    { key: 'bao-cao-thong-ke', label: 'Báo cáo', fullTitle: 'Báo cáo tổng hợp năm học & Tra cứu đề tài', module: 'Báo cáo & Thống kê' },
    { key: 'moc-chot', label: 'Mốc chốt', fullTitle: 'Quản lý mốc chốt dữ liệu & Nhật ký hệ thống', module: 'Quản trị hệ thống' },
  ],
  LD: [
    { key: 'bao-cao-thong-ke', label: 'Báo cáo & Tra cứu', fullTitle: 'Tổng hợp báo cáo thống kê NCKH toàn Học viện', module: 'Báo cáo & Thống kê' },
    { key: 'tien-do', label: 'Tiến độ toàn viện', fullTitle: 'Bảng theo dõi tiến độ thực hiện đề tài toàn Học viện', module: 'Theo dõi tiến độ' },
    { key: 'khen-thuong', label: 'Đối chiếu khen thưởng', fullTitle: 'Bảng đối chiếu đề xuất khen thưởng toàn Học viện', module: 'Thi đua & Khen thưởng' },
    { key: 'moc-chot', label: 'Mốc chốt & Nhật ký', fullTitle: 'Giám sát mốc chốt dữ liệu & Nhật ký hệ thống', module: 'Quản trị hệ thống' },
  ],
  DT: [
    { key: 'cong-diem', label: 'Cộng điểm học phần', fullTitle: 'Tiếp nhận Quyết định cộng điểm học phần từ NCKH', module: 'Giải thưởng & Cộng điểm' },
    { key: 'bao-cao-thong-ke', label: 'Tra cứu đề tài', fullTitle: 'Tra cứu danh mục đề tài NCKH học viên, sinh viên', module: 'Tra cứu đề tài' },
  ],
  QTDL: [
    { key: 'dm-can-bo', label: 'Cán bộ hướng dẫn', fullTitle: 'Quản lý danh mục Cán bộ hướng dẫn khoa học', module: 'Danh mục & Tham số' },
    { key: 'danh-muc-tham-so', label: 'Tham số năm học', fullTitle: 'Quản lý Đơn vị, Học viên & Cấu hình quy định năm học', module: 'Danh mục & Tham số' },
    { key: 'moc-chot', label: 'Sao lưu & Nhật ký', fullTitle: 'Sao lưu dự phòng dữ liệu & Nhật ký hệ thống', module: 'Quản trị hệ thống' },
  ],
  QTND: [
    { key: 'quan-tri-tk', label: 'Tài khoản & Vai trò', fullTitle: 'Quản trị tài khoản cá nhân & Phân quyền người dùng', module: 'Quản trị hệ thống' },
    { key: 'moc-chot', label: 'Mốc chốt & Nhật ký', fullTitle: 'Giám sát mốc chốt & Nhật ký truy cập hệ thống', module: 'Quản trị hệ thống' },
  ],
};

export interface RolePermissionSpec {
  modules: string;
  scope: string;
  allowed: string;
  restricted: string;
}

export const ROLE_PERMISSIONS: Record<string, RolePermissionSpec> = {
  HV: {
    modules: 'Đăng ký, Tiến độ, Nghiệm thu, Cộng điểm',
    scope: 'Cá nhân & đề tài tham gia',
    allowed: 'Đăng ký đề tài, xóa bản nháp của mình, nộp tiến độ, nộp báo cáo tổng kết, gửi đơn cộng điểm',
    restricted: 'Không sửa/xóa phiếu đã nộp; không xem hồ sơ nhóm khác hoặc tài liệu mật ngoài nhóm',
  },
  CB: {
    modules: 'Đề xuất, Tiến độ, Nghiệm thu, Tra cứu',
    scope: 'Đề tài trực tiếp hướng dẫn',
    allowed: 'Đề xuất đề tài mới, xác nhận khối lượng & nhận xét tiến độ, xác nhận báo cáo tổng kết',
    restricted: 'Không phê duyệt cấp mã, không chấm biên bản ngoài tiểu ban, không sửa danh mục dùng chung',
  },
  TD: {
    modules: 'Đăng ký, Tiến độ, Khen thưởng, Báo cáo',
    scope: 'Các Đại đội, Lớp thuộc Tiểu đoàn / Hệ',
    allowed: 'Xác nhận tư cách học viên đăng ký, rà soát rèn luyện & học tập, đề xuất khen thưởng tập thể',
    restricted: 'Không tiếp nhận chuyên môn cấp Khoa, không truy cập dữ liệu Tiểu đoàn khác',
  },
  TK: {
    modules: 'Đề xuất, Đăng ký, Tiến độ, Tiểu ban, Khen thưởng',
    scope: 'Khoa / Viện chủ trì & Bộ môn trực thuộc',
    allowed: 'Xét chọn danh mục đề xuất, tiếp nhận phiếu đăng ký, lập tiểu ban, đề xuất khen thưởng, lập QĐ cộng điểm Khoa',
    restricted: 'Không truy cập dữ liệu Khoa khác, không mở tệp mật ngoài thẩm quyền, không khóa/mở mốc chốt',
  },
  TB: {
    modules: 'Chấm nghiệm thu, Tiểu ban & Hồ sơ báo cáo',
    scope: 'Đề tài thuộc Tiểu ban được phân công',
    allowed: 'Nhập điểm 6 tiêu chí, in biên bản, đính kèm bản quét có chữ ký, chốt biên bản nghiệm thu',
    restricted: 'Sau khi chốt biên bản tự chuyển chế độ chỉ đọc; muốn chỉnh sửa phải có phê duyệt mở khóa của Phòng KHQS',
  },
  QL: {
    modules: 'Toàn bộ quy trình NCKH & Khóa mốc chốt',
    scope: 'Toàn Học viện (cơ quan thường trực KHQS)',
    allowed: 'Thẩm định & lập QĐ phê duyệt cấp mã đề tài, QĐ điều chỉnh, xét duyệt khen thưởng, xác nhận cộng điểm, khóa/mở mốc chốt',
    restricted: 'Không cấp tài khoản người dùng và không sửa danh mục gốc / tham số cấu hình hệ thống',
  },
  LD: {
    modules: 'Báo cáo tổng hợp, Tiến độ, Khen thưởng, Nhật ký',
    scope: 'Toàn Học viện (chế độ Giám sát – Chỉ đọc)',
    allowed: 'Xem và kết xuất báo cáo tổng hợp năm học, bảng tiến độ, đối chiếu khen thưởng và nhật ký hệ thống',
    restricted: 'Hoàn toàn chỉ đọc; không trực tiếp thêm, sửa, xóa hồ sơ tác nghiệp',
  },
  DT: {
    modules: 'Cộng điểm học phần & Tra cứu đề tài',
    scope: 'Quyết định cộng điểm đã được KHQS xác nhận',
    allowed: 'Tiếp nhận danh sách Quyết định cộng điểm học phần hợp lệ để cập nhật điểm học vụ và tra cứu đề tài',
    restricted: 'Không xem các đơn đề nghị chưa được Phòng KHQS xác nhận; không can thiệp quy trình NCKH',
  },
  QTDL: {
    modules: 'Danh mục dùng chung, Tham số năm học, Sao lưu',
    scope: 'Danh mục nền & cấu hình quy định năm học',
    allowed: 'Quản lý danh mục Đơn vị, Cán bộ hướng dẫn, Học viên, cấu hình ngưỡng quy định năm học và sao lưu dự phòng',
    restricted: 'Không cấp quyền tài khoản người dùng và không can thiệp chấm điểm / xét duyệt đề tài',
  },
  QTND: {
    modules: 'Tài khoản người dùng, Phân quyền, Nhật ký',
    scope: 'Tài khoản cá nhân & vai trò theo đơn vị',
    allowed: 'Tạo tài khoản, gán vai trò kèm phạm vi đơn vị, mở khóa tài khoản tạm khóa, tra cứu nhật ký truy cập',
    restricted: 'Không chỉnh sửa danh mục chuyên môn / tham số năm học và không can thiệp dữ liệu đề tài',
  },
};

const API_BASE = 'http://localhost:5180';

export function getToken(): string | null {
  return localStorage.getItem('ql_nckh_token');
}

export function getSavedUser(): UserSession | null {
  const raw = localStorage.getItem('ql_nckh_user');
  if (!raw) return null;
  try {
    return JSON.parse(raw) as UserSession;
  } catch {
    return null;
  }
}

export function saveSession(token: string, user: UserSession) {
  localStorage.setItem('ql_nckh_token', token);
  localStorage.setItem('ql_nckh_user', JSON.stringify(user));
}

export function clearSession() {
  localStorage.removeItem('ql_nckh_token');
  localStorage.removeItem('ql_nckh_user');
}

async function requestJson<T = any>(path: string, options: RequestInit = {}): Promise<T> {
  const token = getToken();
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(options.headers as Record<string, string> | undefined),
  };
  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
  }

  const res = await fetch(`${API_BASE}${path}`, { ...options, headers });
  const text = await res.text();
  let data: any = null;
  try {
    data = text ? JSON.parse(text) : null;
  } catch {
    data = { message: text };
  }

  if (!res.ok) {
    const err: any = new Error(data?.message || `Lỗi HTTP ${res.status}`);
    err.status = res.status;
    err.payload = data;
    throw err;
  }
  return data as T;
}

export const apiGet = <T = any>(path: string) => requestJson<T>(path, { method: 'GET' });
export const apiPost = <T = any>(path: string, body?: any) =>
  requestJson<T>(path, { method: 'POST', body: JSON.stringify(body ?? {}) });
export const apiPut = <T = any>(path: string, body?: any) =>
  requestJson<T>(path, { method: 'PUT', body: JSON.stringify(body ?? {}) });
export const apiDelete = <T = any>(path: string) => requestJson<T>(path, { method: 'DELETE' });

export function openPrintUrl(path: string) {
  window.open(`${API_BASE}${path}`, '_blank');
}
