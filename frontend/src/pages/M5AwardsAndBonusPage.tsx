import React, { useEffect, useState } from 'react';
import { AlertTriangle, CheckCircle2, FileCheck2, Printer, Send, Trophy } from 'lucide-react';
import { apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (s: string) => void;
}

export const M5AwardsAndBonusPage: React.FC<Props> = ({ user, onStatusChange }) => {
  const [data, setData] = useState<any | null>(null);
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const [hocPhan, setHocPhan] = useState('Phát triển ứng dụng Web an toàn');
  const [selectedAwardIdx, setSelectedAwardIdx] = useState(0);

  const [soQDCongDiem, setSoQDCongDiem] = useState('108/QĐ-V4');
  const [selectedDons, setSelectedDons] = useState<string[]>([]);

  const loadData = async () => {
    const res = await apiGet('/api/m5/overview');
    setData(res);
    onStatusChange(
      `Quản lý ${res.KetQuaGiais?.length || 0} đề tài đạt giải và ${
        res.DonCongDiems?.length || 0
      } đơn đề nghị cộng điểm học phần`
    );
  };

  useEffect(() => {
    loadData();
  }, []);

  if (!data) {
    return <div className="ui-card p-8 text-center text-sm text-slate-500">Đang tải dữ liệu giải thưởng &amp; cộng điểm...</div>;
  }

  const handleSubmitBonus = async (e: React.FormEvent) => {
    e.preventDefault();
    const kq = data.KetQuaGiais[selectedAwardIdx];
    if (!kq) return;
    try {
      const res = await apiPost('/api/m5/bonus-requests', {
        MaHocVien: user.MaHocVien || '20210012',
        HocPhan: hocPhan,
        SoVBKetQua: kq.SoVB,
        IdDeTai: kq.IdDeTai,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleCreateBonusDecision = async () => {
    try {
      const res = await apiPost('/api/m5/bonus-decisions', {
        SoQD: soQDCongDiem,
        NgayKy: new Date().toISOString(),
        MaDonVi: user.MaDonVi === 'HVKTQS' ? 'V4' : user.MaDonVi,
        DanhSachSoDon: selectedDons,
      });
      setFeedback({ type: 'ok', text: res.message });
      setSelectedDons([]);
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleConfirmByKHQS = async (soQD: string) => {
    try {
      const res = await apiPost(`/api/m5/bonus-decisions/${encodeURIComponent(soQD)}`);
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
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

      {user.MaVaiTro === 'HV' && data.KetQuaGiais.length > 0 && (
        <form onSubmit={handleSubmitBonus} className="ui-card p-5 space-y-4">
          <h3 className="ui-section-title border-b border-slate-100 pb-3">
            <Trophy className="w-4 h-4 text-[#075d3d]" />
            Nộp Đơn đề nghị cộng điểm học phần từ kết quả đạt giải KH&amp;CN
          </h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="ui-label">Căn cứ đề tài đạt giải</label>
              <select
                value={selectedAwardIdx}
                onChange={(e) => setSelectedAwardIdx(Number(e.target.value))}
                className="ui-select"
              >
                {data.KetQuaGiais.map((kq: any, idx: number) => (
                  <option key={`${kq.SoVB}_${kq.IdDeTai}`} value={idx}>
                    [{kq.MaDeTai}] Giải {kq.MucGiai} – {kq.TenGiai} (+{kq.DiemCong} điểm)
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="ui-label">Tên học phần đề nghị cộng điểm (*)</label>
              <input
                type="text"
                required
                value={hocPhan}
                onChange={(e) => setHocPhan(e.target.value)}
                className="ui-input"
              />
            </div>
          </div>
          <button type="submit" className="ui-btn-primary">
            <Send className="w-4 h-4" /> Gửi Đơn đề nghị cộng điểm
          </button>
        </form>
      )}

      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            Danh sách Đơn đề nghị &amp; Quyết định cộng điểm học phần ({data.DonCongDiems.length})
          </h3>
        </div>

        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') && (
                  <th className="w-10 text-center">Chọn</th>
                )}
                <th>Số đơn</th>
                <th>Học viên &amp; Lớp</th>
                <th>Học phần đề nghị</th>
                <th className="text-center">Căn cứ Giải</th>
                <th className="text-center">Điểm cộng</th>
                <th className="text-center">Số QĐ Khoa</th>
                <th className="text-right">Xác nhận KHQS</th>
              </tr>
            </thead>
            <tbody>
              {data.DonCongDiems.map((d: any) => (
                <tr key={d.SoDon} className="hover:bg-slate-50/70">
                  {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') && (
                    <td className="text-center">
                      {!d.SoQDCongDiem && (
                        <input
                          type="checkbox"
                          checked={selectedDons.includes(d.SoDon)}
                          onChange={(e) =>
                            setSelectedDons(
                              e.target.checked
                                ? [...selectedDons, d.SoDon]
                                : selectedDons.filter((x) => x !== d.SoDon)
                            )
                          }
                          className="w-4 h-4 rounded border-slate-300 accent-[#075d3d]"
                        />
                      )}
                    </td>
                  )}
                  <td className="font-mono font-bold text-slate-900">{d.SoDon}</td>
                  <td>
                    <span className="font-semibold text-slate-900">{d.HoTen}</span> ({d.TenLop})
                  </td>
                  <td>{d.HocPhan}</td>
                  <td className="text-center text-xs">
                    <span className="ui-badge-info">
                      {d.MucGiai} ({d.MaGiai})
                    </span>
                  </td>
                  <td className="text-center font-bold text-[#075d3d]">
                    {d.DiemCong != null ? `+${d.DiemCong}` : '–'}
                  </td>
                  <td className="text-center font-medium">
                    {d.SoQDCongDiem ? (
                      <button
                        type="button"
                        onClick={() =>
                          openPrintUrl(
                            `/api/m5/bonus-decisions/export/${encodeURIComponent(d.SoQDCongDiem)}`
                          )
                        }
                        className="inline-flex items-center gap-1 text-[#075d3d] font-semibold hover:underline"
                      >
                        <Printer className="w-3.5 h-3.5" /> {d.SoQDCongDiem}
                      </button>
                    ) : (
                      'Chưa lập QĐ'
                    )}
                  </td>
                  <td className="text-right">
                    {d.NgayXacNhan ? (
                      <span className="ui-badge-success">Đã xác nhận</span>
                    ) : d.SoQDCongDiem ? (
                      user.MaVaiTro === 'QL' ? (
                        <button
                          type="button"
                          onClick={() => handleConfirmByKHQS(d.SoQDCongDiem)}
                          className="ui-btn-primary py-1 px-2.5 text-xs"
                        >
                          <FileCheck2 className="w-3.5 h-3.5" /> Xác nhận gửi ĐT
                        </button>
                      ) : (
                        <span className="ui-badge-warning">Chờ KHQS XN</span>
                      )
                    ) : (
                      '–'
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') && (
          <div className="px-5 py-3.5 bg-slate-50 border-t border-slate-100 flex flex-wrap items-center justify-between gap-3">
            <div className="flex items-center gap-3 text-sm">
              <span className="font-semibold text-slate-700">Số Quyết định cộng điểm của Khoa:</span>
              <input
                type="text"
                value={soQDCongDiem}
                onChange={(e) => setSoQDCongDiem(e.target.value)}
                className="ui-input w-44 font-semibold py-1.5"
              />
            </div>
            <button
              type="button"
              disabled={selectedDons.length === 0}
              onClick={handleCreateBonusDecision}
              className="ui-btn-primary"
            >
              Lập Quyết định cộng điểm ({selectedDons.length} đơn)
            </button>
          </div>
        )}
      </div>

      {user.MaVaiTro !== 'DT' && (
        <div className="ui-card overflow-hidden">
          <div className="ui-card-header">
            <h4 className="ui-section-title">
              Đề tài đạt giải thưởng KH&amp;CN ngoài Học viện ({data.KetQuaGiais.length})
            </h4>
          </div>
          <div className="overflow-x-auto">
            <table className="ui-table">
              <thead>
                <tr>
                  <th>Số VB Kết quả</th>
                  <th>Đề tài đạt giải</th>
                  <th>Giải thưởng</th>
                  <th className="text-center">Mức giải</th>
                  <th className="text-center">Điểm cộng quy định</th>
                </tr>
              </thead>
              <tbody>
                {data.KetQuaGiais.map((k: any) => (
                  <tr key={`${k.SoVB}_${k.IdDeTai}`}>
                    <td className="font-mono font-semibold">{k.SoVB}</td>
                    <td className="font-semibold text-slate-900">
                      [{k.MaDeTai}] {k.TenDeTai}
                    </td>
                    <td>{k.TenGiai}</td>
                    <td className="text-center">
                      <span className="ui-badge-success">{k.MucGiai}</span>
                    </td>
                    <td className="text-center font-bold text-[#075d3d]">+{k.DiemCong}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {user.MaVaiTro !== 'DT' && data.VanBanDeCus?.length > 0 && (
        <div className="ui-card p-5 space-y-3">
          <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
            Văn bản đề cử đề tài tham dự giải thưởng ({data.VanBanDeCus.length})
          </h4>
          <div className="divide-y divide-slate-100">
            {data.VanBanDeCus.map((vb: any) => (
              <div key={vb.SoVB} className="flex items-center justify-between py-2.5 text-xs gap-3">
                <div>
                  <div className="font-bold text-slate-900 text-sm">
                    {vb.SoVB} – {vb.TenGiai}
                  </div>
                  <div className="text-slate-500 mt-0.5">
                    Người ký: {vb.NguoiKy} · Đề tài đề cử: <b>{vb.DanhSachDeTai || '–'}</b>
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => openPrintUrl(`/api/m5/nominations/${encodeURIComponent(vb.SoVB)}`)}
                  className="ui-btn-secondary py-1.5 px-3 text-xs"
                >
                  <Printer className="w-3.5 h-3.5" /> In Văn bản đề cử
                </button>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
};
