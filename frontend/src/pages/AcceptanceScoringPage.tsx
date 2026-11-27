import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  FileSignature,
  Lock,
  Printer,
  RotateCcw,
  Save,
  Unlock,
  Upload,
} from 'lucide-react';
import { apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (statusText: string) => void;
}

// MÀN HÌNH 1 (HÌNH 4.4 MỤC 4.7): MÀN HÌNH NHẬP ĐIỂM NGHIỆM THU HIỆN ĐẠI
export const AcceptanceScoringPage: React.FC<Props> = ({ user, onStatusChange }) => {
  const [topics, setTopics] = useState<any[]>([]);
  const [selectedId, setSelectedId] = useState<number>(2004);
  const [detail, setDetail] = useState<any | null>(null);
  const [scores, setScores] = useState<Record<string, string>>({});
  const [ketLuan, setKetLuan] = useState('');
  const [deNghiKhen, setDeNghiKhen] = useState(false);
  const [tepBanKy, setTepBanKy] = useState('');
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);
  const [lyDoMoKhoa, setLyDoMoKhoa] = useState('');

  const loadTopicList = async () => {
    const data = await apiGet('/api/m3/scoring-topics?maNamHoc=2025-2026');
    setTopics(data.DanhSachDeTai || []);
    if (
      data.DanhSachDeTai?.length > 0 &&
      !data.DanhSachDeTai.some((x: any) => x.IdDeTai === selectedId)
    ) {
      setSelectedId(data.DanhSachDeTai[0].IdDeTai);
    }
  };

  const loadDetail = async (idDeTai: number) => {
    const d = await apiGet(`/api/m3/scoring/${idDeTai}`);
    setDetail(d);
    setKetLuan(d.BienBan?.KetLuan || '');
    setDeNghiKhen(Boolean(d.BienBan?.DeNghiKhen));
    setTepBanKy(d.BienBan?.TepBanKy || '');

    const map: Record<string, string> = {};
    for (const item of d.PhieuDanhGia || []) {
      map[`${item.MaCanBo}_${item.MaTieuChi}`] = String(item.Diem);
    }
    setScores(map);
  };

  useEffect(() => {
    loadTopicList();
  }, []);

  useEffect(() => {
    if (selectedId) {
      loadDetail(selectedId);
      setFeedback(null);
    }
  }, [selectedId]);

  const tieuChis: any[] = detail?.TieuChi || [];
  const thanhViens: any[] = detail?.ThanhVienTieuBan || [];
  const trangThai: string = detail?.BienBan?.TrangThai || 'Nháp';
  const isLocked = trangThai === 'Đã chốt' || (user.MaVaiTro !== 'TB' && user.MaVaiTro !== 'QL');

  // Kiểm tra tức thì từng ô điểm so với mức tối đa của từng tiêu chí (R7, R8)
  const cellErrors: string[] = [];
  const memberTotals: Record<string, number> = {};
  let completedMembers = 0;

  for (const tv of thanhViens) {
    let sum = 0;
    let hasAny = false;
    for (const tc of tieuChis) {
      const raw = scores[`${tv.MaCanBo}_${tc.MaTieuChi}`];
      if (raw !== undefined && raw !== '') {
        hasAny = true;
        const val = Number(raw);
        if (Number.isNaN(val) || val < 0 || val > Number(tc.DiemToiDa)) {
          cellErrors.push(
            `Điểm TC${tc.MaTieuChi} của ${tv.ChucDanh} ${tv.HoTen} (${raw}) vượt mức tối đa ${tc.DiemToiDa} — không thể chốt biên bản.`
          );
        }
        if (!Number.isNaN(val)) sum += val;
      }
    }
    if (hasAny) {
      completedMembers++;
      memberTotals[tv.MaCanBo] = Math.round(sum * 10) / 10;
    }
  }

  let diemTB: number | null = null;
  let xepLoai = 'Chờ hợp lệ';
  if (cellErrors.length === 0 && completedMembers > 0) {
    const totalAll = Object.values(memberTotals).reduce((a, b) => a + b, 0);
    diemTB = Math.round((totalAll / completedMembers) * 100) / 100;
    if (diemTB >= 90) xepLoai = 'Xuất sắc';
    else if (diemTB >= 80) xepLoai = 'Giỏi';
    else if (diemTB >= 70) xepLoai = 'Khá';
    else if (diemTB >= 50) xepLoai = 'Đạt';
    else xepLoai = 'Không đạt';
  }

  useEffect(() => {
    if (!detail) return;
    const msg =
      cellErrors.length > 0
        ? `Chưa thể chốt do còn ${cellErrors.length} ô điểm lỗi`
        : `Hợp lệ (${trangThai})`;
    onStatusChange(
      `Trạng thái: ${msg} · Đã nhập ${completedMembers}/${thanhViens.length} thành viên tiểu ban`
    );
  }, [detail, cellErrors.length, completedMembers, trangThai]);

  if (!detail) {
    return <div className="ui-card p-8 text-center text-sm text-slate-500">Đang tải dữ liệu biên bản nghiệm thu...</div>;
  }

  const handleSave = async (hanhDong: 'nhap' | 'in' | 'chot') => {
    setFeedback(null);
    const danhSachDiem: any[] = [];
    for (const tv of thanhViens) {
      for (const tc of tieuChis) {
        const raw = scores[`${tv.MaCanBo}_${tc.MaTieuChi}`];
        if (raw !== undefined && raw !== '') {
          danhSachDiem.push({
            MaCanBo: tv.MaCanBo,
            MaTieuChi: tc.MaTieuChi,
            Diem: Number(raw),
          });
        }
      }
    }

    try {
      const res = await apiPost(`/api/m3/scoring/${selectedId}/save`, {
        HanhDong: hanhDong,
        KetLuan: ketLuan,
        DeNghiKhen: deNghiKhen,
        TepBanKy: tepBanKy || null,
        DanhSachDiem: danhSachDiem,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadTopicList();
      await loadDetail(selectedId);
      if (hanhDong === 'in') {
        openPrintUrl(`/api/m3/scoring/${selectedId}/export`);
      }
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleUnlock = async () => {
    if (!lyDoMoKhoa.trim()) {
      setFeedback({ type: 'err', text: 'Vui lòng nhập lý do mở khóa biên bản để lưu vào Nhật ký.' });
      return;
    }
    try {
      const res = await apiPost(
        `/api/m3/scoring/${selectedId}/unlock?lyDo=${encodeURIComponent(lyDoMoKhoa)}`
      );
      setFeedback({ type: 'ok', text: res.message });
      setLyDoMoKhoa('');
      await loadTopicList();
      await loadDetail(selectedId);
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  return (
    <div className="space-y-5">
      {/* Thanh chọn đề tài & Trạng thái */}
      <div className="ui-card p-4 flex flex-wrap items-center justify-between gap-4">
        <div className="flex flex-wrap items-center gap-3 flex-1 min-w-[280px]">
          <span className="text-xs font-bold uppercase tracking-wider text-slate-500">
            Đề tài chấm nghiệm thu
          </span>
          <select
            value={selectedId}
            onChange={(e) => setSelectedId(Number(e.target.value))}
            className="ui-select max-w-xl font-semibold"
          >
            {topics.map((t) => (
              <option key={t.IdDeTai} value={t.IdDeTai}>
                {t.MaDeTai} – {t.TenDeTai.slice(0, 62)}... [{t.TrangThaiBienBan}]
              </option>
            ))}
          </select>
        </div>

        <div className="flex items-center gap-2.5">
          <span className="ui-badge-neutral">
            Tiểu ban {String(detail.DeTai.SoTieuBan || '').padStart(2, '0')} · {detail.DeTai.DiaDiem}
          </span>
          <span className={trangThai === 'Đã chốt' ? 'ui-badge-success' : 'ui-badge-warning'}>
            {trangThai === 'Đã chốt' ? <Lock className="w-3 h-3" /> : <FileSignature className="w-3 h-3" />}
            Trạng thái: {trangThai}
          </span>
        </div>
      </div>

      {/* 3 Thẻ chỉ số tóm tắt chuẩn thẻ Quick-Access mta.edu.vn */}
      <div className="grid grid-cols-1 md:grid-cols-4 gap-5">
        <div className="ui-stat-card md:col-span-2 justify-start">
          <div className="w-12 h-12 rounded-full bg-[#FFEED0] flex items-center justify-center text-[#075d3d] shrink-0">
            <FileSignature className="w-5 h-5 stroke-[1.8]" />
          </div>
          <div className="min-w-0 relative z-10">
            <div className="text-xs font-semibold text-[#075d3d]">
              {detail.DeTai.MaDeTai} · {detail.DeTai.TenDonVi}
            </div>
            <div className="text-sm font-bold text-slate-900 mt-0.5 line-clamp-2">
              {detail.DeTai.TenDeTai}
            </div>
            <div className="text-xs text-slate-600 mt-1 truncate">
              Nhóm HV: <b className="text-slate-800">{detail.DeTai.NhomHocVien || 'Chưa cập nhật'}</b>
            </div>
          </div>
        </div>

        <div className="ui-stat-card">
          <div className="relative z-10">
            <div className="text-xs font-medium text-slate-600">Điểm trung bình cộng</div>
            <div className="text-2xl font-extrabold text-[#075d3d] mt-1">
              {cellErrors.length > 0 || diemTB === null ? '—' : diemTB.toFixed(2)}
            </div>
            <div className="text-[11px] text-slate-500 mt-0.5">
              Đã nhập {completedMembers}/{thanhViens.length} phiếu
            </div>
          </div>
        </div>

        <div className="ui-stat-card">
          <div className="relative z-10">
            <div className="text-xs font-medium text-slate-600">Xếp loại nghiệm thu</div>
            <div className="mt-1.5">
              {cellErrors.length > 0 || diemTB === null ? (
                <span className="ui-badge-danger">Đang có ô điểm lỗi</span>
              ) : (
                <span className="inline-flex items-center rounded-xl bg-white px-3.5 py-1 text-base font-extrabold text-[#075d3d] ring-1 ring-[#075d3d]/25 shadow-sm">
                  {xepLoai}
                </span>
              )}
            </div>
            <div className="text-[11px] text-slate-500 mt-1">Thang điểm 100</div>
          </div>
        </div>
      </div>

      {/* Lưới chấm điểm 5 thành viên x 6 tiêu chí */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            Bảng tổng hợp điểm đánh giá theo 6 tiêu chí (Thang 100 điểm)
          </h3>
          <span className="text-xs text-slate-500">
            Trần tiêu chí: 10 · 20 · 15 · 40 · 5 · 10
          </span>
        </div>

        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th className="w-64">Thành viên tiểu ban</th>
                {tieuChis.map((tc) => (
                  <th key={tc.MaTieuChi} title={tc.TenTieuChi} className="text-center w-24">
                    TC{tc.MaTieuChi} <span className="text-slate-400">({tc.DiemToiDa})</span>
                  </th>
                ))}
                <th className="text-center w-24 bg-slate-100/80 text-slate-800">Tổng cộng</th>
              </tr>
            </thead>
            <tbody>
              {thanhViens.map((tv, rowIdx) => {
                const rowTotal = memberTotals[tv.MaCanBo];
                return (
                  <tr key={tv.MaCanBo} className="hover:bg-slate-50/70 transition">
                    <td>
                      <div className="font-semibold text-slate-900">
                        {tv.ChucDanh === 'Ủy viên' ? `Ủy viên ${rowIdx - 2}` : tv.ChucDanh}
                      </div>
                      <div className="text-xs text-slate-500">
                        {tv.CapBac ? `${tv.CapBac} ` : ''}
                        {tv.HoTen}
                      </div>
                    </td>
                    {tieuChis.map((tc) => {
                      const key = `${tv.MaCanBo}_${tc.MaTieuChi}`;
                      const raw = scores[key] ?? '';
                      const num = Number(raw);
                      const isOver =
                        raw !== '' && (Number.isNaN(num) || num < 0 || num > Number(tc.DiemToiDa));
                      return (
                        <td key={tc.MaTieuChi} className="text-center p-1.5">
                          <input
                            type="number"
                            step="0.5"
                            disabled={isLocked}
                            value={raw}
                            onChange={(e) => setScores({ ...scores, [key]: e.target.value })}
                             className={`w-20 text-center rounded-lg py-1.5 px-2 text-sm font-medium transition focus:outline-none focus:ring-2 ${
                              isOver
                                ? 'bg-rose-50 text-rose-700 font-bold border-2 border-rose-500 focus:ring-rose-500/20'
                                : 'bg-slate-50/70 hover:bg-white border border-slate-200 text-slate-800 focus:bg-white focus:border-[#075d3d] focus:ring-[#075d3d]/15'
                            } ${isLocked ? 'cursor-not-allowed opacity-75' : ''}`}
                          />
                        </td>
                      );
                    })}
                    <td className="text-center font-bold text-slate-900 bg-slate-50/60 text-base">
                      {rowTotal !== undefined ? rowTotal : '–'}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>

      {/* Hộp cảnh báo lỗi R7 ngay dưới lưới điểm */}
      {cellErrors.length > 0 && (
        <div className="ui-alert-error font-semibold">
          <AlertTriangle className="w-5 h-5 text-rose-600 shrink-0 mt-0.5" />
          <div>[!] Cảnh báo: {cellErrors[0]}</div>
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

      {/* Kết luận & Đề nghị khen thưởng */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-4">
        <div className="lg:col-span-8 ui-card p-4">
          <label className="ui-label">Kết luận chuyên môn của Tiểu ban nghiệm thu</label>
          <textarea
            rows={2}
            disabled={isLocked}
            value={ketLuan}
            onChange={(e) => setKetLuan(e.target.value)}
            placeholder="Nhập đánh giá chuyên môn và kết luận của tiểu ban..."
            className="ui-input"
          />
        </div>

        <div className="lg:col-span-4 ui-card p-4 flex flex-col justify-between gap-3">
          <label className="flex items-center gap-2.5 text-sm font-semibold text-slate-800 cursor-pointer">
            <input
              type="checkbox"
              disabled={isLocked}
              checked={deNghiKhen}
              onChange={(e) => setDeNghiKhen(e.target.checked)}
              className="w-4 h-4 rounded border-slate-300 accent-[#075d3d]"
            />
            Tiểu ban đề nghị khen thưởng đề tài
          </label>
          <div>
            <label className="ui-label">Tệp bản quét biên bản có chữ ký</label>
            <input
              type="text"
              disabled={isLocked}
              value={tepBanKy}
              onChange={(e) => setTepBanKy(e.target.value)}
              placeholder="VD: scan/bb_25_04_ky.pdf"
              className="ui-input text-xs"
            />
          </div>
        </div>
      </div>

      {/* Thanh công cụ thao tác */}
      <div className="ui-card p-4 flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            disabled={isLocked}
            onClick={() => handleSave('nhap')}
            className="ui-btn-secondary"
          >
            <Save className="w-4 h-4" /> Lưu nháp
          </button>

          <button
            type="button"
            onClick={() =>
              isLocked ? openPrintUrl(`/api/m3/scoring/${selectedId}/export`) : handleSave('in')
            }
            className="ui-btn-secondary"
          >
            <Printer className="w-4 h-4" /> Lưu &amp; In biên bản
          </button>

          <button
            type="button"
            onClick={() => openPrintUrl(`/api/m3/scoring/${selectedId}/evaluation-sheets`)}
            className="ui-btn-secondary"
          >
            <Printer className="w-4 h-4" /> In phiếu chấm
          </button>

          <button
            type="button"
            disabled={isLocked}
            onClick={() => {
              setTepBanKy(`scan/bb_${detail.DeTai.IdDeTai}_signed.pdf`);
              setFeedback({
                type: 'ok',
                text: `Đã đính kèm đường dẫn bản quét scan/bb_${detail.DeTai.IdDeTai}_signed.pdf`,
              });
            }}
            className="ui-btn-secondary"
          >
            <Upload className="w-4 h-4" /> Tải bản quét
          </button>

          <button
            type="button"
            onClick={() => loadDetail(selectedId)}
            className="ui-btn-secondary"
          >
            <RotateCcw className="w-4 h-4" /> Làm mới
          </button>
        </div>

        <button
          type="button"
          disabled={isLocked || cellErrors.length > 0 || completedMembers < thanhViens.length}
          onClick={() => handleSave('chot')}
          className="ui-btn-primary px-6"
        >
          <CheckCircle2 className="w-4 h-4" /> Chốt biên bản nghiệm thu
        </button>
      </div>

      {/* Khu vực mở khóa có lý do dành riêng cho Ban QLKHQS */}
      {trangThai === 'Đã chốt' && user.MaVaiTro === 'QL' && (
        <div className="rounded-xl border border-amber-300 bg-amber-50/80 p-4 flex flex-wrap items-center gap-3 text-sm">
          <span className="font-bold text-amber-900 flex items-center gap-1.5">
            <Unlock className="w-4 h-4" /> Duyệt mở khóa biên bản đã chốt (Ban QLKHQS):
          </span>
          <input
            type="text"
            value={lyDoMoKhoa}
            onChange={(e) => setLyDoMoKhoa(e.target.value)}
            placeholder="Nhập rõ lý do mở khóa để lưu vào Nhật ký..."
            className="ui-input flex-1 min-w-[260px]"
          />
          <button type="button" onClick={handleUnlock} className="ui-btn-navy">
            Duyệt mở khóa
          </button>
        </div>
      )}
    </div>
  );
};
