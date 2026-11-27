import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  Lock,
  Plus,
  RotateCcw,
  Save,
  Search,
  Trash2,
} from 'lucide-react';
import { apiDelete, apiGet, apiPost, apiPut, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (statusText: string) => void;
}

// MÀN HÌNH 4 (HÌNH 4.7 MỤC 4.7): QUẢN LÝ DANH MỤC CÁN BỘ HƯỚNG DẪN HIỆN ĐẠI
export const AdvisorCatalogPage: React.FC<Props> = ({ onStatusChange }) => {
  const [tuKhoa, setTuKhoa] = useState('');
  const [locDonVi, setLocDonVi] = useState('');
  const [advisors, setAdvisors] = useState<any[]>([]);
  const [donVis, setDonVis] = useState<any[]>([]);

  const [maCanBo, setMaCanBo] = useState('CB0412');
  const [hoTen, setHoTen] = useState('Nguyễn Văn Minh');
  const [capBac, setCapBac] = useState('Trung tá');
  const [hocHam, setHocHam] = useState('');
  const [hocVi, setHocVi] = useState('Tiến sĩ');
  const [maDonVi, setMaDonVi] = useState('BM_HTTT');
  const [selectedCoLienKet, setSelectedCoLienKet] = useState(true);
  const [isEditingExisting, setIsEditingExisting] = useState(true);

  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const loadUnits = async () => {
    const cat = await apiGet('/api/m7/catalogs');
    setDonVis(cat.DonVis || []);
  };

  const loadAdvisors = async (kw = tuKhoa, dv = locDonVi) => {
    const q = new URLSearchParams();
    if (kw.trim()) q.set('tuKhoa', kw.trim());
    if (dv) q.set('maDonVi', dv);
    const list = await apiGet(`/api/m7/advisors?${q.toString()}`);
    setAdvisors(list);
  };

  useEffect(() => {
    loadUnits();
    loadAdvisors('', '');
  }, []);

  useEffect(() => {
    const lockNote = selectedCoLienKet
      ? `Đang chọn ${maCanBo} (đã có liên kết → tự khóa nút Xóa)`
      : `Đang chọn ${maCanBo || '(mới)'} (chưa có liên kết → cho phép Xóa)`;
    onStatusChange(`Tổng số ${advisors.length} cán bộ hướng dẫn · ${lockNote}`);
  }, [advisors.length, maCanBo, selectedCoLienKet]);

  const selectRow = (row: any) => {
    setMaCanBo(row.MaCanBo);
    setHoTen(row.HoTen);
    setCapBac(row.CapBac || '');
    setHocHam(row.HocHam || '');
    setHocVi(row.HocVi || '');
    setMaDonVi(row.MaDonVi);
    setSelectedCoLienKet(Boolean(row.CoLienKet));
    setIsEditingExisting(true);
    setFeedback(null);
  };

  const handleReset = () => {
    setMaCanBo('CB0901');
    setHoTen('');
    setCapBac('Đại úy');
    setHocHam('');
    setHocVi('Thạc sĩ');
    setMaDonVi('BM_HTTT');
    setSelectedCoLienKet(false);
    setIsEditingExisting(false);
    setFeedback(null);
  };

  const handleCreate = async () => {
    setFeedback(null);
    try {
      const res = await apiPost('/api/m7/advisors', {
        MaCanBo: maCanBo,
        HoTen: hoTen,
        CapBac: capBac || null,
        HocHam: hocHam || null,
        HocVi: hocVi || null,
        MaDonVi: maDonVi,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadAdvisors();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleUpdate = async () => {
    setFeedback(null);
    try {
      const res = await apiPut(`/api/m7/advisors/${maCanBo}`, {
        MaCanBo: maCanBo,
        HoTen: hoTen,
        CapBac: capBac || null,
        HocHam: hocHam || null,
        HocVi: hocVi || null,
        MaDonVi: maDonVi,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadAdvisors();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleDelete = async () => {
    setFeedback(null);
    try {
      const res = await apiDelete(`/api/m7/advisors/${maCanBo}`);
      setFeedback({ type: 'ok', text: res.message });
      handleReset();
      await loadAdvisors();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  return (
    <div className="space-y-5">
      {/* Thanh tìm kiếm & lọc theo Đơn vị */}
      <div className="ui-card p-4 flex flex-wrap items-center gap-3">
        <div className="relative flex-1 min-w-[220px]">
          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-2.5" />
          <input
            type="text"
            value={tuKhoa}
            onChange={(e) => setTuKhoa(e.target.value)}
            placeholder="Tìm theo mã cán bộ hoặc họ và tên..."
            className="ui-input pl-9"
          />
        </div>

        <select
          value={locDonVi}
          onChange={(e) => setLocDonVi(e.target.value)}
          className="ui-select sm:w-72"
        >
          <option value="">Tất cả Khoa / Viện / Bộ môn</option>
          {donVis
            .filter((d) => ['Khoa', 'Viện', 'Bộ môn'].includes(d.LoaiDonVi))
            .map((d) => (
              <option key={d.MaDonVi} value={d.MaDonVi}>
                {d.MaDonVi} – {d.TenDonVi}
              </option>
            ))}
        </select>

        <button
          type="button"
          onClick={() => loadAdvisors(tuKhoa, locDonVi)}
          className="ui-btn-primary"
        >
          <Search className="w-4 h-4" /> Tìm kiếm
        </button>

        <button
          type="button"
          onClick={() => {
            setTuKhoa('');
            setLocDonVi('');
            loadAdvisors('', '');
          }}
          className="ui-btn-secondary"
        >
          Tất cả
        </button>
      </div>

      {/* Khung thông tin chi tiết cán bộ */}
      <div className="ui-card p-5 space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-3">
          <h3 className="ui-section-title">
            {isEditingExisting
              ? `Thông tin cán bộ đang chọn: ${maCanBo}`
              : 'Thêm mới cán bộ hướng dẫn vào danh mục'}
          </h3>
          {isEditingExisting && (
            <span className={selectedCoLienKet ? 'ui-badge-warning' : 'ui-badge-success'}>
              {selectedCoLienKet
                ? 'Đã phát sinh dữ liệu liên kết (Khóa xóa)'
                : 'Chưa có liên kết (Có thể xóa)'}
            </span>
          )}
        </div>

        <div className="grid grid-cols-1 md:grid-cols-12 gap-4">
          <div className="md:col-span-3">
            <label className="ui-label">Mã cán bộ (*)</label>
            <input
              type="text"
              value={maCanBo}
              disabled={isEditingExisting}
              onChange={(e) => setMaCanBo(e.target.value)}
              className="ui-input font-mono font-semibold"
            />
          </div>

          <div className="md:col-span-5">
            <label className="ui-label">Họ và tên (*)</label>
            <input
              type="text"
              value={hoTen}
              onChange={(e) => setHoTen(e.target.value)}
              className="ui-input font-semibold"
              placeholder="Nhập đầy đủ họ và tên..."
            />
          </div>

          <div className="md:col-span-4">
            <label className="ui-label">Bộ môn / Khoa quản lý (*)</label>
            <select
              value={maDonVi}
              onChange={(e) => setMaDonVi(e.target.value)}
              className="ui-select"
            >
              {donVis
                .filter((d) => ['Bộ môn', 'Khoa', 'Viện', 'Phòng'].includes(d.LoaiDonVi))
                .map((d) => (
                  <option key={d.MaDonVi} value={d.MaDonVi}>
                    {d.TenDonVi} ({d.MaDonVi})
                  </option>
                ))}
            </select>
          </div>

          <div className="md:col-span-4">
            <label className="ui-label">Cấp bậc quân hàm</label>
            <select
              value={capBac}
              onChange={(e) => setCapBac(e.target.value)}
              className="ui-select"
            >
              <option value="">-- Không --</option>
              <option value="Trung úy">Trung úy</option>
              <option value="Thượng úy">Thượng úy</option>
              <option value="Đại úy">Đại úy</option>
              <option value="Thiếu tá">Thiếu tá</option>
              <option value="Trung tá">Trung tá</option>
              <option value="Thượng tá">Thượng tá</option>
              <option value="Đại tá">Đại tá</option>
              <option value="Thiếu tướng">Thiếu tướng</option>
            </select>
          </div>

          <div className="md:col-span-4">
            <label className="ui-label">Học hàm</label>
            <select
              value={hocHam}
              onChange={(e) => setHocHam(e.target.value)}
              className="ui-select"
            >
              <option value="">-- Không --</option>
              <option value="PGS">Phó Giáo sư (PGS)</option>
              <option value="GS">Giáo sư (GS)</option>
            </select>
          </div>

          <div className="md:col-span-4">
            <label className="ui-label">Học vị</label>
            <select
              value={hocVi}
              onChange={(e) => setHocVi(e.target.value)}
              className="ui-select"
            >
              <option value="Kỹ sư">Kỹ sư</option>
              <option value="Thạc sĩ">Thạc sĩ</option>
              <option value="Tiến sĩ">Tiến sĩ</option>
            </select>
          </div>
        </div>

        {/* Hàng nút thao tác */}
        <div className="pt-2 border-t border-slate-100 flex flex-wrap items-center justify-end gap-2.5">
          <div className="flex flex-wrap items-center gap-2.5">
            <button
              type="button"
              onClick={isEditingExisting ? handleReset : handleCreate}
              className="ui-btn-primary"
            >
              <Plus className="w-4 h-4" />
              {isEditingExisting ? 'Nhập mã mới' : 'Lưu thêm mới'}
            </button>

            <button
              type="button"
              disabled={!isEditingExisting}
              onClick={handleUpdate}
              className="ui-btn-navy"
            >
              <Save className="w-4 h-4" /> Cập nhật (Sửa)
            </button>

            <button
              type="button"
              disabled={!isEditingExisting || selectedCoLienKet}
              onClick={handleDelete}
              className="ui-btn-danger"
            >
              {selectedCoLienKet ? (
                <>
                  <Lock className="w-4 h-4" /> Xóa (Đã khóa)
                </>
              ) : (
                <>
                  <Trash2 className="w-4 h-4" /> Xóa cán bộ
                </>
              )}
            </button>

            <button type="button" onClick={handleReset} className="ui-btn-secondary">
              <RotateCcw className="w-4 h-4" /> Làm mới
            </button>
          </div>
        </div>
      </div>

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

      {/* Bảng danh sách Cán bộ hướng dẫn */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            Danh sách Cán bộ hướng dẫn ({advisors.length} cán bộ)
          </h3>
          <span className="text-xs text-slate-400">Nhấp vào dòng bất kỳ để nạp lên biểu mẫu</span>
        </div>

        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th>Mã CB</th>
                <th>Họ và tên</th>
                <th>Cấp bậc</th>
                <th>Học hàm, học vị</th>
                <th>Bộ môn – Đơn vị</th>
                <th className="text-center">ĐT đang HD</th>
              </tr>
            </thead>
            <tbody>
              {advisors.map((cb) => {
                const isSelected = cb.MaCanBo === maCanBo;
                return (
                  <tr
                    key={cb.MaCanBo}
                    onClick={() => selectRow(cb)}
                    className={`cursor-pointer transition ${
                      isSelected ? 'bg-[#f0fdf4]' : 'hover:bg-slate-50/80'
                    }`}
                  >
                    <td className="font-mono font-bold text-[#075d3d]">{cb.MaCanBo}</td>
                    <td className="font-semibold text-slate-900">{cb.HoTen}</td>
                    <td>{cb.CapBac || '–'}</td>
                    <td>{[cb.HocHam, cb.HocVi].filter(Boolean).join(', ') || '–'}</td>
                    <td>{cb.TenBoMonDonVi}</td>
                    <td className="text-center">
                      <span
                        className={
                          cb.SoDeTaiDangHD > 0 ? 'ui-badge-info' : 'ui-badge-neutral'
                        }
                      >
                        {cb.SoDeTaiDangHD} đề tài
                      </span>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
};
