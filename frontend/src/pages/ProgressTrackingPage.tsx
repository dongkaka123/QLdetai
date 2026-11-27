import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  FileDown,
  Filter,
  FolderKanban,
  Printer,
  Send,
  TrendingUp,
} from 'lucide-react';
import { apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (statusText: string) => void;
}

// MÀN HÌNH 3 (HÌNH 4.6 MỤC 4.7): BẢNG THEO DÕI & BÁO CÁO TIẾN ĐỘ HIỆN ĐẠI
export const ProgressTrackingPage: React.FC<Props> = ({ user, onStatusChange }) => {
  const [maNamHoc, setMaNamHoc] = useState('2025-2026');
  const [dot, setDot] = useState<number>(1);
  const [cheDoXem, setCheDoXem] = useState<'khoa' | 'tieudoan'>('khoa');
  const [summary, setSummary] = useState<any | null>(null);

  const [drillFilter, setDrillFilter] = useState<{
    maDonVi?: string;
    loaiLoc: string;
    label: string;
  }>({
    loaiLoc: 'all',
    label: 'Toàn bộ đề tài đang thực hiện',
  });
  const [drillList, setDrillList] = useState<any[]>([]);
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const [selectedTopicId, setSelectedTopicId] = useState<number>(2003);
  const [noiDungDaLam, setNoiDungDaLam] = useState('');
  const [keHoachTiep, setKeHoachTiep] = useState('');
  const [phanTram, setPhanTram] = useState<number>(35);
  const [deNghiDC, setDeNghiDC] = useState('');
  const [loaiDC, setLoaiDC] = useState('');
  const [nhanXetCBHD] = useState('Nhóm thực hiện đúng đề cương, xác nhận khối lượng.');

  const [soQDDieuChinh, setSoQDDieuChinh] = useState('2210/QĐ-HVKTQS');
  const [loaiQDDC, setLoaiQDDC] = useState('Đổi thành viên');
  const [noiDungMoiDC, setNoiDungMoiDC] = useState('');
  const [adjustments, setAdjustments] = useState<any[]>([]);

  const loadSummary = async () => {
    const [res, adj] = await Promise.all([
      apiGet(`/api/m2/summary?maNamHoc=${maNamHoc}&dot=${dot}&cheDoXem=${cheDoXem}`),
      apiGet('/api/m2/adjustments').catch(() => ({ QuyetDinh: [] })),
    ]);
    setSummary(res);
    setAdjustments(adj.QuyetDinh || []);
    onStatusChange(
      `Tổng hợp tiến độ ${
        res.DanhSachDonVi?.length || 0
      } đơn vị · Ngưỡng tối thiểu Đợt ${dot}: ${res.NguongPhanTram}% khối lượng`
    );
  };

  const loadDrilldown = async (maDonVi: string | undefined, loaiLoc: string) => {
    const q = new URLSearchParams({ maNamHoc, dot: String(dot), loaiLoc });
    if (maDonVi) q.set('maDonVi', maDonVi);
    const res = await apiGet(`/api/m2/drilldown?${q.toString()}`);
    setDrillList(res.DanhSach || []);
    if (res.DanhSach?.length > 0 && !res.DanhSach.some((x: any) => x.IdDeTai === selectedTopicId)) {
      setSelectedTopicId(res.DanhSach[0].IdDeTai);
    }
  };

  useEffect(() => {
    loadSummary();
    loadDrilldown(drillFilter.maDonVi, drillFilter.loaiLoc);
  }, [maNamHoc, dot, cheDoXem]);

  const handleDrillClick = (maDonVi: string | undefined, loaiLoc: string, label: string) => {
    setDrillFilter({ maDonVi, loaiLoc, label });
    loadDrilldown(maDonVi, loaiLoc);
  };

  const handleSubmitProgress = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const res = await apiPost('/api/m2/progress', {
        IdDeTai: selectedTopicId,
        Dot: dot,
        NoiDungDaLam: noiDungDaLam,
        KeHoachTiep: keHoachTiep,
        PhanTramKhoiLuong: phanTram,
        DeNghiDieuChinh: deNghiDC || null,
        LoaiDieuChinhDeNghi: loaiDC || null,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadSummary();
      await loadDrilldown(drillFilter.maDonVi, drillFilter.loaiLoc);
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleConfirmCBHD = async (soPhieuTD: string, currentPct: number) => {
    setFeedback(null);
    try {
      const res = await apiPost(`/api/m2/progress/${soPhieuTD}/confirm-cbhd`, {
        PhanTramKhoiLuong: currentPct,
        NhanXetCBHD: nhanXetCBHD,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadSummary();
      await loadDrilldown(drillFilter.maDonVi, drillFilter.loaiLoc);
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleCreateAdjustment = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const res = await apiPost('/api/m2/adjustments', {
        SoQD: soQDDieuChinh,
        NgayKy: new Date().toISOString(),
        NguoiKy: 'Thiếu tướng Phan Văn Hùng',
        MaNamHoc: maNamHoc,
        DotApDung: dot,
        ChiTiet: [
          {
            IdDeTai: selectedTopicId,
            LoaiDieuChinh: loaiQDDC,
            NoiDungCu: 'Theo thuyết minh phê duyệt ban đầu',
            NoiDungMoi: noiDungMoiDC,
          },
        ],
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadSummary();
      await loadDrilldown(drillFilter.maDonVi, drillFilter.loaiLoc);
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  if (!summary) {
    return <div className="ui-card p-8 text-center text-sm text-slate-500">Đang tổng hợp bảng theo dõi tiến độ...</div>;
  }

  const tong = summary.CongToanHocVien;

  return (
    <div className="space-y-5">
      {/* Thanh bộ lọc hiện đại + Nút xuất báo cáo */}
      <div className="ui-card p-4 flex flex-wrap items-center justify-between gap-4">
        <div className="flex flex-wrap items-center gap-3 text-sm">
          <div className="flex items-center gap-2">
            <span className="text-xs font-semibold text-slate-500">Năm học</span>
            <select
              aria-label="Năm học"
              value={maNamHoc}
              onChange={(e) => setMaNamHoc(e.target.value)}
              className="ui-select w-36 font-semibold"
            >
              <option value="2025-2026">2025–2026</option>
              <option value="2024-2025">2024–2025</option>
            </select>
          </div>

          <div className="flex items-center gap-2">
            <span className="text-xs font-semibold text-slate-500">Đợt kiểm tra</span>
            <select
              aria-label="Đợt kiểm tra"
              value={dot}
              onChange={(e) => setDot(Number(e.target.value))}
              className="ui-select w-48 font-semibold"
            >
              <option value={1}>Đợt 1 (ngưỡng 30%)</option>
              <option value={2}>Đợt 2 (ngưỡng 70%)</option>
            </select>
          </div>

          <span className="ui-badge-neutral">Hạn nộp: {summary.HanNopGoiY}</span>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <div className="inline-flex rounded-lg border border-[#E6EFEB] bg-[#f0fdf4] p-0.5 text-xs font-semibold">
            <button
              type="button"
              onClick={() => setCheDoXem('khoa')}
              className={`px-3 py-1.5 rounded-md transition ${
                cheDoXem === 'khoa' ? 'bg-[#075d3d] text-white shadow-sm' : 'text-[#075d3d]'
              }`}
            >
              Theo Khoa, Viện
            </button>
            <button
              type="button"
              onClick={() => setCheDoXem('tieudoan')}
              className={`px-3 py-1.5 rounded-md transition ${
                cheDoXem === 'tieudoan' ? 'bg-[#075d3d] text-white shadow-sm' : 'text-[#075d3d]'
              }`}
            >
              Lọc theo Tiểu đoàn
            </button>
          </div>

          <button
            type="button"
            onClick={() =>
              openPrintUrl(
                `/api/m6/export/tiendo?maNamHoc=${maNamHoc}&dot=${dot}&maTaiKhoan=${user.MaTaiKhoan}`
              )
            }
            className="ui-btn-primary"
          >
            <FileDown className="w-4 h-4" /> Xuất báo cáo (Word/PDF)
          </button>
        </div>
      </div>

      {/* 4 KPI Stat Cards chuẩn thẻ Quick-Access mta.edu.vn (#f0fdf4 + #FFEED0 + watermark góc phải) */}
      {user.MaVaiTro !== 'HV' && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
          <div className="ui-stat-card justify-start">
            <div className="w-12 h-12 rounded-full bg-[#FFEED0] flex items-center justify-center text-[#075d3d] shrink-0">
              <FolderKanban className="w-5 h-5 stroke-[1.8]" />
            </div>
            <div className="relative z-10">
              <div className="text-xs font-medium text-slate-600">Tổng đề tài thực hiện</div>
              <div className="text-2xl font-extrabold text-slate-900 mt-0.5">{tong.SoDeTai}</div>
            </div>
            <FolderKanban className="w-20 h-20 text-[#075d3d]/[0.05] absolute -right-2 -bottom-2 pointer-events-none" />
          </div>

          <div className="ui-stat-card justify-start">
            <div className="w-12 h-12 rounded-full bg-[#FFEED0] flex items-center justify-center text-[#075d3d] shrink-0">
              <TrendingUp className="w-5 h-5 stroke-[1.8]" />
            </div>
            <div className="relative z-10">
              <div className="text-xs font-medium text-slate-600">Đã nộp báo cáo đợt {dot}</div>
              <div className="text-2xl font-extrabold text-[#022c69] mt-0.5">
                {tong.DaNop}
                <span className="text-xs text-slate-500 font-medium ml-1">/ {tong.SoDeTai}</span>
              </div>
            </div>
            <TrendingUp className="w-20 h-20 text-[#075d3d]/[0.05] absolute -right-2 -bottom-2 pointer-events-none" />
          </div>

          <div className="ui-stat-card justify-start">
            <div className="w-12 h-12 rounded-full bg-[#FFEED0] flex items-center justify-center text-[#075d3d] shrink-0">
              <CheckCircle2 className="w-5 h-5 stroke-[1.8]" />
            </div>
            <div className="relative z-10">
              <div className="text-xs font-medium text-slate-600">
                Đạt ngưỡng (&ge; {summary.NguongPhanTram}%)
              </div>
              <div className="text-2xl font-extrabold text-[#075d3d] mt-0.5">{tong.DatNguong}</div>
            </div>
            <CheckCircle2 className="w-20 h-20 text-[#075d3d]/[0.05] absolute -right-2 -bottom-2 pointer-events-none" />
          </div>

          <div className="ui-stat-card justify-start bg-rose-50/60 border-rose-100 hover:bg-rose-50">
            <div className="w-12 h-12 rounded-full bg-rose-100/80 flex items-center justify-center text-rose-600 shrink-0">
              <AlertTriangle className="w-5 h-5 stroke-[1.8]" />
            </div>
            <div className="relative z-10">
              <div className="text-xs font-medium text-slate-600">Dưới ngưỡng / Cần đôn đốc</div>
              <div className="text-2xl font-extrabold text-rose-600 mt-0.5">{tong.DuoiNguong}</div>
            </div>
            <AlertTriangle className="w-20 h-20 text-rose-600/[0.06] absolute -right-2 -bottom-2 pointer-events-none" />
          </div>
        </div>
      )}

      {/* Bảng tổng hợp theo Khoa / Tiểu đoàn */}
      {user.MaVaiTro !== 'HV' && (
        <div className="ui-card overflow-hidden">
          <div className="ui-card-header">
            <h3 className="ui-section-title">
              Bảng tổng hợp tiến độ theo {cheDoXem === 'khoa' ? 'Khoa, Viện chủ trì' : 'Tiểu đoàn'}
            </h3>
            <span className="text-xs text-slate-500">
              Bấm vào từng con số để xem danh sách đề tài tương ứng ở bảng dưới
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="ui-table">
              <thead>
                <tr>
                  <th>{cheDoXem === 'khoa' ? 'Khoa, viện' : 'Tiểu đoàn, Hệ'}</th>
                  <th className="text-center">Số đề tài</th>
                  <th className="text-center">Đã nộp</th>
                  <th className="text-center">Đạt ngưỡng</th>
                  <th className="text-center">Dưới ngưỡng</th>
                  <th className="text-center">Đề nghị điều chỉnh</th>
                </tr>
              </thead>
              <tbody>
                {summary.DanhSachDonVi.map((row: any) => (
                  <tr key={row.MaDonVi} className="hover:bg-slate-50/80 transition">
                    <td className="font-semibold text-slate-900">{row.TenDonViHienThi}</td>
                    <td className="text-center">
                      <button
                        type="button"
                        onClick={() =>
                          handleDrillClick(row.MaDonVi, 'all', `${row.TenDonViHienThi} – Tất cả`)
                        }
                        className="font-bold text-[#075d3d] hover:underline px-2 py-0.5"
                      >
                        {row.SoDeTai}
                      </button>
                    </td>
                    <td className="text-center">
                      <button
                        type="button"
                        onClick={() =>
                          handleDrillClick(row.MaDonVi, 'danop', `${row.TenDonViHienThi} – Đã nộp`)
                        }
                        className="font-medium hover:underline px-2 py-0.5"
                      >
                        {row.DaNop}
                      </button>
                    </td>
                    <td className="text-center">
                      <button
                        type="button"
                        onClick={() =>
                          handleDrillClick(
                            row.MaDonVi,
                            'dat',
                            `${row.TenDonViHienThi} – Đạt ngưỡng`
                          )
                        }
                        className="ui-badge-success hover:ring-emerald-600/50"
                      >
                        {row.DatNguong}
                      </button>
                    </td>
                    <td className="text-center">
                      <button
                        type="button"
                        onClick={() =>
                          handleDrillClick(
                            row.MaDonVi,
                            'duoinguong',
                            `${row.TenDonViHienThi} – Dưới ngưỡng (< ${summary.NguongPhanTram}%)`
                          )
                        }
                        className={row.DuoiNguong > 0 ? 'ui-badge-danger' : 'ui-badge-neutral'}
                      >
                        {row.DuoiNguong}
                      </button>
                    </td>
                    <td className="text-center">
                      <button
                        type="button"
                        onClick={() =>
                          handleDrillClick(
                            row.MaDonVi,
                            'dieuchinh',
                            `${row.TenDonViHienThi} – Có đề nghị điều chỉnh`
                          )
                        }
                        className={row.DeNghiDieuChinh > 0 ? 'ui-badge-warning' : 'ui-badge-neutral'}
                      >
                        {row.DeNghiDieuChinh}
                      </button>
                    </td>
                  </tr>
                ))}

                {/* Dòng Cộng toàn Học viện */}
                <tr className="bg-[#F2F7F5] font-bold text-slate-900">
                  <td>Cộng toàn Học viện</td>
                  <td className="text-center">
                    <button
                      type="button"
                      onClick={() =>
                        handleDrillClick(undefined, 'all', 'Toàn Học viện – Tất cả đề tài')
                      }
                      className="underline text-[#075d3d]"
                    >
                      {tong.SoDeTai}
                    </button>
                  </td>
                  <td className="text-center">{tong.DaNop}</td>
                  <td className="text-center text-emerald-700">{tong.DatNguong}</td>
                  <td className="text-center">
                    <button
                      type="button"
                      onClick={() =>
                        handleDrillClick(
                          undefined,
                          'duoinguong',
                          'Toàn Học viện – Đề tài dưới ngưỡng'
                        )
                      }
                      className="underline text-rose-700"
                    >
                      {tong.DuoiNguong}
                    </button>
                  </td>
                  <td className="text-center">
                    <button
                      type="button"
                      onClick={() =>
                        handleDrillClick(
                          undefined,
                          'dieuchinh',
                          'Toàn Học viện – Có đề nghị điều chỉnh'
                        )
                      }
                      className="underline text-amber-800"
                    >
                      {tong.DeNghiDieuChinh}
                    </button>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
      )}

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

      {/* Bảng danh sách đề tài chi tiết (Drill-down) có thanh tiến trình trực quan */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            <Filter className="w-4 h-4 text-[#075d3d]" />
            Chi tiết đề tài: {drillFilter.label} ({drillList.length})
          </h3>
          {drillFilter.loaiLoc !== 'all' && (
            <button
              type="button"
              onClick={() => handleDrillClick(undefined, 'all', 'Toàn bộ đề tài')}
              className="text-xs font-semibold text-[#075d3d] hover:underline"
            >
              Xem tất cả đề tài
            </button>
          )}
        </div>

        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th>Mã ĐT</th>
                <th>Tên đề tài</th>
                <th>Chủ trì &amp; CBHD</th>
                <th className="w-44">Tiến độ thực hiện</th>
                <th className="text-center">Xác nhận CBHD</th>
                <th>Nhận xét / Đề nghị điều chỉnh</th>
                <th className="text-right">Phiếu tiến độ</th>
              </tr>
            </thead>
            <tbody>
              {drillList.map((d) => {
                const pct = d.PhanTramKhoiLuong;
                const duoiNguong = pct !== null && pct < summary.NguongPhanTram;
                return (
                  <tr
                    key={d.IdDeTai}
                    className={duoiNguong ? 'bg-rose-50/50' : 'hover:bg-slate-50/70'}
                  >
                    <td className="font-mono font-bold text-slate-900">{d.MaDeTai}</td>
                    <td>
                      <div className="font-semibold text-slate-900">{d.TenDeTai}</div>
                      <div className="text-xs text-slate-500 mt-0.5">{d.TrangThai}</div>
                    </td>
                    <td className="text-xs">
                      <div className="font-medium text-slate-800">HV: {d.ChuTri || '–'}</div>
                      <div className="text-slate-500">CB: {d.CBHDChinh || '–'}</div>
                    </td>
                    <td>
                      {pct !== null ? (
                        <div className="space-y-1">
                          <div className="flex items-center justify-between text-xs font-bold">
                            <span className={duoiNguong ? 'text-rose-700' : 'text-emerald-700'}>
                              {pct}%
                            </span>
                            <span className="text-[11px] text-slate-400">{d.KetQuaKiemTra}</span>
                          </div>
                          <div className="w-full h-2 bg-slate-200 rounded-full overflow-hidden">
                            <div
                              className={`h-full rounded-full ${
                                duoiNguong ? 'bg-rose-500' : 'bg-emerald-500'
                              }`}
                              style={{ width: `${Math.min(100, pct)}%` }}
                            />
                          </div>
                        </div>
                      ) : (
                        <span className="ui-badge-warning">Chưa nộp</span>
                      )}
                    </td>
                    <td className="text-center">
                      {d.SoPhieuTD ? (
                        d.DaXacNhanCBHD ? (
                          <span className="ui-badge-success">Đã xác nhận</span>
                        ) : (
                          <span className="ui-badge-warning">Chờ CBHD</span>
                        )
                      ) : (
                        '–'
                      )}
                    </td>
                    <td className="text-xs space-y-1">
                      {d.NhanXetCBHD && <div className="text-slate-600">{d.NhanXetCBHD}</div>}
                      {d.DeNghiDieuChinh && (
                        <div className="font-semibold text-amber-800">
                          Đề nghị ĐC: {d.DeNghiDieuChinh}
                        </div>
                      )}
                    </td>
                    <td className="text-right space-x-1.5 whitespace-nowrap">
                      {d.SoPhieuTD && (
                        <button
                          type="button"
                          onClick={() =>
                            openPrintUrl(`/api/m2/progress/${encodeURIComponent(d.SoPhieuTD)}/export`)
                          }
                          className="ui-btn-secondary py-1 px-2.5 text-xs"
                        >
                          <Printer className="w-3.5 h-3.5" /> In phiếu
                        </button>
                      )}
                      {(user.MaVaiTro === 'CB' || user.MaVaiTro === 'QL') &&
                        d.SoPhieuTD &&
                        !d.DaXacNhanCBHD && (
                          <button
                            type="button"
                            onClick={() => handleConfirmCBHD(d.SoPhieuTD, d.PhanTramKhoiLuong)}
                            className="ui-btn-navy py-1.5 px-3 text-xs"
                          >
                            Xác nhận CBHD
                          </button>
                        )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      {/* Khu vực nộp tiến độ (HV) & lập QĐ điều chỉnh (QL) */}
      {(user.MaVaiTro === 'HV' || user.MaVaiTro === 'QL') && (
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
          <form onSubmit={handleSubmitProgress} className="ui-card p-5 space-y-3.5">
            <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
              Nộp / Cập nhật Phiếu báo cáo tiến độ Đợt {dot}
            </h4>
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="ui-label">Đề tài báo cáo</label>
                <select
                  aria-label="Đề tài báo cáo"
                  value={selectedTopicId}
                  onChange={(e) => setSelectedTopicId(Number(e.target.value))}
                  className="ui-select text-xs"
                >
                  {drillList.map((d) => (
                    <option key={d.IdDeTai} value={d.IdDeTai}>
                      {d.MaDeTai} – {d.TenDeTai.slice(0, 38)}...
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="ui-label">% Khối lượng hoàn thành (0–100)</label>
                <input
                  type="number"
                  aria-label="Phần trăm khối lượng hoàn thành"
                  min={0}
                  max={100}
                  value={phanTram}
                  onChange={(e) => setPhanTram(Number(e.target.value))}
                  className="ui-input"
                />
              </div>
            </div>
            <div>
              <label className="ui-label">Nội dung đã thực hiện (*)</label>
              <input
                type="text"
                aria-label="Nội dung đã thực hiện"
                required
                value={noiDungDaLam}
                onChange={(e) => setNoiDungDaLam(e.target.value)}
                className="ui-input"
                placeholder="Mô tả kết quả nghiên cứu đã hoàn thành..."
              />
            </div>
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="ui-label">Kế hoạch tiếp theo (*)</label>
                <input
                  type="text"
                  aria-label="Kế hoạch tiếp theo"
                  required
                  value={keHoachTiep}
                  onChange={(e) => setKeHoachTiep(e.target.value)}
                  className="ui-input"
                />
              </div>
              <div>
                <label className="ui-label">Đề nghị điều chỉnh (nếu có)</label>
                <select
                  aria-label="Đề nghị điều chỉnh"
                  value={loaiDC}
                  onChange={(e) => setLoaiDC(e.target.value)}
                  className="ui-select text-xs"
                >
                  <option value="">-- Không đề nghị --</option>
                  <option value="Đổi thành viên">Đổi thành viên</option>
                  <option value="Đổi CBHD">Đổi CBHD</option>
                  <option value="Sửa chính tả">Sửa lỗi chính tả</option>
                  <option value="Đổi tên, nội dung">Đổi tên, nội dung (chỉ Đợt 1)</option>
                  <option value="Dừng">Xin dừng đề tài (chỉ Đợt 1)</option>
                </select>
              </div>
            </div>
            {loaiDC && (
              <div>
                <label className="ui-label">Chi tiết đề nghị điều chỉnh</label>
                <input
                  type="text"
                  aria-label="Chi tiết đề nghị điều chỉnh"
                  value={deNghiDC}
                  onChange={(e) => setDeNghiDC(e.target.value)}
                  className="ui-input"
                />
              </div>
            )}
            <button type="submit" className="ui-btn-primary">
              <Send className="w-4 h-4" /> Gửi phiếu báo cáo tiến độ
            </button>
          </form>

          {user.MaVaiTro === 'QL' && (
            <form onSubmit={handleCreateAdjustment} className="ui-card p-5 space-y-3.5">
              <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
                Ban hành Quyết định điều chỉnh đề tài
              </h4>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="ui-label">Số Quyết định (*)</label>
                  <input
                    type="text"
                    aria-label="Số Quyết định điều chỉnh"
                    required
                    value={soQDDieuChinh}
                    onChange={(e) => setSoQDDieuChinh(e.target.value)}
                    className="ui-input"
                  />
                </div>
                <div>
                  <label className="ui-label">Loại điều chỉnh (Đợt {dot})</label>
                  <select
                    aria-label="Loại điều chỉnh đề tài"
                    value={loaiQDDC}
                    onChange={(e) => setLoaiQDDC(e.target.value)}
                    className="ui-select text-xs"
                  >
                    <option value="Đổi thành viên">Đổi thành viên</option>
                    <option value="Đổi CBHD">Đổi cán bộ hướng dẫn</option>
                    <option value="Đổi tên, nội dung">Đổi tên, nội dung đề tài (chỉ Đợt 1)</option>
                    <option value="Dừng">Dừng thực hiện đề tài (chỉ Đợt 1)</option>
                  </select>
                </div>
              </div>
              <div>
                <label className="ui-label">Nội dung sau điều chỉnh (*)</label>
                <input
                  type="text"
                  aria-label="Nội dung sau điều chỉnh"
                  required
                  value={noiDungMoiDC}
                  onChange={(e) => setNoiDungMoiDC(e.target.value)}
                  className="ui-input"
                  placeholder="Nhập nội dung mới ghi trong quyết định..."
                />
              </div>
              <button type="submit" className="ui-btn-navy">
                Lưu Quyết định điều chỉnh
              </button>
              {adjustments.length > 0 && (
                <div className="pt-2 border-t border-slate-100 space-y-1.5">
                  <div className="text-xs font-semibold text-slate-600">
                    Quyết định điều chỉnh đã ban hành:
                  </div>
                  {adjustments.map((qd: any) => (
                    <div
                      key={qd.SoQD}
                      className="flex items-center justify-between text-xs bg-slate-50 rounded-lg px-3 py-1.5"
                    >
                      <span className="font-semibold text-slate-800">{qd.SoQD}</span>
                      <button
                        type="button"
                        onClick={() =>
                          openPrintUrl(`/api/m2/adjustments/export/${encodeURIComponent(qd.SoQD)}`)
                        }
                        className="ui-btn-secondary py-1 px-2.5 text-xs"
                      >
                        <Printer className="w-3.5 h-3.5" /> In Quyết định
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </form>
          )}
        </div>
      )}
    </div>
  );
};
