import React, { useEffect, useState } from 'react';
import {
  AlertTriangle,
  ArrowLeft,
  ArrowRight,
  CheckCircle2,
  Printer,
  Save,
  Send,
  Trash2,
  UserPlus,
} from 'lucide-react';
import { apiDelete, apiGet, apiPost, openPrintUrl, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (statusText: string) => void;
}

// MÀN HÌNH 2 (HÌNH 4.5 MỤC 4.7): ĐĂNG KÝ ĐỀ TÀI 3 BƯỚC HIỆN ĐẠI
export const TopicRegistrationPage: React.FC<Props> = ({ user, onStatusChange }) => {
  const [step, setStep] = useState<1 | 2 | 3>(2);
  const [initData, setInitData] = useState<any | null>(null);
  const [myRegs, setMyRegs] = useState<any[]>([]);

  const [soPhieuDK, setSoPhieuDK] = useState<string | null>(null);
  const [laMoBoSung, setLaMoBoSung] = useState(false);
  const [selectedIdDeTai, setSelectedIdDeTai] = useState<number>(2007);
  const [tenDeTaiMoi, setTenDeTaiMoi] = useState('');
  const [maKhoaMoi, setMaKhoaMoi] = useState('V4');
  const [mucTieuMoi, setMucTieuMoi] = useState('');

  const [members, setMembers] = useState<{ MaHocVien: string; VaiTro: string }[]>([
    { MaHocVien: user.MaHocVien || '20210012', VaiTro: 'Chủ trì' },
    { MaHocVien: '20210045', VaiTro: 'Thành viên' },
  ]);
  const [newMemberCode, setNewMemberCode] = useState('20210089');
  const [maCBChinh, setMaCBChinh] = useState('CB0412');
  const [maCBPhu, setMaCBPhu] = useState('');

  const [validation, setValidation] = useState<any | null>(null);
  const [trangThaiHienTai, setTrangThaiHienTai] = useState('Nháp');
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const loadAll = async () => {
    const [init, regs] = await Promise.all([
      apiGet('/api/m1/registration-init?maNamHoc=2025-2026'),
      apiGet('/api/m1/registrations?maNamHoc=2025-2026'),
    ]);
    setInitData(init);
    setMyRegs(regs);
    if (
      init.DeTaiDeXuat?.length > 0 &&
      !init.DeTaiDeXuat.some((d: any) => d.IdDeTai === selectedIdDeTai)
    ) {
      setSelectedIdDeTai(init.DeTaiDeXuat[0].IdDeTai);
    }
  };

  useEffect(() => {
    loadAll();
  }, []);

  useEffect(() => {
    const canBos: { MaCanBo: string; LoaiHuongDan: string }[] = [];
    if (maCBChinh) canBos.push({ MaCanBo: maCBChinh, LoaiHuongDan: 'Chính' });
    if (maCBPhu && maCBPhu !== maCBChinh) canBos.push({ MaCanBo: maCBPhu, LoaiHuongDan: 'Phụ' });

    apiPost('/api/m1/registrations/validate', {
      MaNamHoc: '2025-2026',
      SoPhieuDK: soPhieuDK,
      IdDeTai: laMoBoSung ? null : selectedIdDeTai,
      ThanhVien: members,
      CanBoHuongDan: canBos,
    })
      .then((res) => {
        setValidation(res);
        onStatusChange(
          `Kiểm tra điều kiện: ${res.HopLe ? 'Đủ tiêu chuẩn đăng ký' : res.KetQuaChung} · Thành viên: ${
            members.length
          }/${initData?.ThamSo?.SoHVToiDa || 5} học viên`
        );
      })
      .catch(() => {});
  }, [members, maCBChinh, maCBPhu, selectedIdDeTai, laMoBoSung]);

  if (!initData) {
    return <div className="ui-card p-8 text-center text-sm text-slate-500">Đang tải danh mục đề tài đề xuất...</div>;
  }

  const currentTopic = initData.DeTaiDeXuat.find((d: any) => d.IdDeTai === selectedIdDeTai);
  const currentAdvisor = initData.DanhSachCanBo.find((c: any) => c.MaCanBo === maCBChinh);
  const advisorUsed = validation?.SoDeTaiCBHDChinhDangHD ?? currentAdvisor?.SoDeTaiDangHDChinh ?? 0;
  const advisorMax = initData.ThamSo.SoHDChinhToiDa || 3;

  const handleAddMember = () => {
    const code = newMemberCode.trim();
    if (!code) return;
    if (members.some((m) => m.MaHocVien.toLowerCase() === code.toLowerCase())) {
      setFeedback({ type: 'err', text: `Học viên ${code} đã có trong danh sách nhóm.` });
      return;
    }
    setMembers([...members, { MaHocVien: code, VaiTro: 'Thành viên' }]);
    setFeedback(null);
  };

  const handleSave = async (guiNopNgay: boolean): Promise<string | null> => {
    setFeedback(null);
    const canBos: { MaCanBo: string; LoaiHuongDan: string }[] = [];
    if (maCBChinh) canBos.push({ MaCanBo: maCBChinh, LoaiHuongDan: 'Chính' });
    if (maCBPhu && maCBPhu !== maCBChinh) canBos.push({ MaCanBo: maCBPhu, LoaiHuongDan: 'Phụ' });

    try {
      const res = await apiPost('/api/m1/registrations/save', {
        SoPhieuDK: soPhieuDK,
        MaNamHoc: '2025-2026',
        IdDeTai: laMoBoSung ? null : selectedIdDeTai,
        LaDeTaiMoBoSung: laMoBoSung,
        TenDeTaiMoi: tenDeTaiMoi,
        MaDonViChuTriMoi: maKhoaMoi,
        MucTieuMoi: mucTieuMoi,
        GuiNopNgay: guiNopNgay,
        ThanhVien: members,
        CanBoHuongDan: canBos,
      });
      setSoPhieuDK(res.SoPhieuDK);
      setTrangThaiHienTai(res.TrangThai);
      setFeedback({ type: 'ok', text: res.message });
      await loadAll();
      return res.SoPhieuDK as string;
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
      return null;
    }
  };

  const handleSaveAndPrint = async () => {
    if (soPhieuDK && trangThaiHienTai !== 'Nháp') {
      openPrintUrl(`/api/m1/registrations/${encodeURIComponent(soPhieuDK)}/export`);
      return;
    }
    const saved = await handleSave(false);
    const target = saved || soPhieuDK;
    if (target) {
      openPrintUrl(`/api/m1/registrations/${encodeURIComponent(target)}/export`);
    }
  };

  const handleDeleteDraft = async (soPhieu: string) => {
    try {
      const res = await apiDelete(`/api/m1/registrations/${soPhieu}`);
      setFeedback({ type: 'ok', text: res.message });
      if (soPhieuDK === soPhieu) {
        setSoPhieuDK(null);
        setTrangThaiHienTai('Nháp');
      }
      await loadAll();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  const stepsInfo = [
    { num: 1 as const, title: 'Chọn đề tài', desc: 'Danh mục khoa hoặc mở bổ sung' },
    { num: 2 as const, title: 'Thành viên & CBHD', desc: 'Tra cứu hồ sơ & kiểm tra điều kiện' },
    { num: 3 as const, title: 'Xem lại & Gửi nộp', desc: 'Hoàn tất phiếu đăng ký' },
  ];

  return (
    <div className="space-y-5">
      {/* Stepper 3 bước hiện đại */}
      <div className="ui-card p-4">
        <div className="grid grid-cols-1 md:grid-cols-3 gap-3">
          {stepsInfo.map((s) => {
            const active = step === s.num;
            const passed = step > s.num;
            return (
              <button
                key={s.num}
                type="button"
                onClick={() => setStep(s.num)}
                className={`flex items-center gap-3 p-3 rounded-xl border text-left transition ${
                  active
                    ? 'border-[#075d3d] bg-[#f0fdf4] shadow-sm'
                    : passed
                    ? 'border-[#E6EFEB] bg-[#F9FCFA]'
                    : 'border-slate-200 hover:bg-slate-50'
                }`}
              >
                <div
                  className={`w-8 h-8 rounded-full flex items-center justify-center text-xs font-bold shrink-0 ${
                    active
                      ? 'bg-[#075d3d] text-[#fcbb00]'
                      : passed
                      ? 'bg-[#087347] text-white'
                      : 'bg-slate-200 text-slate-600'
                  }`}
                >
                  {s.num}
                </div>
                <div>
                  <div className="text-sm font-bold text-slate-900">
                    Bước {s.num}. {s.title}
                  </div>
                  <div className="text-xs text-slate-500">{s.desc}</div>
                </div>
              </button>
            );
          })}
        </div>
      </div>

      {/* Thẻ đề tài đang chọn */}
      <div className="ui-card p-4 bg-gradient-to-r from-white to-[#f0fdf4] flex flex-wrap items-center justify-between gap-3">
        <div>
          <div className="text-xs font-semibold uppercase tracking-wider text-[#075d3d]">
            Đề tài đăng ký thực hiện
          </div>
          <div className="text-sm font-bold text-slate-900 mt-0.5">
            {!laMoBoSung && currentTopic
              ? `#${currentTopic.IdDeTai} – ${currentTopic.TenDeTai}`
              : `Mở bổ sung: ${tenDeTaiMoi || '(Chưa nhập tên đề tài)'}`}
          </div>
        </div>
        {!laMoBoSung && currentTopic && (
          <div className="flex items-center gap-2 text-xs">
            <span className="ui-badge-neutral">Đơn vị: {currentTopic.MaDonVi}</span>
            <span className="ui-badge-info">CB đề xuất: {currentTopic.TenCBDeXuat || '–'}</span>
          </div>
        )}
      </div>

      {/* BƯỚC 1 */}
      {step === 1 && (
        <div className="ui-card p-5 space-y-4">
          <div className="flex flex-wrap items-center gap-6 text-sm">
            <label className="flex items-center gap-2 font-semibold text-slate-800 cursor-pointer">
              <input
                type="radio"
                checked={!laMoBoSung}
                onChange={() => setLaMoBoSung(false)}
                className="accent-[#075d3d]"
              />
              Chọn từ Danh mục đề tài đề xuất của Khoa/Viện
            </label>
            <label className="flex items-center gap-2 font-semibold text-slate-800 cursor-pointer">
              <input
                type="radio"
                checked={laMoBoSung}
                onChange={() => setLaMoBoSung(true)}
                className="accent-[#075d3d]"
              />
              Đề xuất mở bổ sung đề tài mới
            </label>
          </div>

          {!laMoBoSung ? (
            <div className="space-y-3">
              <div>
                <label className="ui-label">Danh sách đề tài được Hội đồng Khoa xét chọn</label>
                <select
                  value={selectedIdDeTai}
                  onChange={(e) => {
                    const id = Number(e.target.value);
                    setSelectedIdDeTai(id);
                    const found = initData.DeTaiDeXuat.find((d: any) => d.IdDeTai === id);
                    if (found?.MaCBDeXuat) setMaCBChinh(found.MaCBDeXuat);
                  }}
                  className="ui-select"
                >
                  {initData.DeTaiDeXuat.map((d: any) => (
                    <option key={d.IdDeTai} value={d.IdDeTai}>
                      [{d.MaDonVi}] {d.TenDeTai} (Lĩnh vực: {d.LinhVuc})
                    </option>
                  ))}
                </select>
              </div>
              {currentTopic && (
                <div className="rounded-xl bg-slate-50 border border-slate-200 p-4 text-xs space-y-1.5 text-slate-700">
                  <div>
                    <b className="text-slate-900">Mục tiêu nghiên cứu:</b> {currentTopic.MucTieu}
                  </div>
                  <div>
                    <b className="text-slate-900">Sản phẩm dự kiến:</b>{' '}
                    {currentTopic.SanPhamDuKien}
                  </div>
                </div>
              )}
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
              <div className="md:col-span-2">
                <label className="ui-label">Tên đề tài mở bổ sung (*)</label>
                <input
                  type="text"
                  value={tenDeTaiMoi}
                  onChange={(e) => setTenDeTaiMoi(e.target.value)}
                  className="ui-input"
                  placeholder="Nhập tên đề tài nghiên cứu..."
                />
              </div>
              <div>
                <label className="ui-label">Khoa / Viện chủ trì (*)</label>
                <select
                  value={maKhoaMoi}
                  onChange={(e) => setMaKhoaMoi(e.target.value)}
                  className="ui-select"
                >
                  {initData.DanhSachKhoa.map((k: any) => (
                    <option key={k.MaDonVi} value={k.MaDonVi}>
                      {k.MaDonVi} – {k.TenDonVi}
                    </option>
                  ))}
                </select>
              </div>
              <div className="md:col-span-3">
                <label className="ui-label">Mục tiêu &amp; Nội dung chính</label>
                <textarea
                  rows={2}
                  value={mucTieuMoi}
                  onChange={(e) => setMucTieuMoi(e.target.value)}
                  className="ui-input"
                />
              </div>
            </div>
          )}

          <div className="flex justify-end pt-2">
            <button type="button" onClick={() => setStep(2)} className="ui-btn-primary">
              Tiếp tục sang Bước 2 <ArrowRight className="w-4 h-4" />
            </button>
          </div>
        </div>
      )}

      {/* BƯỚC 2 & BƯỚC 3 */}
      {(step === 2 || step === 3) && (
        <>
          <div className="ui-card overflow-hidden">
            <div className="ui-card-header">
              <h3 className="ui-section-title">
                Danh sách học viên tham gia đề tài ({members.length}/{initData.ThamSo.SoHVToiDa})
              </h3>
            </div>

            <div className="overflow-x-auto">
              <table className="ui-table">
                <thead>
                  <tr>
                    <th>Mã HV</th>
                    <th>Họ và tên</th>
                    <th>Lớp</th>
                    <th className="text-center">Điểm TBC</th>
                    <th className="text-center">Vai trò</th>
                    <th className="text-center">Kiểm tra tiêu chuẩn</th>
                    {step === 2 && <th className="text-right">Thao tác</th>}
                  </tr>
                </thead>
                <tbody>
                  {(validation?.ChiTietHocVien || []).map((hv: any, idx: number) => (
                    <tr
                      key={hv.MaHocVien}
                      className={!hv.DatTieuChuan ? 'bg-rose-50/60' : 'hover:bg-slate-50/70'}
                    >
                      <td className="font-mono font-semibold text-slate-800">{hv.MaHocVien}</td>
                      <td>
                        <span className="font-semibold text-slate-900">
                          {hv.HoTen || '(Không tìm thấy)'}
                        </span>
                        {hv.HeDaoTao === 'Quốc tế' && (
                          <span className="ui-badge-info ml-2">Hệ Quốc tế</span>
                        )}
                      </td>
                      <td>{hv.TenLop || '–'}</td>
                      <td className="text-center font-bold text-slate-900">
                        {hv.DiemTBC?.toFixed(2)}
                      </td>
                      <td className="text-center">
                        {step === 2 ? (
                          <select
                            value={members[idx]?.VaiTro || hv.VaiTro}
                            onChange={(e) => {
                              const next = [...members];
                              next[idx] = { ...next[idx], VaiTro: e.target.value };
                              setMembers(next);
                            }}
                            className="rounded-lg border border-slate-300 bg-white px-2.5 py-1 text-xs font-medium"
                          >
                            <option value="Chủ trì">Chủ trì</option>
                            <option value="Thành viên">Thành viên</option>
                          </select>
                        ) : (
                          <span className="ui-badge-neutral">{hv.VaiTro}</span>
                        )}
                      </td>
                      <td className="text-center">
                        {hv.DatTieuChuan ? (
                          <span className="ui-badge-success">Đạt</span>
                        ) : (
                          <span className="ui-badge-danger">Không đạt</span>
                        )}
                      </td>
                      {step === 2 && (
                        <td className="text-right">
                          <button
                            type="button"
                            onClick={() => setMembers(members.filter((_, i) => i !== idx))}
                            className="inline-flex items-center gap-1 text-xs font-semibold text-rose-600 hover:text-rose-800"
                          >
                            <Trash2 className="w-3.5 h-3.5" /> Bỏ
                          </button>
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {/* Khu vực thêm học viên ngay dưới chân bảng */}
            {step === 2 && (
              <div className="px-5 py-3.5 bg-slate-50/70 border-t border-slate-100 flex flex-wrap items-center gap-3">
                <select
                  value={newMemberCode}
                  onChange={(e) => setNewMemberCode(e.target.value)}
                  className="ui-select max-w-md bg-white"
                >
                  {initData.DanhSachHocVien.map((hv: any) => (
                    <option key={hv.MaHocVien} value={hv.MaHocVien}>
                      {hv.MaHocVien} – {hv.HoTen} ({hv.TenLop}, TBC: {hv.DiemTBC}, Hệ {hv.HeDaoTao})
                    </option>
                  ))}
                </select>
                <button type="button" onClick={handleAddMember} className="ui-btn-secondary">
                  <UserPlus className="w-4 h-4" /> + Thêm thành viên
                </button>
                <span className="text-xs text-slate-500">
                  Chọn học viên trong danh sách để thêm vào nhóm thực hiện đề tài.
                </span>
              </div>
            )}
          </div>

          {/* Cảnh báo đỏ khi vi phạm R1/R2/R3/R4 */}
          {validation && !validation.HopLe && (
            <div className="ui-alert-error font-semibold">
              <AlertTriangle className="w-5 h-5 text-rose-600 shrink-0 mt-0.5" />
              <div className="space-y-1">
                {validation.DanhSachLoi.map((loi: string, i: number) => (
                  <div key={i}>[!] {loi}</div>
                ))}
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

          {/* Chọn CBHD & Thanh tiến trình định mức */}
          <div className="ui-card p-5 grid grid-cols-1 md:grid-cols-2 gap-4">
            <div>
              <label className="ui-label">
                Cán bộ hướng dẫn chính (Định mức tối đa {advisorMax} đề tài/năm)
              </label>
              <select
                disabled={step === 3}
                value={maCBChinh}
                onChange={(e) => setMaCBChinh(e.target.value)}
                className="ui-select"
              >
                {initData.DanhSachCanBo.map((cb: any) => (
                  <option key={cb.MaCanBo} value={cb.MaCanBo}>
                    {cb.MaCanBo} – {cb.HoTen} (đang hướng dẫn {cb.SoDeTaiDangHDChinh}/{advisorMax}{' '}
                    đề tài)
                  </option>
                ))}
              </select>
              {currentAdvisor && (
                <div className="mt-2 flex items-center gap-3 text-xs text-slate-600">
                  <span>
                    Tải hướng dẫn của <b>{currentAdvisor.HoTen}</b>:
                  </span>
                  <div className="flex-1 max-w-[140px] h-2 bg-slate-200 rounded-full overflow-hidden">
                    <div
                      className={`h-full rounded-full ${
                        advisorUsed >= advisorMax ? 'bg-rose-500' : 'bg-[#075d3d]'
                      }`}
                      style={{ width: `${Math.min(100, (advisorUsed / advisorMax) * 100)}%` }}
                    />
                  </div>
                  <span className="font-bold">
                    {advisorUsed}/{advisorMax} đề tài
                  </span>
                </div>
              )}
            </div>

            <div>
              <label className="ui-label">Cán bộ hướng dẫn phụ (Tùy chọn)</label>
              <select
                disabled={step === 3}
                value={maCBPhu}
                onChange={(e) => setMaCBPhu(e.target.value)}
                className="ui-select"
              >
                <option value="">-- Không có CBHD phụ --</option>
                {initData.DanhSachCanBo
                  .filter((cb: any) => cb.MaCanBo !== maCBChinh)
                  .map((cb: any) => (
                    <option key={cb.MaCanBo} value={cb.MaCanBo}>
                      {cb.MaCanBo} – {cb.HoTen} ({cb.TenDonVi})
                    </option>
                  ))}
              </select>
            </div>
          </div>

          {/* Thanh luồng trạng thái trực quan */}
          <div className="ui-card px-5 py-3 flex flex-wrap items-center justify-between gap-3 text-xs">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-semibold text-slate-500 mr-1">Luồng duyệt phiếu:</span>
              {['Nháp', 'Đã nộp', 'Đơn vị xác nhận', 'Khoa nhận', 'Đã duyệt / Bị trả lại'].map(
                (st, idx) => {
                  const active = st.includes(trangThaiHienTai);
                  return (
                    <React.Fragment key={st}>
                      {idx > 0 && <span className="text-slate-300">→</span>}
                      <span className={active ? 'ui-badge-info' : 'text-slate-500'}>{st}</span>
                    </React.Fragment>
                  );
                }
              )}
            </div>
          </div>

          {/* Nút thao tác */}
          <div className="ui-card p-4 flex flex-wrap items-center justify-between gap-3">
            <div className="flex flex-wrap items-center gap-2.5">
              <button
                type="button"
                onClick={() => setStep(step === 3 ? 2 : 1)}
                className="ui-btn-secondary"
              >
                <ArrowLeft className="w-4 h-4" /> Quay lại
              </button>
              <button
                type="button"
                onClick={() => handleSave(false)}
                className="ui-btn-secondary"
              >
                <Save className="w-4 h-4" /> Lưu nháp
              </button>
              <button
                type="button"
                onClick={handleSaveAndPrint}
                className="ui-btn-secondary"
              >
                <Printer className="w-4 h-4" /> Lưu &amp; In phiếu
              </button>
            </div>

            <div className="flex items-center gap-2.5">
              <button
                type="button"
                onClick={() => setStep(step === 2 ? 3 : 2)}
                className="ui-btn-secondary"
              >
                {step === 2 ? 'Xem lại (Bước 3)' : 'Chỉnh sửa'}
              </button>
              <button
                type="button"
                disabled={!validation?.HopLe}
                onClick={() => handleSave(true)}
                className="ui-btn-primary px-6"
              >
                <Send className="w-4 h-4" /> Gửi nộp phiếu đăng ký
              </button>
            </div>
          </div>
        </>
      )}

      {/* Danh sách các phiếu đã tạo */}
      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            Phiếu đăng ký của tôi / đơn vị ({myRegs.length})
          </h3>
        </div>
        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th>Số phiếu</th>
                <th>Đề tài</th>
                <th>Nhóm học viên</th>
                <th className="text-center">KQ Kiểm tra</th>
                <th className="text-center">Trạng thái</th>
                <th className="text-right">Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {myRegs.map((r: any) => (
                <tr key={r.Phieu.SoPhieuDK} className="hover:bg-slate-50/70">
                  <td className="font-mono font-semibold text-slate-800">
                    {r.Phieu.SoPhieuDK}
                  </td>
                  <td>
                    <span className="font-semibold text-slate-900">
                      {r.Phieu.MaDeTai ? `[${r.Phieu.MaDeTai}] ` : ''}
                      {r.Phieu.TenDeTai}
                    </span>
                  </td>
                  <td className="text-xs">
                    {r.ThanhVien.map((m: any) => `${m.HoTen} (${m.VaiTro})`).join(', ')}
                  </td>
                  <td className="text-center">
                    <span
                      className={
                        r.Phieu.KetQuaKiemTra === 'Đạt'
                          ? 'ui-badge-success'
                          : 'ui-badge-danger'
                      }
                    >
                      {r.Phieu.KetQuaKiemTra}
                    </span>
                  </td>
                  <td className="text-center">
                    <span className="ui-badge-neutral">{r.Phieu.TrangThai}</span>
                    {r.Phieu.LyDoTraLai && (
                      <div className="text-xs text-rose-600 mt-1">{r.Phieu.LyDoTraLai}</div>
                    )}
                  </td>
                  <td className="text-right space-x-1.5 whitespace-nowrap">
                    <button
                      type="button"
                      onClick={() =>
                        openPrintUrl(
                          `/api/m1/registrations/${encodeURIComponent(r.Phieu.SoPhieuDK)}/export`
                        )
                      }
                      className="ui-btn-secondary py-1 px-2.5 text-xs"
                    >
                      <Printer className="w-3.5 h-3.5" /> In phiếu
                    </button>
                    {r.Phieu.TrangThai === 'Nháp' ? (
                      <button
                        type="button"
                        onClick={() => handleDeleteDraft(r.Phieu.SoPhieuDK)}
                        className="ui-btn-danger py-1 px-2.5 text-xs"
                      >
                        <Trash2 className="w-3.5 h-3.5" /> Xóa nháp
                      </button>
                    ) : (
                      <span className="text-xs text-slate-400">Đã khóa xóa</span>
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
