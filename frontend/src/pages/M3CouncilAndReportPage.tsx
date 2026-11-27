import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  BookOpen,
  CheckCircle2,
  Eye,
  FileText,
  Printer,
  Upload,
  Users,
} from 'lucide-react';
import { apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  mode: 'bao-cao-tk' | 'tieu-ban';
  onStatusChange: (s: string) => void;
}

export const M3CouncilAndReportPage: React.FC<Props> = ({ user, mode, onStatusChange }) => {
  const [reports, setReports] = useState<any[]>([]);
  const [councilsData, setCouncilsData] = useState<any | null>(null);
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const [idDeTai, setIdDeTai] = useState<number>(2002);
  const [soTrang, setSoTrang] = useState<number>(72);
  const [tepBaoCao, setTepBaoCao] = useState('reports/25_V4_02_full.pdf');
  const [tomTat, setTomTat] = useState('');
  const [loaiSP, setLoaiSP] = useState('Phần mềm');
  const [moTaSP, setMoTaSP] = useState('');

  const loadData = async () => {
    const [rep, tb] = await Promise.all([
      apiGet('/api/m3/reports?maNamHoc=2025-2026'),
      apiGet('/api/m3/councils'),
    ]);
    setReports(rep);
    setCouncilsData(tb);
    onStatusChange(
      `Đang quản lý ${rep.length} báo cáo tổng kết và ${
        tb.TieuBans?.length || 0
      } tiểu ban nghiệm thu`
    );
  };

  useEffect(() => {
    loadData();
  }, [mode]);

  const handleSubmitReport = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const res = await apiPost('/api/m3/reports', {
        IdDeTai: idDeTai,
        SoTrang: soTrang,
        TepBaoCao: tepBaoCao,
        TomTat: tomTat,
        SanPhams: moTaSP ? [{ LoaiSanPham: loaiSP, MoTa: moTaSP }] : [],
      });
      setFeedback({ type: 'ok', text: res.message });
      setTomTat('');
      setMoTaSP('');
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleConfirmReport = async (soBaoCao: string) => {
    try {
      const res = await apiPost(`/api/m3/reports/${soBaoCao}/confirm`);
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleOpenFullText = async (soBaoCao: string) => {
    setFeedback(null);
    try {
      const res = await apiGet(`/api/m3/reports/${soBaoCao}/open-fulltext`);
      setFeedback({ type: 'ok', text: res.message });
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

      {mode === 'bao-cao-tk' && (
        <>
          {(user.MaVaiTro === 'HV' || user.MaVaiTro === 'QL') && (
            <form onSubmit={handleSubmitReport} className="ui-card p-5 space-y-4">
              <h3 className="ui-section-title border-b border-slate-100 pb-3">
                <FileText className="w-4 h-4 text-[#075d3d]" />
                Nộp Báo cáo tổng kết đề tài &amp; Sản phẩm khoa học
              </h3>
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div>
                  <label className="ui-label">Mã hồ sơ đề tài</label>
                  <input
                    type="number"
                    value={idDeTai}
                    onChange={(e) => setIdDeTai(Number(e.target.value))}
                    className="ui-input"
                  />
                </div>
                <div>
                  <label className="ui-label">Số trang báo cáo</label>
                  <input
                    type="number"
                    value={soTrang}
                    onChange={(e) => setSoTrang(Number(e.target.value))}
                    className="ui-input"
                  />
                </div>
                <div>
                  <label className="ui-label">Đường dẫn tệp PDF</label>
                  <input
                    type="text"
                    value={tepBaoCao}
                    onChange={(e) => setTepBaoCao(e.target.value)}
                    className="ui-input"
                  />
                </div>
              </div>
              <div>
                <label className="ui-label">
                  Bản tóm tắt kết quả nghiên cứu (kết xuất Kỷ yếu hội nghị) (*)
                </label>
                <textarea
                  rows={2}
                  required
                  value={tomTat}
                  onChange={(e) => setTomTat(e.target.value)}
                  className="ui-input"
                />
              </div>
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
                <div>
                  <label className="ui-label">Loại sản phẩm đi kèm</label>
                  <select
                    value={loaiSP}
                    onChange={(e) => setLoaiSP(e.target.value)}
                    className="ui-select"
                  >
                    <option value="Phần mềm">Phần mềm</option>
                    <option value="Bài báo trong nước">Bài báo trong nước</option>
                    <option value="Bài báo quốc tế">Bài báo WoS/Scopus, quốc tế</option>
                    <option value="Sản phẩm hữu hình">Sản phẩm hữu hình</option>
                  </select>
                </div>
                <div className="md:col-span-2">
                  <label className="ui-label">Mô tả sản phẩm / công bố</label>
                  <input
                    type="text"
                    value={moTaSP}
                    onChange={(e) => setMoTaSP(e.target.value)}
                    className="ui-input"
                    placeholder="VD: Bài báo đăng trên Tạp chí KH&CN Quân sự..."
                  />
                </div>
              </div>
              <button type="submit" className="ui-btn-primary">
                <Upload className="w-4 h-4" /> Tải lên &amp; Lưu Báo cáo tổng kết
              </button>
            </form>
          )}

          <div className="ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                Kho Báo cáo tổng kết &amp; Kiểm soát truy cập theo Mức độ mật ({reports.length})
              </h3>
            </div>
            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    <th>Số BC</th>
                    <th>Đề tài &amp; Bản tóm tắt</th>
                    <th className="text-center">Độ mật</th>
                    <th>Sản phẩm khoa học</th>
                    <th className="text-center">XN của CBHD</th>
                    <th className="text-right">Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {reports.map((item: any) => {
                    const r = item.BaoCao;
                    return (
                      <tr key={r.SoBaoCao} className="hover:bg-slate-50/70">
                        <td className="font-mono font-bold text-[#075d3d]">{r.SoBaoCao}</td>
                        <td>
                          <div className="font-semibold text-slate-900">
                            [{r.MaDeTai}] {r.TenDeTai}
                          </div>
                          <div className="text-xs text-slate-600 mt-1 leading-relaxed">
                            {r.TomTat}
                          </div>
                          <div className="font-mono text-[11px] text-slate-400 mt-1">
                            SHA-256: {r.MaKiemTra?.slice(0, 32)}...
                          </div>
                        </td>
                        <td className="text-center">
                          <span
                            className={
                              r.MucDoMat === 'Mật'
                                ? 'ui-badge-danger'
                                : r.MucDoMat === 'Hạn chế'
                                ? 'ui-badge-warning'
                                : 'ui-badge-neutral'
                            }
                          >
                            {r.MucDoMat}
                          </span>
                        </td>
                        <td className="text-xs space-y-1">
                          {item.SanPhams.map((sp: any) => (
                            <div key={sp.STT}>
                              • <b>{sp.LoaiSanPham}:</b> {sp.MoTa}
                            </div>
                          ))}
                        </td>
                        <td className="text-center">
                          {r.DaXacNhanCBHD ? (
                            <span className="ui-badge-success">Đã xác nhận</span>
                          ) : (
                            <span className="ui-badge-warning">Chờ xác nhận</span>
                          )}
                        </td>
                        <td className="text-right space-y-1.5 whitespace-nowrap">
                          <button
                            type="button"
                            onClick={() =>
                              openPrintUrl(
                                `/api/m3/reports/${encodeURIComponent(r.SoBaoCao)}/export-summary`
                              )
                            }
                            className="ui-btn-secondary py-1.5 px-3 text-xs w-full"
                          >
                            <Printer className="w-3.5 h-3.5" /> In tóm tắt
                          </button>
                          <button
                            type="button"
                            onClick={() => handleOpenFullText(r.SoBaoCao)}
                            className="ui-btn-secondary py-1.5 px-3 text-xs w-full"
                          >
                            <Eye className="w-3.5 h-3.5" /> Mở toàn văn
                          </button>
                          {(user.MaVaiTro === 'CB' || user.MaVaiTro === 'QL') && !r.DaXacNhanCBHD && (
                            <button
                              type="button"
                              onClick={() => handleConfirmReport(r.SoBaoCao)}
                              className="ui-btn-primary py-1.5 px-3 text-xs w-full"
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
        </>
      )}

      {mode === 'tieu-ban' && councilsData && (
        <div className="space-y-5">
          <div className="ui-card p-5 flex flex-wrap items-center justify-between gap-4">
            <div>
              <h3 className="ui-section-title text-base">
                <BookOpen className="w-5 h-5 text-[#075d3d]" />
                Tiểu ban nghiệm thu (5 thành viên/tiểu ban) &amp; Xuất Kỷ yếu hội nghị
              </h3>
              <p className="text-xs text-slate-500 mt-1">
                Danh sách các tiểu ban chấm nghiệm thu và tài liệu Kỷ yếu Hội nghị NCKH học viên,
                sinh viên.
              </p>
            </div>
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                onClick={() => openPrintUrl('/api/m3/councils/export-decision?maNamHoc=2025-2026')}
                className="ui-btn-secondary"
              >
                <Printer className="w-4 h-4" /> In QĐ thành lập Tiểu ban
              </button>
              <button
                type="button"
                onClick={() => openPrintUrl('/api/m3/proceedings?maNamHoc=2025-2026')}
                className="ui-btn-primary"
              >
                <Printer className="w-4 h-4" /> Xuất Kỷ yếu Hội nghị NCKH
              </button>
            </div>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            {councilsData.TieuBans.map((item: any) => (
              <div key={item.TieuBan.MaTieuBan} className="ui-card p-5 space-y-4">
                <div className="flex items-start justify-between gap-2 border-b border-slate-100 pb-3">
                  <div>
                    <div className="font-bold text-slate-900 text-base">
                      Tiểu ban số {String(item.TieuBan.SoTieuBan).padStart(2, '0')} ·{' '}
                      {item.TieuBan.LinhVuc}
                    </div>
                    <div className="text-xs text-slate-500 mt-0.5">
                      QĐ thành lập: <b>{item.TieuBan.SoQD || 'Dự thảo'}</b> · Địa điểm:{' '}
                      {item.TieuBan.DiaDiem}
                    </div>
                  </div>
                  <span className="ui-badge-info">{item.TieuBan.MaTieuBan}</span>
                </div>

                <div>
                  <div className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2 flex items-center gap-1.5">
                    <Users className="w-3.5 h-3.5" /> 5 Thành viên Hội đồng
                  </div>
                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-2 text-xs">
                    {item.ThanhViens.map((m: any) => (
                      <div
                        key={m.MaCanBo}
                        className="rounded-lg bg-slate-50 border border-slate-100 px-3 py-2"
                      >
                        <div className="font-bold text-[#075d3d]">{m.ChucDanh}</div>
                        <div className="text-slate-700 mt-0.5">
                          {m.CapBac} {m.HoTen} ({m.HocVi})
                        </div>
                      </div>
                    ))}
                  </div>
                </div>

                <div>
                  <div className="text-xs font-bold uppercase tracking-wider text-slate-500 mb-2">
                    Đề tài được phân công ({item.DeTais.length})
                  </div>
                  <div className="space-y-1.5 text-xs">
                    {item.DeTais.map((t: any) => (
                      <div
                        key={t.IdDeTai}
                        className="rounded-lg border border-slate-200 px-3 py-2 flex items-center justify-between gap-2"
                      >
                        <span className="truncate">
                          <b className="text-slate-900">[{t.MaDeTai}]</b> {t.TenDeTai}
                        </span>
                        <span className="ui-badge-neutral shrink-0">{t.TrangThai}</span>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
};
