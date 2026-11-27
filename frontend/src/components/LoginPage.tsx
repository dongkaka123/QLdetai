import React, { useState } from 'react';
import { LogIn, AlertCircle, Lock, User, Calendar } from 'lucide-react';
import { apiPost, saveSession, UserSession } from '../api';
import { MtaFooter } from './MtaLayoutParts';

interface Props {
  onLoginSuccess: (user: UserSession) => void;
}

const MILESTONE_SCHEDULE = [
  {
    period: 'Tháng 08 – 09/2025',
    category: 'ĐỀ XUẤT & ĐĂNG KÝ ĐỀ TÀI',
    title:
      'Các Bộ môn, Khoa/Viện xét chọn danh mục đề xuất; học viên lập nhóm đăng ký thực hiện và Phòng KHQS trình ký Quyết định phê duyệt.',
  },
  {
    period: 'Tháng 12/2025 & 03/2026',
    category: 'KIỂM TRA TIẾN ĐỘ ĐỢT 1 & ĐỢT 2',
    title:
      'Nhóm nghiên cứu nộp báo cáo khối lượng thực hiện trực tuyến; cán bộ hướng dẫn xác nhận nhận xét và tổng hợp tình hình toàn Học viện.',
  },
  {
    period: 'Tháng 04/2026',
    category: 'NGHIỆM THU & HỘI NGHỊ KHOA HỌC',
    title:
      'Nộp báo cáo tổng kết, sản phẩm nghiên cứu; thành lập các tiểu ban chấm nghiệm thu và biên tập Kỷ yếu Hội nghị NCKH học viên, sinh viên.',
  },
  {
    period: 'Tháng 05 – 06/2026',
    category: 'KHEN THƯỞNG, DỰ GIẢI & CỘNG ĐIỂM',
    title:
      'Xét khen thưởng cấp Học viện, đề cử tham dự các giải thưởng KH&CN và xác nhận Quyết định cộng điểm học phần gửi Phòng Đào tạo.',
  },
];

export const LoginPage: React.FC<Props> = ({ onLoginSuccess }) => {
  const [tenDangNhap, setTenDangNhap] = useState('');
  const [matKhau, setMatKhau] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  const onSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      const res = await apiPost('/api/auth/login', {
        TenDangNhap: tenDangNhap,
        MatKhau: matKhau,
      });
      saveSession(res.token, res.user);
      onLoginSuccess(res.user);
    } catch (err: any) {
      setError(err.message || 'Đăng nhập thất bại');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-white flex flex-col">
      {/* HEADER HỌC VIỆN GỌN CHUẨN CỔNG NỘI BỘ MTA */}
      <header className="bg-[#075d3d] text-white shadow-[0_4px_20px_rgba(4,47,33,0.14)]">
        <div className="max-w-[1380px] mx-auto px-6 lg:px-10">
          <div className="h-9 flex items-center justify-between text-xs text-white/85 border-b border-white/10">
            <div className="flex items-center gap-3">
              <span>Cổng thông tin điện tử MTA</span>
              <span className="h-3 w-px bg-white/25" />
              <span>Phòng Khoa học Quân sự</span>
            </div>
            <span className="font-semibold text-[#fcbb00]">Năm học 2025–2026</span>
          </div>

          <div className="py-3.5 flex flex-wrap items-center justify-between gap-4">
            <div className="flex items-center gap-3.5">
              <img
                src="/logo-mta.png"
                alt="Logo Học viện Kỹ thuật Quân sự"
                className="w-14 h-14 object-contain"
              />
              <div>
                <div className="text-base font-bold tracking-wide uppercase text-white leading-snug">
                  HỌC VIỆN KỸ THUẬT QUÂN SỰ
                </div>
                <div className="text-xs font-bold tracking-wider uppercase text-[#fcbb00] mt-0.5">
                  MILITARY TECHNICAL ACADEMY
                </div>
              </div>
            </div>

            <div className="flex items-center gap-4">
              <div className="hidden sm:block text-right">
                <div className="text-sm font-bold uppercase tracking-wide text-white">
                  Hệ thống Quản lý Đề tài NCKH Học viên, Sinh viên
                </div>
                <div className="text-xs text-[#ffd236]">Ban Quản lý Khoa học Quân sự</div>
              </div>
              <img
                src="/logo-mta-60.png"
                alt="Kỷ niệm 60 năm Học viện KTQS"
                className="h-12 w-auto object-contain hidden md:block"
              />
            </div>
          </div>
        </div>
      </header>

      {/* NỘI DUNG CHÍNH GỌN TRONG MỘT KHUNG NHÌN: ĐĂNG NHẬP & KẾ HOẠCH NĂM HỌC */}
      <main className="flex-1 max-w-[1380px] w-full mx-auto px-6 lg:px-10 py-10 grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
        {/* Cột trái: Biểu mẫu đăng nhập */}
        <div className="lg:col-span-5 space-y-4">
          <h1 className="text-xl font-bold uppercase tracking-tight text-[#075d3d] border-l-4 border-[#fcbb00] pl-3.5">
            Đăng nhập hệ thống
          </h1>

          <div className="ui-card p-6">
            <p className="text-xs text-slate-500 mb-5 leading-relaxed">
              Sử dụng tài khoản nội bộ được cấp cho học viên, giảng viên hướng dẫn và cán bộ quản
              lý các cấp.
            </p>

            {error && (
              <div className="ui-alert-error mb-4">
                <AlertCircle className="w-4 h-4 mt-0.5 shrink-0 text-rose-600" />
                <span>{error}</span>
              </div>
            )}

            <form onSubmit={onSubmit} className="space-y-4">
              <div>
                <label htmlFor="login-username" className="ui-label">
                  Tên đăng nhập
                </label>
                <div className="relative">
                  <User className="w-4 h-4 text-slate-400 absolute left-3.5 top-2.5" />
                  <input
                    id="login-username"
                    type="text"
                    required
                    value={tenDangNhap}
                    onChange={(e) => setTenDangNhap(e.target.value)}
                    className="ui-input pl-10"
                    placeholder="Nhập tên đăng nhập..."
                  />
                </div>
              </div>

              <div>
                <label htmlFor="login-password" className="ui-label">
                  Mật khẩu
                </label>
                <div className="relative">
                  <Lock className="w-4 h-4 text-slate-400 absolute left-3.5 top-2.5" />
                  <input
                    id="login-password"
                    type="password"
                    required
                    value={matKhau}
                    onChange={(e) => setMatKhau(e.target.value)}
                    className="ui-input pl-10"
                    placeholder="Nhập mật khẩu..."
                  />
                </div>
              </div>

              <button type="submit" disabled={loading} className="ui-btn-primary w-full py-2.5">
                <LogIn className="w-4 h-4" />
                {loading ? 'Đang xác thực...' : 'Đăng nhập'}
              </button>
            </form>

            <div className="mt-5 pt-4 border-t border-slate-100 text-xs text-slate-500 leading-relaxed">
              Hỗ trợ cấp mới hoặc khôi phục mật khẩu: Phòng Khoa học Quân sự (Điện thoại:{' '}
              <b className="text-slate-700">069.515200</b>).
            </div>
          </div>
        </div>

        {/* Cột phải: Thông báo & Kế hoạch hoạt động NCKH năm học */}
        <div className="lg:col-span-7 space-y-4">
          <div className="flex flex-wrap items-baseline justify-between gap-2">
            <h2 className="text-xl font-bold uppercase tracking-tight text-[#075d3d] border-l-4 border-[#fcbb00] pl-3.5">
              Kế hoạch hoạt động NCKH năm học 2025–2026
            </h2>
            <span className="text-xs font-medium text-slate-500">Phòng Khoa học Quân sự</span>
          </div>

          <div className="ui-card divide-y divide-slate-100">
            {MILESTONE_SCHEDULE.map((item) => (
              <div key={item.category} className="p-5 hover:bg-[#f0fdf4]/40 transition-colors">
                <div className="flex flex-wrap items-center justify-between gap-2 mb-1.5">
                  <span className="text-xs font-bold uppercase tracking-wide text-[#075d3d] border-l-2 border-[#fcbb00] pl-2.5">
                    {item.category}
                  </span>
                  <span className="inline-flex items-center gap-1.5 text-xs text-slate-500">
                    <Calendar className="w-3.5 h-3.5 text-[#075d3d]" />
                    {item.period}
                  </span>
                </div>
                <p className="text-sm text-slate-700 leading-relaxed pl-3">{item.title}</p>
              </div>
            ))}
          </div>
        </div>
      </main>

      <MtaFooter />
    </div>
  );
};
