import React, { useEffect, useState } from 'react';
import { AlertTriangle, CheckCircle2, Save, Sliders, Users } from 'lucide-react';
import { apiGet, apiPut, UserSession } from '../api';

interface Props {
  user: UserSession;
  onStatusChange: (s: string) => void;
}

export const M7SystemParamsPage: React.FC<Props> = ({ onStatusChange }) => {
  const [cat, setCat] = useState<any | null>(null);
  const [params, setParams] = useState<any | null>(null);
  const [feedback, setFeedback] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  const loadCatalogs = async () => {
    const res = await apiGet('/api/m7/catalogs?maNamHoc=2025-2026');
    setCat(res);
    const nh = res.NamHocs?.find((x: any) => x.MaNamHoc === '2025-2026') || res.NamHocs?.[0];
    setParams(nh);
    onStatusChange(
      `Quản lý danh mục dùng chung & cấu hình quy định năm học ${nh?.MaNamHoc}`
    );
  };

  useEffect(() => {
    loadCatalogs();
  }, []);

  const handleSaveParams = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const res = await apiPut(`/api/m7/academic-years/${params.MaNamHoc}`, params);
      setFeedback({ type: 'ok', text: res.message });
      await loadCatalogs();
    } catch (err: any) {
      setFeedback({ type: 'err', text: err.message });
    }
  };

  if (!cat || !params) {
    return <div className="ui-card p-8 text-center text-sm text-slate-500">Đang tải danh mục &amp; tham số...</div>;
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

      <form onSubmit={handleSaveParams} className="ui-card p-5 space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-3">
          <h3 className="ui-section-title">
            <Sliders className="w-4 h-4 text-[#075d3d]" />
            Cấu hình Định mức &amp; Ngưỡng quy định Năm học {params.MaNamHoc}
          </h3>
          <button type="submit" className="ui-btn-primary">
            <Save className="w-4 h-4" /> Lưu Tham số Năm học
          </button>
        </div>

        <div className="grid grid-cols-2 md:grid-cols-5 gap-4">
          {[
            ['NguongCTThuong', 'Ngưỡng Chủ trì (Thường)'],
            ['NguongCTQT', 'Ngưỡng Chủ trì (Quốc tế)'],
            ['NguongTVThuong', 'Ngưỡng Thành viên (Thường)'],
            ['NguongTVQT', 'Ngưỡng Thành viên (Quốc tế)'],
            ['SoDeTaiToiDaHV', 'Số ĐT tối đa / 1 HV'],
            ['SoChuTriToiDaHV', 'Số Chủ trì tối đa / 1 HV'],
            ['SoHVToiDa', 'Số HV tối đa / 1 ĐT'],
            ['SoCBHDToiDa', 'Số CBHD tối đa / 1 ĐT'],
            ['SoHDChinhToiDa', 'Định mức HD chính / CB'],
            ['NguongTienDo1', 'Ngưỡng tiến độ Đợt 1 (%)'],
            ['NguongTienDo2', 'Ngưỡng tiến độ Đợt 2 (%)'],
            ['TyLeBangKhen', 'Tỷ lệ Bằng khen (%)'],
            ['TyLeGiayKhen', 'Tỷ lệ Giấy khen (%)'],
          ].map(([field, label]) => (
            <div key={field}>
              <label className="ui-label">{label}</label>
              <input
                type="number"
                step="0.1"
                value={params[field]}
                onChange={(e) => setParams({ ...params, [field]: Number(e.target.value) })}
                className="ui-input font-semibold"
              />
            </div>
          ))}
          <div className="col-span-2">
            <label className="ui-label">Văn bản pháp lý căn cứ</label>
            <input
              type="text"
              value={params.VanBanCanCu}
              onChange={(e) => setParams({ ...params, VanBanCanCu: e.target.value })}
              className="ui-input"
            />
          </div>
        </div>
      </form>

      <div className="ui-card overflow-hidden">
        <div className="ui-card-header">
          <h3 className="ui-section-title">
            <Users className="w-4 h-4 text-[#075d3d]" />
            Danh mục Học viên &amp; Truy vết phân cấp Đơn vị ({cat.HocViens.length})
          </h3>
        </div>
        <div className="overflow-x-auto">
          <table className="ui-table">
            <thead>
              <tr>
                <th>Mã HV</th>
                <th>Họ và tên</th>
                <th className="text-center">Hệ đào tạo</th>
                <th>Phân cấp Lớp → Đại đội → Tiểu đoàn</th>
                <th className="text-center">Điểm TBC</th>
                <th className="text-center">Tình trạng</th>
              </tr>
            </thead>
            <tbody>
              {cat.HocViens.map((hv: any) => (
                <tr key={hv.MaHocVien} className="hover:bg-slate-50/70">
                  <td className="font-mono font-bold text-[#075d3d]">{hv.MaHocVien}</td>
                  <td className="font-semibold text-slate-900">{hv.HoTen}</td>
                  <td className="text-center">
                    <span
                      className={
                        hv.HeDaoTao === 'Quốc tế' ? 'ui-badge-info' : 'ui-badge-neutral'
                      }
                    >
                      {hv.HeDaoTao}
                    </span>
                  </td>
                  <td className="text-xs">
                    {hv.TenLop} → {hv.TenDaiDoi} → <b className="text-slate-900">{hv.TenTieuDoan}</b>
                  </td>
                  <td className="text-center font-bold text-slate-900">{hv.DiemTBC}</td>
                  <td className="text-center">
                    {hv.NoMon || hv.ViPhamKyLuat ? (
                      <span className="ui-badge-danger">Có vi phạm / nợ môn</span>
                    ) : (
                      <span className="ui-badge-success">Đủ điều kiện</span>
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
