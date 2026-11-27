import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  CheckCircle2,
  FileCheck,
  Printer,
  Search,
  Send,
  Sparkles,
} from 'lucide-react';
import { apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  mode: 'de-xuat' | 'duyet-dang-ky';
  onStatusChange: (s: string) => void;
}

export const M1WorkflowPage: React.FC<Props> = ({ user, mode, onStatusChange }) => {
  const [proposals, setProposals] = useState<any[]>([]);
  const [regs, setRegs] = useState<any[]>([]);
  const [decisions, setDecisions] = useState<any[]>([]);
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const [tenDeTai, setTenDeTai] = useState('');
  const [linhVuc] = useState('Công nghệ thông tin');
  const [mucTieu, setMucTieu] = useState('');
  const [sanPham, setSanPham] = useState('Phần mềm thử nghiệm + Báo cáo tổng kết');
  const [maKhoa, setMaKhoa] = useState(user.MaDonVi === 'HVKTQS' ? 'V4' : user.MaDonVi);
  const [mucDoMat, setMucDoMat] = useState('Thường');

  const [tuKhoaTrung, setTuKhoaTrung] = useState('mạng nội bộ');
  const [similarTopics, setSimilarTopics] = useState<any[]>([]);
  const [selectedPhieus, setSelectedPhieus] = useState<string[]>([]);
  const [soQDPheDuyet, setSoQDPheDuyet] = useState('1985/QĐ-HVKTQS');
  const [lyDoTraLai, setLyDoTraLai] = useState('');

  const loadData = async () => {
    const [p, r, d] = await Promise.all([
      apiGet('/api/m1/proposals?maNamHoc=2025-2026'),
      apiGet('/api/m1/registrations?maNamHoc=2025-2026'),
      apiGet('/api/m1/decisions'),
    ]);
    setProposals(p);
    setRegs(r);
    setDecisions(d);
    onStatusChange(
      `Đang quản lý ${p.length} đề tài đề xuất và ${r.length} phiếu đăng ký trong năm học`
    );
  };

  useEffect(() => {
    loadData();
  }, [mode]);

  const handleCreateProposal = async (e: React.FormEvent) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const res = await apiPost('/api/m1/proposals', {
        MaNamHoc: '2025-2026',
        MaCanBo: user.MaCanBo || 'CB0412',
        MaDonVi: ['V4', 'K1', 'K2', 'K11'].includes(maKhoa) ? maKhoa : 'V4',
        TenDeTai: tenDeTai,
        LinhVuc: linhVuc,
        MucTieu: mucTieu,
        NoiDung: mucTieu,
        SanPhamDuKien: sanPham,
        MucDoMat: mucDoMat,
      });
      setFeedback({ type: 'ok', text: res.message });
      setTenDeTai('');
      setMucTieu('');
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleSelectProposal = async (idDeTai: number, kq: string) => {
    try {
      const res = await apiPost(
        `/api/m1/proposals/${idDeTai}/select?ketQua=${encodeURIComponent(kq)}`
      );
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleReviewReg = async (soPhieu: string, hanhDong: string) => {
    try {
      const res = await apiPost(`/api/m1/registrations/${soPhieu}/review`, {
        HanhDong: hanhDong,
        LyDoTraLai: hanhDong === 'TRA_LAI' ? lyDoTraLai || 'Cần bổ sung hồ sơ xác nhận' : null,
      });
      setFeedback({ type: 'ok', text: res.message });
      await loadData();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const handleCheckSimilar = async () => {
    const res = await apiGet(`/api/m1/similar-topics?keyword=${encodeURIComponent(tuKhoaTrung)}`);
    setSimilarTopics(res);
  };

  const handleApproveDecision = async () => {
    setFeedback(null);
    try {
      const res = await apiPost('/api/m1/approve-decision', {
        SoQD: soQDPheDuyet,
        NgayKy: new Date().toISOString(),
        NguoiKy: 'Thiếu tướng Phan Văn Hùng',
        MaNamHoc: '2025-2026',
        DanhSachSoPhieuDK: selectedPhieus,
      });
      setFeedback({ type: 'ok', text: res.message });
      setSelectedPhieus([]);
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

      {/* PHẦN 1: ĐỀ XUẤT ĐỀ TÀI & XÉT CHỌN DANH MỤC CỦA KHOA */}
      {mode === 'de-xuat' && (
        <>
          {(user.MaVaiTro === 'CB' || user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') && (
            <form onSubmit={handleCreateProposal} className="ui-card p-5 space-y-4">
              <div className="border-b border-slate-100 pb-3 flex items-center justify-between">
                <h3 className="ui-section-title">Nộp Phiếu đề xuất đề tài nghiên cứu mới</h3>
              </div>
              <div className="grid grid-cols-1 md:grid-cols-4 gap-4">
                <div className="md:col-span-2">
                  <label className="ui-label">Tên đề tài đề xuất (*)</label>
                  <input
                    type="text"
                    required
                    value={tenDeTai}
                    onChange={(e) => setTenDeTai(e.target.value)}
                    className="ui-input"
                    placeholder="Nhập tên đề tài..."
                  />
                </div>
                <div>
                  <label className="ui-label">Khoa / Viện chủ trì</label>
                  <select
                    value={maKhoa}
                    onChange={(e) => setMaKhoa(e.target.value)}
                    className="ui-select"
                  >
                    <option value="V4">V4 – Viện CNTT &amp; TT</option>
                    <option value="K11">K11 – Khoa Vũ khí</option>
                    <option value="K1">K1 – Khoa Hóa Lý KT</option>
                    <option value="K2">K2 – Khoa Cơ khí</option>
                  </select>
                </div>
                <div>
                  <label className="ui-label">Phân loại mức độ mật</label>
                  <select
                    value={mucDoMat}
                    onChange={(e) => setMucDoMat(e.target.value)}
                    className="ui-select"
                  >
                    <option value="Thường">Thường</option>
                    <option value="Hạn chế">Hạn chế</option>
                    <option value="Mật">Mật</option>
                  </select>
                </div>
              </div>
              <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                <div>
                  <label className="ui-label">Mục tiêu &amp; Nội dung (*)</label>
                  <input
                    type="text"
                    required
                    value={mucTieu}
                    onChange={(e) => setMucTieu(e.target.value)}
                    className="ui-input"
                  />
                </div>
                <div>
                  <label className="ui-label">Sản phẩm dự kiến (*)</label>
                  <input
                    type="text"
                    required
                    value={sanPham}
                    onChange={(e) => setSanPham(e.target.value)}
                    className="ui-input"
                  />
                </div>
              </div>
              <div>
                <button type="submit" className="ui-btn-primary">
                  <Send className="w-4 h-4" /> Gửi Phiếu đề xuất đề tài
                </button>
              </div>
            </form>
          )}

          <div className="ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                Danh mục đề tài đề xuất &amp; Thực hiện năm học 2025–2026 ({proposals.length})
              </h3>
              <button
                type="button"
                onClick={() =>
                  openPrintUrl(
                    `/api/m1/proposals/export?maNamHoc=2025-2026${
                      user.MaVaiTro === 'TK' ? `&maDonVi=${encodeURIComponent(user.MaDonVi)}` : ''
                    }`
                  )
                }
                className="ui-btn-secondary py-1.5 px-3 text-xs"
              >
                <Printer className="w-3.5 h-3.5" /> Xuất Danh mục đề xuất
              </button>
            </div>
            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    <th>ID / Mã ĐT</th>
                    <th>Tên đề tài &amp; Sản phẩm</th>
                    <th className="text-center">Khoa</th>
                    <th>CB đề xuất (Định mức)</th>
                    <th className="text-center">Độ mật</th>
                    <th className="text-center">Xét chọn Khoa</th>
                    {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') && (
                      <th className="text-right">Hội đồng Khoa xét</th>
                    )}
                  </tr>
                </thead>
                <tbody>
                  {proposals.map((p) => (
                    <tr key={p.IdDeTai} className="hover:bg-slate-50/70">
                      <td className="font-mono font-bold text-[#075d3d]">
                        {p.MaDeTai || `#${p.IdDeTai}`}
                      </td>
                      <td>
                        <div className="font-semibold text-slate-900">{p.TenDeTai}</div>
                        <div className="text-xs text-slate-500 mt-0.5">SP: {p.SanPhamDuKien}</div>
                      </td>
                      <td className="text-center">
                        <span className="ui-badge-neutral">{p.MaDonVi}</span>
                      </td>
                      <td className="text-xs">
                        <div className="font-medium text-slate-800">{p.TenCanBoDeXuat || '–'}</div>
                        {p.SoDeTaiDangHDChinh != null && (
                          <div className="text-slate-500">Đang HD: {p.SoDeTaiDangHDChinh}/3</div>
                        )}
                      </td>
                      <td className="text-center">
                        <span
                          className={
                            p.MucDoMat === 'Mật'
                              ? 'ui-badge-danger'
                              : p.MucDoMat === 'Hạn chế'
                              ? 'ui-badge-warning'
                              : 'ui-badge-neutral'
                          }
                        >
                          {p.MucDoMat}
                        </span>
                      </td>
                      <td className="text-center">
                        <span
                          className={
                            p.KetQuaXetChon === 'Đạt'
                              ? 'ui-badge-success'
                              : p.KetQuaXetChon === 'Không chọn'
                              ? 'ui-badge-danger'
                              : 'ui-badge-warning'
                          }
                        >
                          {p.KetQuaXetChon}
                        </span>
                      </td>
                      {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') && (
                        <td className="text-right space-x-1.5 whitespace-nowrap">
                          <button
                            type="button"
                            onClick={() => handleSelectProposal(p.IdDeTai, 'Đạt')}
                            className="rounded-md bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold px-2.5 py-1"
                          >
                            Chọn
                          </button>
                          <button
                            type="button"
                            onClick={() => handleSelectProposal(p.IdDeTai, 'Không chọn')}
                            className="rounded-md bg-slate-200 hover:bg-slate-300 text-slate-700 text-xs font-semibold px-2.5 py-1"
                          >
                            Loại
                          </button>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </>
      )}

      {/* PHẦN 2: THẨM ĐỊNH & PHÊ DUYỆT CẤP MÃ R5 */}
      {mode === 'duyet-dang-ky' && (
        <>
          <div className="ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                Danh sách Phiếu đăng ký đề tài cần xác nhận / thẩm định ({regs.length})
              </h3>
              <input
                type="text"
                value={lyDoTraLai}
                onChange={(e) => setLyDoTraLai(e.target.value)}
                placeholder="Nhập lý do nếu trả lại phiếu..."
                className="ui-input max-w-xs text-xs py-1.5"
              />
            </div>

            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    {user.MaVaiTro === 'QL' && <th className="w-10 text-center">Chọn</th>}
                    <th>Số phiếu</th>
                    <th>Đề tài &amp; Khoa</th>
                    <th>Nhóm Học viên</th>
                    <th>CBHD</th>
                    <th className="text-center">Trạng thái</th>
                    <th className="text-right">Thao tác duyệt</th>
                  </tr>
                </thead>
                <tbody>
                  {regs.map((r: any) => {
                    const so = r.Phieu.SoPhieuDK;
                    const checked = selectedPhieus.includes(so);
                    return (
                      <tr key={so} className="hover:bg-slate-50/70">
                        {user.MaVaiTro === 'QL' && (
                          <td className="text-center">
                            {r.Phieu.TrangThai !== 'Đã duyệt' && (
                              <input
                                type="checkbox"
                                checked={checked}
                                onChange={(e) =>
                                  setSelectedPhieus(
                                    e.target.checked
                                      ? [...selectedPhieus, so]
                                      : selectedPhieus.filter((x) => x !== so)
                                  )
                                }
                                className="w-4 h-4 rounded border-slate-300 accent-[#075d3d]"
                              />
                            )}
                          </td>
                        )}
                        <td className="font-mono font-bold text-slate-900">{so}</td>
                        <td>
                          <div className="font-semibold text-slate-900">
                            {r.Phieu.MaDeTai ? (
                              <span className="text-[#075d3d] mr-1">[{r.Phieu.MaDeTai}]</span>
                            ) : (
                              <span className="text-amber-600 mr-1">(Chưa cấp mã)</span>
                            )}
                            {r.Phieu.TenDeTai}
                          </div>
                          <div className="text-xs text-slate-500 mt-0.5">{r.Phieu.TenDonVi}</div>
                        </td>
                        <td className="text-xs space-y-0.5">
                          {r.ThanhVien.map((m: any) => (
                            <div key={m.MaHocVien}>
                              <span className="font-medium text-slate-800">{m.HoTen}</span> (
                              {m.TenLop}, TBC {m.DiemTBC}) · <b>{m.VaiTro}</b>
                            </div>
                          ))}
                        </td>
                        <td className="text-xs">
                          {r.CanBoHuongDan.map((c: any) => (
                            <div key={c.MaCanBo}>
                              {c.HoTen} ({c.LoaiHuongDan})
                            </div>
                          ))}
                        </td>
                        <td className="text-center">
                          <span
                            className={
                              r.Phieu.TrangThai === 'Đã duyệt'
                                ? 'ui-badge-success'
                                : r.Phieu.TrangThai === 'Bị trả lại'
                                ? 'ui-badge-danger'
                                : 'ui-badge-info'
                            }
                          >
                            {r.Phieu.TrangThai}
                          </span>
                        </td>
                        <td className="text-right space-x-1.5 whitespace-nowrap">
                          <button
                            type="button"
                            onClick={() =>
                              openPrintUrl(`/api/m1/registrations/${encodeURIComponent(so)}/export`)
                            }
                            className="ui-btn-secondary py-1 px-2.5 text-xs"
                          >
                            <Printer className="w-3.5 h-3.5" /> In phiếu
                          </button>
                          {(user.MaVaiTro === 'TD' || user.MaVaiTro === 'QL') &&
                            r.Phieu.TrangThai === 'Đã nộp' && (
                              <button
                                type="button"
                                onClick={() => handleReviewReg(so, 'DON_VI_XAC_NHAN')}
                                className="rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold px-2.5 py-1.5"
                              >
                                Đơn vị XN
                              </button>
                            )}
                          {(user.MaVaiTro === 'TK' || user.MaVaiTro === 'QL') &&
                            (r.Phieu.TrangThai === 'Đơn vị xác nhận' ||
                              r.Phieu.TrangThai === 'Đã nộp') && (
                              <button
                                type="button"
                                onClick={() => handleReviewReg(so, 'KHOA_NHAN')}
                                className="rounded-lg bg-[#022c69] hover:bg-[#075d3d] text-white text-xs font-semibold px-2.5 py-1.5"
                              >
                                Khoa nhận
                              </button>
                            )}
                          {(user.MaVaiTro === 'TD' ||
                            user.MaVaiTro === 'TK' ||
                            user.MaVaiTro === 'QL') &&
                            r.Phieu.TrangThai !== 'Đã duyệt' && (
                              <button
                                type="button"
                                onClick={() => handleReviewReg(so, 'TRA_LAI')}
                                className="ui-btn-danger py-1 px-2.5 text-xs"
                              >
                                Trả lại
                              </button>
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
                <div className="flex flex-wrap items-center gap-3 text-sm">
                  <span className="font-semibold text-slate-700">Số Quyết định phê duyệt:</span>
                  <input
                    type="text"
                    value={soQDPheDuyet}
                    onChange={(e) => setSoQDPheDuyet(e.target.value)}
                    className="ui-input w-48 font-semibold py-1.5"
                  />
                </div>
                <button
                  type="button"
                  disabled={selectedPhieus.length === 0}
                  onClick={handleApproveDecision}
                  className="ui-btn-primary"
                >
                  <FileCheck className="w-4 h-4" /> Phê duyệt &amp; Cấp mã ({selectedPhieus.length}{' '}
                  phiếu)
                </button>
              </div>
            )}
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
            <div className="ui-card p-5 space-y-3.5">
              <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
                <Sparkles className="w-4 h-4 text-[#075d3d]" />
                Tra cứu đối chiếu đề tài các năm học trước
              </h4>
              <div className="flex gap-2">
                <input
                  type="text"
                  value={tuKhoaTrung}
                  onChange={(e) => setTuKhoaTrung(e.target.value)}
                  className="ui-input"
                  placeholder="Nhập từ khóa tên đề tài / mục tiêu..."
                />
                <button type="button" onClick={handleCheckSimilar} className="ui-btn-navy shrink-0">
                  <Search className="w-4 h-4" /> Đối chiếu
                </button>
              </div>
              {similarTopics.length > 0 && (
                <div className="space-y-2 text-xs">
                  {similarTopics.map((s) => (
                    <div
                      key={s.IdDeTai}
                      className="p-3 rounded-lg bg-amber-50/80 border border-amber-200 text-slate-800"
                    >
                      <span className="font-bold text-amber-900">
                        [{s.MaNamHoc}] {s.MaDeTai || `#${s.IdDeTai}`}
                      </span>
                      : {s.TenDeTai} ({s.MaDonVi})
                    </div>
                  ))}
                </div>
              )}
            </div>

            <div className="ui-card p-5 space-y-3">
              <h4 className="ui-section-title border-b border-slate-100 pb-2.5">
                Quyết định phê duyệt danh mục đã ban hành
              </h4>
              <div className="divide-y divide-slate-100">
                {decisions.map((qd) => (
                  <div
                    key={qd.SoQD}
                    className="flex items-center justify-between py-2.5 text-xs gap-3"
                  >
                    <div>
                      <div className="font-bold text-slate-900 text-sm">{qd.SoQD}</div>
                      <div className="text-slate-500 mt-0.5">
                        Người ký: {qd.NguoiKy} · <b>{qd.SoDeTaiPheDuyet}</b> đề tài
                      </div>
                    </div>
                    <button
                      type="button"
                      onClick={() => openPrintUrl(`/api/m1/decisions/${encodeURIComponent(qd.SoQD)}`)}
                      className="ui-btn-secondary py-1.5 px-3 text-xs"
                    >
                      <Printer className="w-3.5 h-3.5" /> In Quyết định
                    </button>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  );
};
