import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  DatabaseBackup,
  History,
  Lock,
  Unlock,
  UserPlus,
} from 'lucide-react';
import { apiGet, apiPost, UserSession } from '../api';

interface Props {
  user: UserSession;
  mode: 'quan-tri-tk' | 'moc-chot';
  onStatusChange: (s: string) => void;
}

export const M8AdminAndAuditPage: React.FC<Props> = ({ user, mode, onStatusChange }) => {
  const [accountsData, setAccountsData] = useState<any | null>(null);
  const [milestones, setMilestones] = useState<any[]>([]);
  const [logs, setLogs] = useState<any[]>([]);
  const [unlockReasons, setUnlockReasons] = useState<Record<string, string>>({});
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const [maTK, setMaTK] = useState('TK_CB99');
  const [tenDN, setTenDN] = useState('cb.moi');
  const [maVaiTro, setMaVaiTro] = useState('CB');
  const [maDonVi, setMaDonVi] = useState('V4');

  const loadAll = async () => {
    const [mc, nk] = await Promise.all([
      apiGet('/api/m8/milestones?maNamHoc=2025-2026'),
      apiGet('/api/m8/audit-logs?top=60'),
    ]);
    setMilestones(mc);
    setLogs(nk);
    if (mode === 'quan-tri-tk' || user.MaVaiTro === 'QTND') {
      const acc = await apiGet('/api/m8/accounts');
      setAccountsData(acc);
      if (mode === 'quan-tri-tk') {
        onStatusChange(
          `Quản trị phân quyền hệ thống · Tổng số ${acc.TaiKhoans?.length || 0} tài khoản người dùng`
        );
        return;
      }
    }
    onStatusChange(
      `Quản trị an toàn hệ thống · Hiển thị ${nk.length} bản ghi nhật ký gần nhất`
    );
  };

  useEffect(() => {
    loadAll();
  }, [mode]);

  const handleLockMilestone = async (loaiMoc: string) => {
    setFeedback(null);
    try {
      const res = await apiPost('/api/m8/milestones/lock', {
        MaNamHoc: '2025-2026',
        LoaiMoc: loaiMoc,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadAll();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleUnlockMilestone = async (loaiMoc: string) => {
    setFeedback(null);
    try {
      const res = await apiPost('/api/m8/milestones/unlock', {
        MaNamHoc: '2025-2026',
        LoaiMoc: loaiMoc,
        LyDoMoKhoa: unlockReasons[loaiMoc] || '',
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadAll();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleBackup = async () => {
    try {
      const res = await apiPost('/api/m8/backup');
      setFeedback({ type: 'ok', text: res.message });
      await loadAll();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleCreateAccount = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await apiPost('/api/m8/accounts', {
        MaTaiKhoan: maTK,
        TenDangNhap: tenDN,
        MatKhau: '123456',
        MaVaiTro: maVaiTro,
        MaDonVi: maDonVi,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadAll();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  return (
    <div className="space-y-5">
      {feedback && (
        <div className={feedback.type === 'ok' ? 'ui-alert-success' : 'ui-alert-error'}>
          {feedback.type === 'ok' ? (
            <CheckCircle2 className="w-5 h-5 text-emerald-600 shrink-0 mt-0.5" />
          ) : (
            <AlertTriangle className="w-5 h-5 text-rose-600 shrink-0 mt-0.5" />
          )}
          <span className="font-medium">{feedback.text}</span>
        </div>
      )}

      {mode === 'quan-tri-tk' && accountsData && (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
          <form onSubmit={handleCreateAccount} className="lg:col-span-4 ui-card p-5 space-y-4">
            <h3 className="ui-section-title border-b border-slate-100 pb-3">
              <UserPlus className="w-4 h-4 text-[#075d3d]" />
              Cấp Tài khoản &amp; Phân quyền vai trò người dùng
            </h3>
            <div>
              <label className="ui-label">Mã tài khoản</label>
              <input
                type="text"
                required
                value={maTK}
                onChange={(e) => setMaTK(e.target.value)}
                className="ui-input font-mono"
              />
            </div>
            <div>
              <label className="ui-label">Tên đăng nhập</label>
              <input
                type="text"
                required
                value={tenDN}
                onChange={(e) => setTenDN(e.target.value)}
                className="ui-input"
              />
            </div>
            <div>
              <label className="ui-label">Vai trò người dùng</label>
              <select
                value={maVaiTro}
                onChange={(e) => setMaVaiTro(e.target.value)}
                className="ui-select"
              >
                {accountsData.VaiTros.map((v: any) => (
                  <option key={v.MaVaiTro} value={v.MaVaiTro}>
                    {v.MaVaiTro} – {v.TenVaiTro}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="ui-label">Phạm vi Đơn vị</label>
              <select
                value={maDonVi}
                onChange={(e) => setMaDonVi(e.target.value)}
                className="ui-select"
              >
                {accountsData.DonVis.map((d: any) => (
                  <option key={d.MaDonVi} value={d.MaDonVi}>
                    {d.MaDonVi} – {d.TenDonVi}
                  </option>
                ))}
              </select>
            </div>
            <button type="submit" className="ui-btn-primary w-full">
              Lưu Tài khoản &amp; Cấp quyền
            </button>
          </form>

          <div className="lg:col-span-8 ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                Danh sách Tài khoản cá nhân ({accountsData.TaiKhoans.length})
              </h3>
            </div>
            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    <th>Mã TK</th>
                    <th>Đăng nhập</th>
                    <th>Họ và tên</th>
                    <th>Vai trò &amp; Phạm vi</th>
                    <th className="text-center">Nhập sai</th>
                  </tr>
                </thead>
                <tbody>
                  {accountsData.TaiKhoans.map((tk: any) => (
                    <tr key={`${tk.MaTaiKhoan}_${tk.MaVaiTro}`}>
                      <td className="font-mono text-xs">{tk.MaTaiKhoan}</td>
                      <td className="font-mono font-bold text-slate-900">{tk.TenDangNhap}</td>
                      <td className="font-medium">{tk.HoTen}</td>
                      <td>
                        <span className="ui-badge-info mr-1.5">{tk.MaVaiTro}</span>
                        <span className="text-xs text-slate-500">{tk.TenDonVi}</span>
                      </td>
                      <td className="text-center text-xs">{tk.SoLanDangNhapSai}/5</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* Bảng Mốc chốt dữ liệu */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            <Lock className="w-4 h-4 text-[#075d3d]" />
            Quản lý Mốc chốt dữ liệu năm học 2025–2026
          </h3>
          {(user.MaVaiTro === 'QTDL' || user.MaVaiTro === 'QL') && (
            <button type="button" onClick={handleBackup} className="ui-btn-secondary text-xs">
              <DatabaseBackup className="w-4 h-4" /> Sao lưu trước mốc chốt
            </button>
          )}
        </div>

        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th>Loại mốc chốt</th>
                <th className="text-center">Trạng thái</th>
                <th>Lý do mở khóa gần nhất</th>
                {user.MaVaiTro === 'QL' && <th>Thao tác Khóa / Mở khóa (Ban QLKHQS)</th>}
              </tr>
            </thead>
            <tbody>
              {milestones.map((m) => (
                <tr key={m.LoaiMoc}>
                  <td className="font-mono font-bold text-slate-900">{m.LoaiMoc}</td>
                  <td className="text-center">
                    <span
                      className={
                        m.TrangThai === 'Đã khóa' ? 'ui-badge-danger' : 'ui-badge-success'
                      }
                    >
                      {m.TrangThai}
                    </span>
                  </td>
                  <td className="text-xs">{m.LyDoMoKhoa || '–'}</td>
                  {user.MaVaiTro === 'QL' && (
                    <td>
                      {m.TrangThai === 'Mở' ? (
                        <button
                          type="button"
                          onClick={() => handleLockMilestone(m.LoaiMoc)}
                          className="ui-btn-danger py-1.5 px-3 text-xs"
                        >
                          <Lock className="w-3.5 h-3.5" /> Khóa chốt mốc này
                        </button>
                      ) : (
                        <div className="flex gap-2">
                          <input
                            type="text"
                            value={unlockReasons[m.LoaiMoc] || ''}
                            onChange={(e) =>
                              setUnlockReasons({
                                ...unlockReasons,
                                [m.LoaiMoc]: e.target.value,
                              })
                            }
                            placeholder="Nhập lý do mở khóa..."
                            className="ui-input text-xs py-1.5"
                          />
                          <button
                            type="button"
                            onClick={() => handleUnlockMilestone(m.LoaiMoc)}
                            className="ui-btn-primary py-1.5 px-3 text-xs shrink-0"
                          >
                            <Unlock className="w-3.5 h-3.5" /> Mở khóa
                          </button>
                        </div>
                      )}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* Nhật ký bất biến */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            <History className="w-4 h-4 text-[#075d3d]" />
            Nhật ký truy cập &amp; Giao dịch hệ thống ({logs.length} dòng mới nhất)
          </h3>
        </div>
        <div className="overflow-x-auto max-h-96">
          <table className="ui-table">
            <thead className="sticky top-0 z-10">
              <tr>
                <th>Số NK</th>
                <th>Thời gian</th>
                <th>Tài khoản</th>
                <th className="text-center">Thao tác</th>
                <th>Bảng</th>
                <th>Khóa bản ghi</th>
                <th>Dữ liệu lưu vết</th>
              </tr>
            </thead>
            <tbody>
              {logs.map((nk) => (
                <tr key={nk.SoNhatKy} className="hover:bg-slate-50/70">
                  <td className="font-mono text-xs text-slate-500">#{nk.SoNhatKy}</td>
                  <td className="text-xs whitespace-nowrap">
                    {new Date(nk.ThoiGian).toLocaleString('vi-VN')}
                  </td>
                  <td className="font-mono text-xs font-semibold text-slate-900">
                    {nk.TenDangNhap || nk.MaTaiKhoan}
                  </td>
                  <td className="text-center">
                    <span className="ui-badge-info">{nk.ThaoTac}</span>
                  </td>
                  <td className="text-xs font-medium">{nk.TenBang}</td>
                  <td className="font-mono text-xs">{nk.KhoaBanGhi}</td>
                  <td className="font-mono text-[11px] text-slate-500 truncate max-w-sm">
                    {nk.GiaTriMoi || nk.GiaTriCu || '–'}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
};
