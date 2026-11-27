import React, { useEffect, useState } from 'react';
import { Bell, ChevronRight, Home, LogOut } from 'lucide-react';
import {
  apiGet,
  apiPost,
  clearSession,
  getSavedUser,
  ROLE_MENUS,
  UserSession,
} from './api';
import { LoginPage } from './components/LoginPage';
import { MtaFooter } from './components/MtaLayoutParts';
import { AcceptanceScoringPage } from './pages/AcceptanceScoringPage';
import { TopicRegistrationPage } from './pages/TopicRegistrationPage';
import { ProgressTrackingPage } from './pages/ProgressTrackingPage';
import { AdvisorCatalogPage } from './pages/AdvisorCatalogPage';
import { M1WorkflowPage } from './pages/M1WorkflowPage';
import { M3CouncilAndReportPage } from './pages/M3CouncilAndReportPage';
import { M4RewardDssPage } from './pages/M4RewardDssPage';
import { M5AwardsAndBonusPage } from './pages/M5AwardsAndBonusPage';
import { M6ReportsAndSearchPage } from './pages/M6ReportsAndSearchPage';
import { M7SystemParamsPage } from './pages/M7SystemParamsPage';
import { M8AdminAndAuditPage } from './pages/M8AdminAndAuditPage';

export const App: React.FC = () => {
  const [user, setUser] = useState<UserSession | null>(() => getSavedUser());
  const [activeKey, setActiveKey] = useState<string>('');
  const [statusBarText, setStatusBarText] = useState<string>('Sẵn sàng · Năm học 2025–2026');
  const [notifications, setNotifications] = useState<any[]>([]);
  const [showNotif, setShowNotif] = useState(false);

  useEffect(() => {
    if (user) {
      const menus = ROLE_MENUS[user.MaVaiTro] || ROLE_MENUS['QL'];
      setActiveKey(menus[0]?.key || 'bao-cao-thong-ke');
      apiGet('/api/auth/notifications')
        .then(setNotifications)
        .catch(() => {});
    }
  }, [user]);

  if (!user) {
    return <LoginPage onLoginSuccess={(u) => setUser(u)} />;
  }

  const menus = ROLE_MENUS[user.MaVaiTro] || ROLE_MENUS['QL'];
  const currentMenu = menus.find((m) => m.key === activeKey) || menus[0];
  const unreadCount = notifications.filter((n) => !n.DaDoc).length;

  const handleLogout = () => {
    clearSession();
    setUser(null);
  };

  const renderContent = () => {
    switch (currentMenu?.key) {
      case 'nhap-diem':
        return <AcceptanceScoringPage user={user} onStatusChange={setStatusBarText} />;
      case 'dang-ky':
        return <TopicRegistrationPage user={user} onStatusChange={setStatusBarText} />;
      case 'tien-do':
        return <ProgressTrackingPage user={user} onStatusChange={setStatusBarText} />;
      case 'dm-can-bo':
        return <AdvisorCatalogPage user={user} onStatusChange={setStatusBarText} />;
      case 'de-xuat':
        return <M1WorkflowPage user={user} mode="de-xuat" onStatusChange={setStatusBarText} />;
      case 'duyet-dang-ky':
        return (
          <M1WorkflowPage user={user} mode="duyet-dang-ky" onStatusChange={setStatusBarText} />
        );
      case 'bao-cao-tk':
        return (
          <M3CouncilAndReportPage user={user} mode="bao-cao-tk" onStatusChange={setStatusBarText} />
        );
      case 'tieu-ban':
        return (
          <M3CouncilAndReportPage user={user} mode="tieu-ban" onStatusChange={setStatusBarText} />
        );
      case 'khen-thuong':
        return <M4RewardDssPage user={user} onStatusChange={setStatusBarText} />;
      case 'cong-diem':
        return <M5AwardsAndBonusPage user={user} onStatusChange={setStatusBarText} />;
      case 'bao-cao-thong-ke':
        return (
          <M6ReportsAndSearchPage
            user={user}
            mode="bao-cao-thong-ke"
            onStatusChange={setStatusBarText}
          />
        );
      case 'de-tai-cua-toi':
        return (
          <M6ReportsAndSearchPage
            user={user}
            mode="de-tai-cua-toi"
            onStatusChange={setStatusBarText}
          />
        );
      case 'danh-muc-tham-so':
        return <M7SystemParamsPage user={user} onStatusChange={setStatusBarText} />;
      case 'quan-tri-tk':
        return (
          <M8AdminAndAuditPage user={user} mode="quan-tri-tk" onStatusChange={setStatusBarText} />
        );
      case 'moc-chot':
        return (
          <M8AdminAndAuditPage user={user} mode="moc-chot" onStatusChange={setStatusBarText} />
        );
      default:
        return <ProgressTrackingPage user={user} onStatusChange={setStatusBarText} />;
    }
  };

  return (
    <div className="min-h-screen flex flex-col bg-white text-slate-900">
      {/* HEADER LIỀN KHỐI #075D3D CHUẨN CHUYÊN TRANG NGHIÊN CỨU MTA.EDU.VN */}
      <header className="sticky top-0 z-40 bg-[#075d3d] text-white shadow-[0_4px_20px_rgba(4,47,33,0.16)] no-print">
        <div className="max-w-[1380px] mx-auto px-6 lg:px-10">
          {/* Tầng tiện ích mảnh cùng nền #075d3d */}
          <div className="min-h-9 py-1.5 flex flex-wrap items-center justify-between gap-3 text-xs text-white/85 border-b border-white/10">
            <div className="flex items-center gap-3">
              <span>Cổng thông tin điện tử MTA</span>
              <span className="h-3 w-px bg-white/25 hidden sm:block" />
              <span className="hidden sm:inline">Quản lý Đề tài NCKH · Năm học 2025–2026</span>
            </div>

            <div className="flex items-center gap-3.5">
              {/* Chuông thông báo nội bộ */}
              <div className="relative">
                <button
                  type="button"
                  onClick={() => setShowNotif(!showNotif)}
                  className="inline-flex items-center gap-1.5 hover:text-[#fcbb00] focus:outline-none transition-colors"
                >
                  <Bell className="w-3.5 h-3.5" />
                  <span>Thông báo</span>
                  {unreadCount > 0 && (
                    <span className="bg-[#fcbb00] text-[#042f21] text-[10px] font-extrabold px-1.5 rounded-full">
                      {unreadCount}
                    </span>
                  )}
                </button>

                {showNotif && (
                  <div className="absolute right-0 mt-2.5 w-80 rounded-2xl bg-white text-slate-800 border border-[#E6EFEB] shadow-xl z-50 p-3.5 space-y-2 text-xs">
                    <div className="font-bold border-b border-slate-100 pb-2 text-[#075d3d] flex items-center justify-between">
                      <span>Thông báo nội bộ</span>
                      <span className="text-[11px] text-slate-400">{unreadCount} chưa đọc</span>
                    </div>
                    {notifications.length === 0 ? (
                      <div className="text-slate-500 py-3 text-center">Không có thông báo mới.</div>
                    ) : (
                      <div className="max-h-72 overflow-y-auto space-y-1.5">
                        {notifications.map((n) => (
                          <div
                            key={n.MaThongBao}
                            onClick={async () => {
                              await apiPost(`/api/auth/notifications/${n.MaThongBao}/read`);
                              setNotifications(
                                notifications.map((x) =>
                                  x.MaThongBao === n.MaThongBao ? { ...x, DaDoc: true } : x
                                )
                              );
                            }}
                            className={`p-2.5 rounded-xl border cursor-pointer transition-colors ${
                              n.DaDoc
                                ? 'bg-slate-50/70 border-slate-100 text-slate-600'
                                : 'bg-[#f0fdf4] border-[#075d3d]/25 text-slate-900'
                            }`}
                          >
                            <div className="font-semibold text-[#075d3d]">{n.TieuDe}</div>
                            <div className="text-slate-600 mt-0.5 leading-relaxed">{n.NoiDung}</div>
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                )}
              </div>

              <span className="h-3 w-px bg-white/25" />

              <span>
                <b className="text-white">{user.HoTen}</b>{' '}
                <span className="text-[#fcbb00] font-semibold">· {user.TenVaiTro}</span>
                <span className="text-white/75 hidden md:inline"> ({user.TenDonVi})</span>
              </span>

              <span className="h-3 w-px bg-white/25" />

              <button
                type="button"
                onClick={handleLogout}
                title="Đăng xuất khỏi hệ thống"
                className="inline-flex items-center gap-1.5 text-white/95 hover:text-[#fcbb00] font-semibold focus:outline-none transition-colors"
              >
                <LogOut className="w-3.5 h-3.5" />
                <span>Đăng xuất</span>
              </button>
            </div>
          </div>

          {/* Tầng chính: Logo đặt trực tiếp + Tên Học viện bên trái, Menu chữ in đậm cùng 1 hàng bên phải */}
          <div className="py-2.5 flex items-center justify-between gap-4">
            <div
              onClick={() => setActiveKey(menus[0]?.key || '')}
              className="flex items-center gap-3 shrink-0 cursor-pointer"
            >
              <img
                src="/logo-mta.png"
                alt="Logo Học viện Kỹ thuật Quân sự"
                className="w-14 h-14 object-contain"
              />
              <div>
                <div className="text-sm xl:text-base font-bold tracking-wide uppercase text-white leading-snug">
                  HỌC VIỆN KỸ THUẬT QUÂN SỰ
                </div>
                <div className="text-[10.5px] xl:text-xs font-bold tracking-wider uppercase text-[#fcbb00] mt-0.5">
                  MILITARY TECHNICAL ACADEMY
                </div>
              </div>
            </div>

            <nav className="flex items-center gap-0.5 xl:gap-1.5 overflow-x-auto whitespace-nowrap">
              <button
                type="button"
                onClick={() => setActiveKey(menus[0]?.key || '')}
                title="Về màn hình chính của vai trò"
                className="p-2 text-[#fcbb00] hover:text-white focus:outline-none transition-colors shrink-0"
              >
                <Home className="w-4 h-4" />
              </button>

              {menus.map((m) => {
                const isActive = m.key === currentMenu?.key;
                return (
                  <button
                    key={m.key}
                    type="button"
                    onClick={() => setActiveKey(m.key)}
                    className={`relative px-2 xl:px-2.5 py-2 text-[13px] xl:text-sm font-bold whitespace-nowrap shrink-0 focus:outline-none transition-colors ${
                      isActive
                        ? 'text-[#fcbb00] after:content-[""] after:absolute after:left-2 after:right-2 after:bottom-0.5 after:h-[2.5px] after:rounded-full after:bg-[#fcbb00]'
                        : 'text-white hover:text-[#fcbb00]'
                    }`}
                  >
                    {m.label}
                  </button>
                );
              })}
            </nav>
          </div>
        </div>
      </header>

      {/* DẢI BREADCRUMB 1 DÒNG GỌN THOÁNG + TIÊU ĐỀ CHUYÊN MỤC LỚN CHUẨN TRANG CON MTA.EDU.VN */}
      <div className="max-w-[1380px] w-full mx-auto px-6 lg:px-10 pt-5 no-print">
        <div className="rounded-xl bg-[#EEF5F1] px-4 py-2.5 flex flex-wrap items-center justify-between gap-2 text-xs text-slate-600">
          <div className="flex items-center gap-1.5">
            <Home className="w-3.5 h-3.5 text-[#075d3d] shrink-0" />
            <span>Trang chủ</span>
            <ChevronRight className="w-3.5 h-3.5 text-slate-400 shrink-0" />
            <span>{currentMenu?.module}</span>
            <ChevronRight className="w-3.5 h-3.5 text-slate-400 shrink-0" />
            <span className="font-semibold text-[#075d3d]">
              {currentMenu?.fullTitle || currentMenu?.label}
            </span>
          </div>

          <span className="text-slate-600">
            Đơn vị công tác: <b className="text-[#075d3d]">{user.TenDonVi}</b>
          </span>
        </div>

        {/* Tiêu đề trang đầy đủ có vạch dọc vàng #fcbb00 chuẩn FEATURED NEWS của mta.edu.vn */}
        <div className="mt-5 mb-5 flex flex-wrap items-end justify-between gap-3">
          <h1 className="text-xl md:text-2xl font-bold uppercase tracking-tight text-[#075d3d] border-l-4 border-[#fcbb00] pl-3.5 leading-tight">
            {currentMenu?.fullTitle || currentMenu?.label}
          </h1>
          <div className="flex items-center gap-2 text-xs text-slate-500">
            <span className="w-2 h-2 rounded-full bg-[#075d3d] shrink-0" />
            <span>{statusBarText}</span>
          </div>
        </div>
      </div>

      {/* KHÔNG GIAN NGHIỆP VỤ CHÍNH TRÊN NỀN TRẮNG TINH (#FFFFFF) */}
      <main className="flex-1 max-w-[1380px] w-full mx-auto px-6 lg:px-10 pb-4">
        {renderContent()}
      </main>

      <MtaFooter accountNote={`Tài khoản: ${user.TenDangNhap}`} />
    </div>
  );
};
