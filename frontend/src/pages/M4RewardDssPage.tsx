import React, { useEffect, useState } from 'react';
import { AlertTriangle, Award, CheckCircle2, Plus, Printer, ShieldAlert } from 'lucide-react';
import { apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (s: string) => void;
}

export const M4RewardDssPage: React.FC<Props> = ({ user, onStatusChange }) => {
  const [data, setData] = useState<any | null>(null);
  const [selectedIds, setSelectedIds] = useState<number[]>([]);
  const [soQD, setSoQD] = useState('1250/QĐ-HVKTQS');
  const [explanations, setExplanations] = useState<Record<number, string>>({});
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const [loaiDT, setLoaiDT] = useState('Đề tài');
  const [maDT, setMaDT] = useState('2001');
  const [hinhThucDX, setHinhThucDX] = useState('Bằng khen');

  const loadData = async () => {
    const res = await apiGet('/api/m4/dss-review?maNamHoc=2025-2026');
    setData(res);
    onStatusChange(
      `Đối chiếu tự động ${res.BangSoSanhDSS?.length || 0} hồ sơ đề xuất khen thưởng năm học`
    );
  };

  useEffect(() => {
    loadData();
  }, []);

  const handleToggleDiscipline = async (maHocVien: string, currentVal: boolean) => {
    try {
      const res = await apiPost('/api/m4/discipline-check', {
        MaNamHoc: '2025-2026',
        MaHocVien: maHocVien,
        ViPhamKyLuat: !currentVal,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleSaveExplanation = async (maDeXuat: number) => {
    try {
      const res = await apiPost(`/api/m4/proposals/${maDeXuat}/explain`, {
        LyDoChenhLech: explanations[maDeXuat] || '',
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleCreateProposal = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await apiPost('/api/m4/proposals', {
        MaNamHoc: '2025-2026',
        MaDonViDeXuat: user.MaDonVi,
        LoaiDoiTuong: loaiDT,
        MaDoiTuong: maDT,
        HinhThucDeXuat: hinhThucDX,
        DeNghiPhienToanThe: false,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleCreateDecision = async () => {
    setFeedback(null);
    try {
      const res = await apiPost('/api/m4/decisions', {
        SoQD: soQD,
        NgayKy: new Date().toISOString(),
        NguoiKy: 'Thiếu tướng Phan Văn Hùng',
        MaNamHoc: '2025-2026',
        DanhSachMaDeXuatDuocChon: selectedIds,
      });
      setFeedback({ type: 'ok', text: res.message });
      setSelectedIds([]);
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  if (!data) {
    return <div className="ui-card p-8 text-center text-sm text-slate-500">Đang tải dữ liệu rà soát tiêu chí khen thưởng...</div>;
  }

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

      {/* Bảng đối chiếu khen thưởng */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            <Award className="w-4 h-4 text-[#075d3d]" />
            Bảng đối chiếu &amp; Xét duyệt đề xuất khen thưởng năm học
          </h3>
        </div>

        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                {user.MaVaiTro === 'QL' && <th className="w-10 text-center">Chọn</th>}
                <th>Loại</th>
                <th>Đối tượng được đề xuất</th>
                <th className="text-center">Đơn vị ĐX</th>
                <th className="text-center">Điểm / Xếp loại</th>
                <th className="text-center">Đơn vị đề xuất</th>
                <th className="text-center">Kết quả rà soát</th>
                <th>Nhận xét đối chiếu &amp; Giải trình</th>
              </tr>
            </thead>
            <tbody>
              {data.BangSoSanhDSS.map((row: any) => {
                const biLoai = row.KetQuaMayRaSoat === 'Loại';
                const checked = selectedIds.includes(row.MaDeXuat);
                return (
                  <tr
                    key={row.MaDeXuat}
                    className={biLoai ? 'bg-rose-50/50' : 'hover:bg-slate-50/70'}
                  >
                    {user.MaVaiTro === 'QL' && (
                      <td className="text-center">
                        <input
                          type="checkbox"
                          checked={checked}
                          onChange={(e) =>
                            setSelectedIds(
                              e.target.checked
                                ? [...selectedIds, row.MaDeXuat]
                                : selectedIds.filter((x) => x !== row.MaDeXuat)
                            )
                          }
                          className="w-4 h-4 rounded border-slate-300 accent-[#075d3d]"
                        />
                      </td>
                    )}
                    <td>
                      <span className="ui-badge-neutral">{row.LoaiDoiTuong}</span>
                    </td>
                    <td className="font-semibold text-slate-900">{row.TenDoiTuong}</td>
                    <td className="text-center font-medium">{row.MaDonViDeXuat}</td>
                    <td className="text-center text-xs font-semibold">
                      {row.DiemTrungBinh != null
                        ? `${row.DiemTrungBinh} (${row.XepLoai})`
                        : '–'}
                    </td>
                    <td className="text-center">
                      <span className="ui-badge-info">{row.HinhThucKhoaDeXuat}</span>
                    </td>
                    <td className="text-center">
                      <span className={biLoai ? 'ui-badge-danger' : 'ui-badge-success'}>
                        {row.KetQuaMayRaSoat}
                      </span>
                    </td>
                    <td className="text-xs space-y-1.5">
                      <div>{row.LyDoMayKetLuan}</div>
                      {row.LyDoChenhLech && (
                        <div className="text-amber-800 font-semibold">
                          Giải trình: {row.LyDoChenhLech}
                        </div>
                      )}
                      {user.MaVaiTro === 'QL' && biLoai && (
                        <div className="flex gap-1.5 pt-1">
                          <input
                            type="text"
                            value={explanations[row.MaDeXuat] ?? row.LyDoChenhLech ?? ''}
                            onChange={(e) =>
                              setExplanations({
                                ...explanations,
                                [row.MaDeXuat]: e.target.value,
                              })
                            }
                            placeholder="Nhập lý do giải trình trình Hội đồng tư vấn..."
                            className="ui-input text-xs py-1"
                          />
                          <button
                            type="button"
                            onClick={() => handleSaveExplanation(row.MaDeXuat)}
                            className="ui-btn-navy py-1 px-2.5 text-xs shrink-0"
                          >
                            Lưu lý do
                          </button>
                        </div>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>

        {user.MaVaiTro === 'QL' && (
          <div className="px-5 py-3.5 bg-slate-50 border-t border-slate-100 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-3 text-sm">
              <span className="font-semibold text-slate-700">Số Quyết định khen thưởng:</span>
              <input
                type="text"
                value={soQD}
                onChange={(e) => setSoQD(e.target.value)}
                className="ui-input w-48 font-semibold py-1.5"
              />
            </div>
            <button
              type="button"
              disabled={selectedIds.length === 0}
              onClick={handleCreateDecision}
              className="ui-btn-primary"
            >
              Lập Quyết định khen thưởng ({selectedIds.length} mục đã chọn)
            </button>
          </div>
        )}
      </div>

      {/* Rà soát kỷ luật & Đề xuất mới */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
        <div className="lg:col-span-7 ui-card overflow-hidden">
          <div className="ui-card-header">
            <h4 className="ui-section-title">
              <ShieldAlert className="w-4 h-4 text-[#075d3d]" />
              Rà soát Rèn luyện &amp; Học tập của Học viên tham gia đề tài
            </h4>
          </div>
          <div className="overflow-x-auto">
            <table className="ui-table">
              <thead>
                <tr>
                  <th>Mã HV</th>
                  <th>Họ tên &amp; Lớp</th>
                  <th className="text-center">Đề tài</th>
                  <th className="text-center">Kỷ luật</th>
                  {(user.MaVaiTro === 'TD' || user.MaVaiTro === 'QL') && (
                    <th className="text-right">Cập nhật</th>
                  )}
                </tr>
              </thead>
              <tbody>
                {data.DanhSachKyLuatHocVien.map((hv: any) => (
                  <tr key={`${hv.MaHocVien}_${hv.MaDeTai}`}>
                    <td className="font-mono font-semibold">{hv.MaHocVien}</td>
                    <td>
                      <span className="font-medium text-slate-900">{hv.HoTen}</span> ({hv.TenLop})
                    </td>
                    <td className="text-center">{hv.MaDeTai}</td>
                    <td className="text-center">
                      <span className={hv.ViPhamKyLuat ? 'ui-badge-danger' : 'ui-badge-success'}>
                        {hv.ViPhamKyLuat ? 'Vi phạm' : 'Tốt'}
                      </span>
                    </td>
                    {(user.MaVaiTro === 'TD' || user.MaVaiTro === 'QL') && (
                      <td className="text-right">
                        <button
                          type="button"
                          onClick={() =>
                            handleToggleDiscipline(hv.MaHocVien, Boolean(hv.ViPhamKyLuat))
                          }
                          className="text-xs font-semibold text-[#075d3d] hover:underline"
                        >
                          Đổi trạng thái
                        </button>
                      </td>
                    )}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'TD' || user.MaVaiTro === 'QL') && (
          <form onSubmit={handleCreateProposal} className="lg:col-span-5 ui-card p-5 space-y-4">
            <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
              Gửi Đề xuất khen thưởng mới (Khoa / Đơn vị)
            </h4>
            <div>
              <label className="ui-label">Loại đối tượng</label>
              <select
                value={loaiDT}
                onChange={(e) => setLoaiDT(e.target.value)}
                className="ui-select"
              >
                <option value="Đề tài">Đề tài NCKH</option>
                <option value="Cán bộ">Cán bộ hướng dẫn</option>
                <option value="Tập thể">Tập thể (Khoa / Bộ môn / Lớp / Đại đội)</option>
              </select>
            </div>
            <div>
              <label className="ui-label">Mã đối tượng đề xuất (đề tài / cán bộ / đơn vị)</label>
              <input
                type="text"
                required
                value={maDT}
                onChange={(e) => setMaDT(e.target.value)}
                className="ui-input"
              />
            </div>
            <div>
              <label className="ui-label">Hình thức đề xuất</label>
              <select
                value={hinhThucDX}
                onChange={(e) => setHinhThucDX(e.target.value)}
                className="ui-select"
              >
                <option value="Bằng khen">Bằng khen</option>
                <option value="Giấy khen">Giấy khen</option>
              </select>
            </div>
            <button type="submit" className="ui-btn-primary w-full">
              <Plus className="w-4 h-4" /> Thêm vào danh sách đề xuất
            </button>
          </form>
        )}
      </div>

      {data.QuyetDinhKhenThuong?.length > 0 && (
        <div className="ui-card p-5 space-y-3">
          <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
            Quyết định khen thưởng NCKH đã ban hành ({data.QuyetDinhKhenThuong.length})
          </h4>
          <div className="divide-y divide-slate-100">
            {data.QuyetDinhKhenThuong.map((qd: any) => (
              <div key={qd.SoQD} className="flex items-center justify-between py-2.5 text-xs gap-3">
                <div>
                  <div className="font-bold text-slate-900 text-sm">{qd.SoQD}</div>
                  <div className="text-slate-500 mt-0.5">
                    Năm học {qd.MaNamHoc} · Người ký: {qd.NguoiKy} · <b>{qd.SoDeTai}</b> đề tài,{' '}
                    <b>{qd.SoTapThe}</b> tập thể, <b>{qd.SoCanBo}</b> cán bộ
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => openPrintUrl(`/api/m4/decisions/${encodeURIComponent(qd.SoQD)}`)}
                  className="ui-btn-secondary py-1.5 px-3 text-xs"
                >
                  <Printer className="w-3.5 h-3.5" /> In Quyết định
                </button>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
};
