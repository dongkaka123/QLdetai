import React, { useEffect, useState } from 'react';
import { BarChart3, Printer, Search } from 'lucide-react';
import { apiGet, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  mode: 'bao-cao-thong-ke' | 'de-tai-cua-toi';
  onStatusChange: (s: string) => void;
}

export const M6ReportsAndSearchPage: React.FC<Props> = ({ user, mode, onStatusChange }) => {
  const [maNamHoc, setMaNamHoc] = useState('2025-2026');
  const [tuKhoa, setTuKhoa] = useState('');
  const [reports, setReports] = useState<any | null>(null);
  const [topics, setTopics] = useState<any[]>([]);

  const loadReports = async () => {
    const res = await apiGet(`/api/m6/reports-summary?maNamHoc=${maNamHoc}&dot=1`);
    setReports(res);
  };

  const loadTopics = async (kw = tuKhoa) => {
    const q = new URLSearchParams();
    if (maNamHoc) q.set('maNamHoc', maNamHoc);
    if (kw.trim()) q.set('tuKhoa', kw.trim());
    const list = await apiGet(`/api/m6/search-topics?${q.toString()}`);
    setTopics(list);
    onStatusChange(
      `Tổng hợp báo cáo thống kê năm học ${maNamHoc} · Hiển thị ${list.length} đề tài`
    );
  };

  useEffect(() => {
    if (mode === 'bao-cao-thong-ke') {
      loadReports();
    }
    loadTopics();
  }, [maNamHoc, mode]);

  return (
    <div className="space-y-5">
      {/* Thanh tìm kiếm & Nút kết xuất 3 báo cáo chính thức */}
      <div className="ui-card p-4 flex flex-wrap items-center justify-between gap-4">
        <div className="flex flex-wrap items-center gap-3 flex-1 min-w-[280px]">
          <select
            value={maNamHoc}
            onChange={(e) => setMaNamHoc(e.target.value)}
            className="ui-select w-36 font-semibold"
          >
            <option value="2025-2026">2025–2026</option>
            <option value="2024-2025">2024–2025</option>
          </select>

          <div className="relative flex-1 max-w-md">
            <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
            <input
              type="text"
              value={tuKhoa}
              onChange={(e) => setTuKhoa(e.target.value)}
              placeholder="Tìm mã, tên đề tài, học viên, CBHD..."
              className="ui-input pl-9"
            />
          </div>

          <button type="button" onClick={() => loadTopics(tuKhoa)} className="ui-btn-navy">
            Tra cứu
          </button>
        </div>

        {mode === 'bao-cao-thong-ke' && (
          <div className="flex flex-wrap gap-2">
            <button
              type="button"
              onClick={() =>
                openPrintUrl(
                  `/api/m6/export/dangky?maNamHoc=${maNamHoc}&maTaiKhoan=${user.MaTaiKhoan}`
                )
              }
              className="ui-btn-secondary text-xs"
            >
              <Printer className="w-3.5 h-3.5" /> Báo cáo Đăng ký
            </button>
            <button
              type="button"
              onClick={() =>
                openPrintUrl(
                  `/api/m6/export/tiendo?maNamHoc=${maNamHoc}&dot=1&maTaiKhoan=${user.MaTaiKhoan}`
                )
              }
              className="ui-btn-secondary text-xs"
            >
              <Printer className="w-3.5 h-3.5" /> Báo cáo Tiến độ
            </button>
            <button
              type="button"
              onClick={() =>
                openPrintUrl(
                  `/api/m6/export/namhoc?maNamHoc=${maNamHoc}&maTaiKhoan=${user.MaTaiKhoan}`
                )
              }
              className="ui-btn-primary text-xs"
            >
              <Printer className="w-3.5 h-3.5" /> Báo cáo Tổng kết năm học
            </button>
          </div>
        )}
      </div>

      {/* 2 Bảng báo cáo tổng hợp trực quan */}
      {mode === 'bao-cao-thong-ke' && reports && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
          <div className="ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                <BarChart3 className="w-4 h-4 text-[#075d3d]" />
                1. Kết quả đăng ký, thẩm định theo Khoa/Viện
              </h3>
            </div>
            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    <th>Khoa, Viện</th>
                    <th className="text-center">Số phiếu</th>
                    <th className="text-center">Lượt HV</th>
                    <th className="text-center">Đủ ĐK</th>
                  </tr>
                </thead>
                <tbody>
                  {reports.BaoCao1_TheoKhoa.map((r: any) => (
                    <tr key={r.MaDonVi}>
                      <td className="font-medium text-slate-900">{r.KhoaVien}</td>
                      <td className="text-center">{r.SoPhieuDangKy}</td>
                      <td className="text-center">{r.TongLuotHocVien}</td>
                      <td className="text-center">
                        <span className="ui-badge-success">{r.SoDeTaiDuDieuKien}</span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                <BarChart3 className="w-4 h-4 text-[#075d3d]" />
                2. Tổng kết hoạt động NCKH năm học {maNamHoc}
              </h3>
            </div>
            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    <th>Khoa, Viện</th>
                    <th className="text-center">Tổng ĐT</th>
                    <th className="text-center">Đã NT</th>
                    <th className="text-center">Xuất sắc</th>
                    <th className="text-center">Giỏi</th>
                    <th className="text-center">Sản phẩm</th>
                  </tr>
                </thead>
                <tbody>
                  {reports.BaoCao3_TongKetNamHoc.map((r: any) => (
                    <tr key={r.MaDonVi}>
                      <td className="font-medium text-slate-900">{r.KhoaVien}</td>
                      <td className="text-center font-semibold">{r.TongDeTaiThucHien}</td>
                      <td className="text-center">{r.SoNghiemThu}</td>
                      <td className="text-center font-bold text-[#075d3d]">{r.XuatSac}</td>
                      <td className="text-center font-semibold text-[#022c69]">{r.Gioi}</td>
                      <td className="text-center">{r.SoDeTaiCoSanPham}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      )}

      {/* Bảng tra cứu đề tài */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            Danh mục &amp; Tra cứu Đề tài NCKH ({topics.length} đề tài)
          </h3>
        </div>
        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th>Mã ĐT</th>
                <th>Tên đề tài &amp; Mục tiêu</th>
                <th className="text-center">Đơn vị</th>
                <th>Nhóm HV &amp; CBHD</th>
                <th className="text-center">Độ mật</th>
                <th className="text-center">Trạng thái / Xếp loại</th>
              </tr>
            </thead>
            <tbody>
              {topics.map((t) => (
                <tr key={t.IdDeTai} className="hover:bg-slate-50/70">
                  <td className="font-mono font-bold text-[#075d3d]">
                    {t.MaDeTai || `#${t.IdDeTai}`}
                  </td>
                  <td>
                    <div className="font-semibold text-slate-900">{t.TenDeTai}</div>
                    <div className="text-xs text-slate-500 mt-0.5 line-clamp-2">{t.MucTieu}</div>
                  </td>
                  <td className="text-center">
                    <span className="ui-badge-neutral">{t.MaDonVi}</span>
                  </td>
                  <td className="text-xs">
                    <div className="font-medium text-slate-800">HV: {t.NhomHocVien || '–'}</div>
                    <div className="text-slate-500">CBHD: {t.CanBoHuongDan || '–'}</div>
                  </td>
                  <td className="text-center">
                    <span
                      className={
                        t.MucDoMat === 'Mật'
                          ? 'ui-badge-danger'
                          : t.MucDoMat === 'Hạn chế'
                          ? 'ui-badge-warning'
                          : 'ui-badge-neutral'
                      }
                    >
                      {t.MucDoMat}
                    </span>
                  </td>
                  <td className="text-center">
                    <div className="text-xs font-medium text-slate-700">{t.TrangThai}</div>
                    {t.XepLoai && (
                      <span className="ui-badge-success mt-1">
                        {t.DiemTrungBinh} · {t.XepLoai}
                      </span>
                    )}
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
