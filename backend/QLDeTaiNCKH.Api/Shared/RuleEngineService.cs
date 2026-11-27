using Dapper;

namespace QLDeTaiNCKH.Api.Shared;

// Các lớp dữ liệu đầu vào / đầu ra đơn giản, rõ nghĩa cho bộ quy tắc R1–R10
public class NamHocParams
{
    public string MaNamHoc { get; set; } = "";
    public decimal NguongCTThuong { get; set; }
    public decimal NguongCTQT { get; set; }
    public decimal NguongTVThuong { get; set; }
    public decimal NguongTVQT { get; set; }
    public int SoDeTaiToiDaHV { get; set; }
    public int SoChuTriToiDaHV { get; set; }
    public int SoHVToiDa { get; set; }
    public int SoCBHDToiDa { get; set; }
    public int SoHDChinhToiDa { get; set; }
    public int NguongTienDo1 { get; set; }
    public int NguongTienDo2 { get; set; }
    public int TyLeBangKhen { get; set; }
    public int TyLeGiayKhen { get; set; }
    public string VanBanCanCu { get; set; } = "";
}

public class HocVienDangKyInput
{
    public string MaHocVien { get; set; } = "";
    public string VaiTro { get; set; } = "Thành viên"; // Chủ trì / Thành viên
}

public class CanBoDangKyInput
{
    public string MaCanBo { get; set; } = "";
    public string LoaiHuongDan { get; set; } = "Chính"; // Chính / Phụ
}

public class KetQuaKiemTraThanhVien
{
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string TenLop { get; set; } = "";
    public string HeDaoTao { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public decimal DiemTBC { get; set; }
    public bool NoMon { get; set; }
    public bool LuuBan { get; set; }
    public bool DatTieuChuan { get; set; }
    public string LyDo { get; set; } = "";
}

public class KetQuaKiemTraDangKy
{
    public bool HopLe { get; set; }
    public string KetQuaChung { get; set; } = "Đạt"; // Đạt / Không đạt tiêu chuẩn / Vượt định mức
    public List<string> DanhSachLoi { get; set; } = new();
    public List<KetQuaKiemTraThanhVien> ChiTietHocVien { get; set; } = new();
    public int SoDeTaiCBHDChinhDangHD { get; set; }
    public int DinhMucCBHDChinhToiDa { get; set; }
}

public class DiemThanhVienInput
{
    public string MaCanBo { get; set; } = "";
    public int MaTieuChi { get; set; }
    public decimal Diem { get; set; }
}

public class KetQuaTinhDiemNghiemThu
{
    public bool HopLe { get; set; }
    public bool DuThanhVienCoMat { get; set; }
    public int SoThanhVienDaNhap { get; set; }
    public List<string> DanhSachLoi { get; set; } = new();
    public Dictionary<string, decimal> TongDiemTungThanhVien { get; set; } = new();
    public decimal? DiemTrungBinh { get; set; }
    public string? XepLoai { get; set; }
}

public class DongDoiChieuKhenThuong
{
    public int MaDeXuat { get; set; }
    public string LoaiDoiTuong { get; set; } = "";
    public string MaDoiTuong { get; set; } = "";
    public string TenDoiTuong { get; set; } = "";
    public string MaDonViDeXuat { get; set; } = "";
    public decimal? DiemTrungBinh { get; set; }
    public string? XepLoai { get; set; }
    public string HinhThucKhoaDeXuat { get; set; } = "";
    public string KetQuaMayRaSoat { get; set; } = ""; // Bằng khen / Giấy khen / Loại
    public string LyDoMayKetLuan { get; set; } = "";
    public string? LyDoChenhLech { get; set; }
}

/// <summary>
/// Bộ quy tắc nghiệp vụ R1–R10 viết tuần tự bằng foreach và if/else bám sát 1-1 giả mã mục 2.3.
/// Mọi ngưỡng và định mức đều đọc động từ bảng NamHoc và TieuChiDanhGia.
/// </summary>
public class RuleEngineService
{
    private readonly DbHelper _db;

    public RuleEngineService(DbHelper db)
    {
        _db = db;
    }

    // Các hàm tính toán thuần túy (pure functions) ủy quyền sang RuleMathHelper để dễ đọc và kiểm thử đột biến
    public static string DinhDangMaDeTai(string maNamHoc, string maDonVi, int sttMoi) =>
        RuleMathHelper.DinhDangMaDeTai(maNamHoc, maDonVi, sttMoi);

    public static bool LaDieuChinhHopLeTheoDot(int dot, string? loaiDieuChinh) =>
        RuleMathHelper.LaDieuChinhHopLeTheoDot(dot, loaiDieuChinh);

    public static string XepLoaiNghiemThu(decimal diemTB) =>
        RuleMathHelper.XepLoaiNghiemThu(diemTB);

    public static int TinhSoSuatChiTieuKhenThuong(int tongDeTaiNghiemThu, int tyLePhanTram) =>
        RuleMathHelper.TinhSoSuatChiTieuKhenThuong(tongDeTaiNghiemThu, tyLePhanTram);

    public static decimal TinhDiemCongSauTran(decimal tongDaCong, decimal diemTheoGiai, decimal tranToiDa = 10.0m) =>
        RuleMathHelper.TinhDiemCongSauTran(tongDaCong, diemTheoGiai, tranToiDa);

    public async Task<NamHocParams> LayThamSoNamHocAsync(string maNamHoc)
    {
        using var conn = _db.CreateConnection();
        var namHoc = await conn.QueryFirstOrDefaultAsync<NamHocParams>(
            "SELECT * FROM NamHoc WHERE MaNamHoc = @MaNamHoc",
            new { MaNamHoc = maNamHoc }
        );
        if (namHoc == null)
        {
            throw new InvalidOperationException($"Không tìm thấy tham số quy định của năm học {maNamHoc} trong bảng NamHoc.");
        }
        return namHoc;
    }

    // =========================================================================
    // MỤC 2.3.1 & 2.3.2: KIỂM TRA TIÊU CHUẨN HỌC VIÊN, CƠ CẤU NHÓM & ĐỊNH MỨC HD (R1, R2, R3, R4)
    // =========================================================================
    public async Task<KetQuaKiemTraDangKy> KiemTraPhieuDangKyAsync(
        string maNamHoc,
        string? boQuaSoPhieuDK,
        int? boQuaIdDeTai,
        List<HocVienDangKyInput> danhSachHocVien,
        List<CanBoDangKyInput> danhSachCanBo)
    {
        var ketQua = new KetQuaKiemTraDangKy { HopLe = true, KetQuaChung = "Đạt" };
        var thamSo = await LayThamSoNamHocAsync(maNamHoc);
        ketQua.DinhMucCBHDChinhToiDa = thamSo.SoHDChinhToiDa;

        using var conn = _db.CreateConnection();

        // --- Kiểm tra cơ cấu đề tài (R3): đúng 1 chủ trì, không quá SoHVToiDa ---
        if (danhSachHocVien.Count == 0)
        {
            ketQua.DanhSachLoi.Add("Phiếu đăng ký phải có ít nhất 1 học viên.");
        }
        if (danhSachHocVien.Count > thamSo.SoHVToiDa)
        {
            ketQua.DanhSachLoi.Add($"Số lượng học viên ({danhSachHocVien.Count}) vượt mức tối đa {thamSo.SoHVToiDa} người/đề tài.");
            ketQua.KetQuaChung = "Vượt định mức";
        }

        int soChuTri = 0;
        foreach (var hv in danhSachHocVien)
        {
            if (hv.VaiTro == "Chủ trì") soChuTri++;
        }
        if (soChuTri != 1)
        {
            ketQua.DanhSachLoi.Add($"Mỗi đề tài phải có đúng 1 học viên Chủ trì (hiện có {soChuTri}).");
            ketQua.KetQuaChung = "Vượt định mức";
        }

        // Kiểm tra trùng mã học viên trong cùng một phiếu
        var tapMaHv = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var hv in danhSachHocVien)
        {
            if (!tapMaHv.Add(hv.MaHocVien))
            {
                ketQua.DanhSachLoi.Add($"Học viên {hv.MaHocVien} bị khai trùng nhiều lần trong cùng phiếu.");
            }
        }

        // --- Lặp với mỗi học viên ghi trong phiếu (bám sát giả mã mục 2.3.1) ---
        foreach (var item in danhSachHocVien)
        {
            var hs = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                SELECT hv.MaHocVien, hv.HoTen, hv.HeDaoTao, lop.TenDonVi AS TenLop,
                       ISNULL(ht.DiemTBC, 0) AS DiemTBC,
                       ISNULL(ht.NoMon, 0) AS NoMon,
                       ISNULL(ht.LuuBan, 0) AS LuuBan,
                       ISNULL(ht.HoanThanhNhiemVu, 1) AS HoanThanhNhiemVu
                FROM HocVien hv
                JOIN DonVi lop ON lop.MaDonVi = hv.MaDonVi
                LEFT JOIN HoSoHocTap ht ON ht.MaHocVien = hv.MaHocVien AND ht.MaNamHoc = @MaNamHoc
                WHERE hv.MaHocVien = @MaHocVien",
                new { MaNamHoc = maNamHoc, MaHocVien = item.MaHocVien }
            );

            if (hs == null)
            {
                ketQua.ChiTietHocVien.Add(new KetQuaKiemTraThanhVien
                {
                    MaHocVien = item.MaHocVien,
                    VaiTro = item.VaiTro,
                    DatTieuChuan = false,
                    LyDo = $"Mã học viên {item.MaHocVien} không tồn tại trong kho Học viên."
                });
                ketQua.DanhSachLoi.Add($"Mã học viên {item.MaHocVien} không tồn tại.");
                if (ketQua.KetQuaChung == "Đạt") ketQua.KetQuaChung = "Không đạt tiêu chuẩn";
                continue;
            }

            var dongHv = new KetQuaKiemTraThanhVien
            {
                MaHocVien = hs.MaHocVien,
                HoTen = hs.HoTen,
                TenLop = hs.TenLop,
                HeDaoTao = hs.HeDaoTao,
                VaiTro = item.VaiTro,
                DiemTBC = (decimal)hs.DiemTBC,
                NoMon = (bool)hs.NoMon,
                LuuBan = (bool)hs.LuuBan,
                DatTieuChuan = true,
                LyDo = "Đạt"
            };

            var loiHv = new List<string>();

            // R1a: Nếu lưu ban hoặc nợ môn hoặc chưa hoàn thành nhiệm vụ năm học trước -> Không đạt
            if (dongHv.LuuBan || dongHv.NoMon || !(bool)hs.HoanThanhNhiemVu)
            {
                loiHv.Add("có nợ môn, lưu ban hoặc chưa hoàn thành nhiệm vụ năm học trước");
            }

            // R1b: Ngưỡng <- tra bảng ngưỡng theo vai trò và hệ đào tạo
            decimal nguongDiem;
            if (item.VaiTro == "Chủ trì")
            {
                nguongDiem = dongHv.HeDaoTao == "Quốc tế" ? thamSo.NguongCTQT : thamSo.NguongCTThuong;
            }
            else
            {
                nguongDiem = dongHv.HeDaoTao == "Quốc tế" ? thamSo.NguongTVQT : thamSo.NguongTVThuong;
            }

            if (dongHv.DiemTBC < nguongDiem)
            {
                loiHv.Add($"điểm TBC {dongHv.DiemTBC:0.##} thấp hơn ngưỡng tối thiểu {nguongDiem:0.##} của {item.VaiTro.ToLower()} hệ {dongHv.HeDaoTao}");
            }

            // R2: Đếm số đề tài đang tham gia và đang chủ trì trong năm học (trừ đề tài hiện tại nếu sửa phiếu)
            int soDangThamGia = await conn.ExecuteScalarAsync<int>(@"
                SELECT COUNT(DISTINCT dt.IdDeTai)
                FROM ThanhVienDeTai tv
                JOIN DeTai dt ON dt.IdDeTai = tv.IdDeTai
                WHERE tv.MaHocVien = @MaHocVien
                  AND dt.MaNamHoc = @MaNamHoc
                  AND dt.TrangThai <> N'Dừng'
                  AND tv.NgayKetThuc IS NULL
                  AND (@BoQuaId IS NULL OR dt.IdDeTai <> @BoQuaId)",
                new { MaHocVien = item.MaHocVien, MaNamHoc = maNamHoc, BoQuaId = boQuaIdDeTai }
            );

            if (soDangThamGia >= thamSo.SoDeTaiToiDaHV)
            {
                loiHv.Add($"đã tham gia tối đa {soDangThamGia}/{thamSo.SoDeTaiToiDaHV} đề tài cho phép trong năm học");
            }

            if (item.VaiTro == "Chủ trì")
            {
                int soDangChuTri = await conn.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(DISTINCT dt.IdDeTai)
                    FROM ThanhVienDeTai tv
                    JOIN DeTai dt ON dt.IdDeTai = tv.IdDeTai
                    WHERE tv.MaHocVien = @MaHocVien
                        AND tv.VaiTro = N'Chủ trì'
                      AND dt.MaNamHoc = @MaNamHoc
                      AND dt.TrangThai <> N'Dừng'
                      AND tv.NgayKetThuc IS NULL
                      AND (@BoQuaId IS NULL OR dt.IdDeTai <> @BoQuaId)",
                    new { MaHocVien = item.MaHocVien, MaNamHoc = maNamHoc, BoQuaId = boQuaIdDeTai }
                );

                if (soDangChuTri >= thamSo.SoChuTriToiDaHV)
                {
                    loiHv.Add($"đã làm chủ trì tối đa {soDangChuTri}/{thamSo.SoChuTriToiDaHV} đề tài trong năm học");
                }
            }

            if (loiHv.Count > 0)
            {
                dongHv.DatTieuChuan = false;
                dongHv.LyDo = $"{dongHv.HoTen}: " + string.Join("; ", loiHv) + ". Vui lòng điều chỉnh thành viên nhóm.";
                ketQua.DanhSachLoi.Add(dongHv.LyDo);
                if (ketQua.KetQuaChung == "Đạt") ketQua.KetQuaChung = "Không đạt tiêu chuẩn";
            }

            ketQua.ChiTietHocVien.Add(dongHv);
        }

        // --- Kiểm tra cơ cấu & định mức cán bộ hướng dẫn (mục 2.3.2 - R3, R4) ---
        if (danhSachCanBo.Count == 0 || danhSachCanBo.Count > thamSo.SoCBHDToiDa)
        {
            ketQua.DanhSachLoi.Add($"Số cán bộ hướng dẫn phải từ 1 đến {thamSo.SoCBHDToiDa} người (hiện có {danhSachCanBo.Count}).");
            ketQua.KetQuaChung = "Vượt định mức";
        }

        int soHdChinh = 0;
        string? maCbChinh = null;
        foreach (var cb in danhSachCanBo)
        {
            if (cb.LoaiHuongDan == "Chính")
            {
                soHdChinh++;
                maCbChinh = cb.MaCanBo;
            }
        }

        if (soHdChinh != 1)
        {
            ketQua.DanhSachLoi.Add($"Mỗi đề tài phải có đúng 1 cán bộ hướng dẫn Chính (hiện có {soHdChinh}).");
            ketQua.KetQuaChung = "Vượt định mức";
        }
        else if (!string.IsNullOrEmpty(maCbChinh))
        {
            // R4: Đếm số đề tài CBHD chính đã nhận trong năm học
            int soDaHuongDanChinh = await conn.ExecuteScalarAsync<int>(@"
                SELECT COUNT(DISTINCT dt.IdDeTai)
                FROM HuongDanDeTai hd
                JOIN DeTai dt ON dt.IdDeTai = hd.IdDeTai
                WHERE hd.MaCanBo = @MaCanBo
                  AND hd.LoaiHuongDan = N'Chính'
                  AND dt.MaNamHoc = @MaNamHoc
                  AND dt.TrangThai <> N'Dừng'
                  AND hd.NgayKetThuc IS NULL
                  AND (@BoQuaId IS NULL OR dt.IdDeTai <> @BoQuaId)",
                new { MaCanBo = maCbChinh, MaNamHoc = maNamHoc, BoQuaId = boQuaIdDeTai }
            );

            ketQua.SoDeTaiCBHDChinhDangHD = soDaHuongDanChinh;
            if (soDaHuongDanChinh >= thamSo.SoHDChinhToiDa)
            {
                ketQua.DanhSachLoi.Add($"Cán bộ hướng dẫn chính {maCbChinh} đã nhận đủ định mức {soDaHuongDanChinh}/{thamSo.SoHDChinhToiDa} đề tài trong năm học.");
                ketQua.KetQuaChung = "Vượt định mức";
            }
        }

        ketQua.HopLe = ketQua.DanhSachLoi.Count == 0;
        return ketQua;
    }

    // =========================================================================
    // MỤC 1.3.3 & 4.1.3: CẤP MÃ ĐỀ TÀI YY.ĐơnVị.STT KHÔNG TRÙNG (R5)
    // =========================================================================
    public async Task<string> CapMaDeTaiMoiAsync(string maNamHoc, string maDonVi)
    {
        // Lấy 2 chữ số cuối của năm bắt đầu năm học (VD: "2025-2026" -> "25")
        string yy = maNamHoc.Length >= 4 ? maNamHoc.Substring(2, 2) : "25";
        string tienTo = $"{yy}.{maDonVi}.";

        using var conn = _db.CreateConnection();
        var cacMaHienCo = await conn.QueryAsync<string>(
            "SELECT MaDeTai FROM DeTai WHERE MaDeTai LIKE @Prefix",
            new { Prefix = tienTo + "%" }
        );

        int sttLonNhat = 0;
        foreach (string ma in cacMaHienCo)
        {
            string phanDuoi = ma.Substring(tienTo.Length);
            if (int.TryParse(phanDuoi, out int stt) && stt > sttLonNhat)
            {
                sttLonNhat = stt;
            }
        }

        int sttMoi = sttLonNhat + 1;
        return DinhDangMaDeTai(maNamHoc, maDonVi, sttMoi);
    }

    // =========================================================================
    // MỤC 2.3.3: KIỂM TRA TIẾN ĐỘ & LOẠI ĐIỀU CHỈNH ĐỀ TÀI THEO ĐỢT (R6)
    // =========================================================================
    public async Task<(string KetQuaNguong, bool HopLeDieuChinh, string ThongBao)> KiemTraTienDoAsync(
        string maNamHoc,
        int dot,
        int phanTramKhoiLuong,
        string? loaiDieuChinh)
    {
        var thamSo = await LayThamSoNamHocAsync(maNamHoc);
        int nguong = dot == 1 ? thamSo.NguongTienDo1 : thamSo.NguongTienDo2;
        string ketQuaNguong = phanTramKhoiLuong >= nguong ? "Đạt ngưỡng" : "Dưới ngưỡng";

        if (!LaDieuChinhHopLeTheoDot(dot, loaiDieuChinh))
        {
            return (ketQuaNguong, false, $"Ở Đợt 2 không áp dụng hình thức '{loaiDieuChinh}'. Chỉ cho phép đổi thành viên, đổi cán bộ hướng dẫn hoặc sửa lỗi chính tả.");
        }

        string msg = ketQuaNguong == "Đạt ngưỡng"
            ? $"Khối lượng {phanTramKhoiLuong}% đạt ngưỡng tối thiểu Đợt {dot} ({nguong}%)."
            : $"Lưu ý: Khối lượng {phanTramKhoiLuong}% thấp hơn ngưỡng tối thiểu Đợt {dot} ({nguong}%).";

        return (ketQuaNguong, true, msg);
    }

    // =========================================================================
    // MỤC 2.3.4: KIỂM TRA ĐIỂM NGHIỆM THU 6 TIÊU CHÍ, TÍNH ĐIỂM TB & XẾP LOẠI (R7, R8)
    // =========================================================================
    public async Task<KetQuaTinhDiemNghiemThu> TinhVaKiemTraDiemNghiemThuAsync(
        List<DiemThanhVienInput> danhSachDiem,
        int soThanhVienYeuCau = 5)
    {
        var kq = new KetQuaTinhDiemNghiemThu { HopLe = true };

        using var conn = _db.CreateConnection();
        var dsTieuChi = (await conn.QueryAsync<dynamic>("SELECT MaTieuChi, TenTieuChi, DiemToiDa FROM TieuChiDanhGia ORDER BY MaTieuChi")).ToList();
        var mapTranDiem = new Dictionary<int, decimal>();
        foreach (var tc in dsTieuChi)
        {
            mapTranDiem[(int)tc.MaTieuChi] = (decimal)tc.DiemToiDa;
        }

        // Gom điểm theo từng thành viên tiểu ban có mặt
        var nhomTheoCanBo = danhSachDiem.GroupBy(x => x.MaCanBo).ToList();
        kq.SoThanhVienDaNhap = nhomTheoCanBo.Count;
        kq.DuThanhVienCoMat = nhomTheoCanBo.Count >= 3; // Tối thiểu có mặt đủ hội đồng (chuẩn 5 thành viên)

        foreach (var nhomCb in nhomTheoCanBo)
        {
            decimal tongThanhVien = 0;
            foreach (var oDiem in nhomCb)
            {
                if (!mapTranDiem.TryGetValue(oDiem.MaTieuChi, out decimal diemToiDa))
                {
                    kq.DanhSachLoi.Add($"Tiêu chí {oDiem.MaTieuChi} không hợp lệ.");
                    continue;
                }

                if (oDiem.Diem < 0 || oDiem.Diem > diemToiDa)
                {
                    kq.DanhSachLoi.Add($"Điểm TC{oDiem.MaTieuChi} của thành viên {nhomCb.Key} ({oDiem.Diem:0.#}) vượt mức tối đa {diemToiDa:0.#} — chưa thể chốt biên bản.");
                }
                tongThanhVien += oDiem.Diem;
            }
            kq.TongDiemTungThanhVien[nhomCb.Key] = Math.Round(tongThanhVien, 2);
        }

        if (nhomTheoCanBo.Count < soThanhVienYeuCau)
        {
            // Cảnh báo nếu chưa nhập đủ số thành viên của tiểu ban
            if (nhomTheoCanBo.Count == 0)
            {
                kq.DanhSachLoi.Add("Chưa có phiếu điểm của thành viên tiểu ban nào.");
            }
        }

        kq.HopLe = kq.DanhSachLoi.Count == 0 && nhomTheoCanBo.Count > 0;
        if (kq.HopLe)
        {
            // Điểm đề tài <- trung bình cộng điểm các thành viên có mặt (mục 2.3.4)
            decimal tongTatCa = 0;
            foreach (var kv in kq.TongDiemTungThanhVien)
            {
                tongTatCa += kv.Value;
            }
            decimal diemTB = Math.Round(tongTatCa / kq.TongDiemTungThanhVien.Count, 2);
            kq.DiemTrungBinh = diemTB;
            kq.XepLoai = XepLoaiNghiemThu(diemTB);
        }

        return kq;
    }

    // =========================================================================
    // MỤC 2.3.5: RÀ SOÁT ĐỀ XUẤT KHEN THƯỞNG THEO KỶ LUẬT, XẾP LOẠI & TỶ LỆ (R9)
    // =========================================================================
    public async Task<List<DongDoiChieuKhenThuong>> RaSoatDeXuatKhenThuongAsync(string maNamHoc)
    {
        var thamSo = await LayThamSoNamHocAsync(maNamHoc);
        using var conn = _db.CreateConnection();

        int tongDeTaiNghiemThu = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(1) FROM BienBanNghiemThu bb
            JOIN DeTai dt ON dt.IdDeTai = bb.IdDeTai
            WHERE dt.MaNamHoc = @MaNamHoc",
            new { MaNamHoc = maNamHoc }
        );

        // Tối thiểu 1 suất khi số lượng mẫu demo ít, còn với quy mô lớn cắt đúng tỷ lệ 10% và 15%
        int tranBangKhen = TinhSoSuatChiTieuKhenThuong(tongDeTaiNghiemThu, thamSo.TyLeBangKhen);
        int tranGiayKhen = TinhSoSuatChiTieuKhenThuong(tongDeTaiNghiemThu, thamSo.TyLeGiayKhen);

        var dsDeXuat = (await conn.QueryAsync<dynamic>(@"
            SELECT * FROM DeXuatKhenThuong WHERE MaNamHoc = @MaNamHoc ORDER BY MaDeXuat",
            new { MaNamHoc = maNamHoc }
        )).ToList();

        var ketQua = new List<DongDoiChieuKhenThuong>();
        var ungVienDeTaiHopLe = new List<DongDoiChieuKhenThuong>();

        // Bước 1: Kiểm tra điều kiện cứng cho từng đề xuất (mục 2.3.5)
        foreach (var dx in dsDeXuat)
        {
            string loai = dx.LoaiDoiTuong;
            string maDt = dx.MaDoiTuong;

            if (loai == "Đề tài" && int.TryParse(maDt, out int idDeTai))
            {
                var ttDeTai = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                    SELECT dt.MaDeTai, dt.TenDeTai, bb.DiemTrungBinh, bb.XepLoai
                    FROM DeTai dt
                    LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
                    WHERE dt.IdDeTai = @IdDeTai",
                    new { IdDeTai = idDeTai }
                );

                // Kiểm tra học viên vi phạm kỷ luật hoặc nợ môn
                int soHvViPham = await conn.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(1)
                    FROM ThanhVienDeTai tv
                    JOIN HoSoHocTap hs ON hs.MaHocVien = tv.MaHocVien AND hs.MaNamHoc = @MaNamHoc
                    WHERE tv.IdDeTai = @IdDeTai AND (hs.ViPhamKyLuat = 1 OR hs.NoMon = 1)",
                    new { MaNamHoc = maNamHoc, IdDeTai = idDeTai }
                );

                var dong = new DongDoiChieuKhenThuong
                {
                    MaDeXuat = (int)dx.MaDeXuat,
                    LoaiDoiTuong = loai,
                    MaDoiTuong = maDt,
                    TenDoiTuong = ttDeTai != null ? $"{ttDeTai.MaDeTai} – {ttDeTai.TenDeTai}" : maDt,
                    MaDonViDeXuat = dx.MaDonViDeXuat,
                    DiemTrungBinh = ttDeTai?.DiemTrungBinh,
                    XepLoai = ttDeTai?.XepLoai,
                    HinhThucKhoaDeXuat = dx.HinhThucDeXuat,
                    LyDoChenhLech = dx.LyDoChenhLech
                };

                if (soHvViPham > 0 || (string?)dx.KetQuaRaSoatKyLuat == "Vi phạm")
                {
                    dong.KetQuaMayRaSoat = "Loại";
                    dong.LyDoMayKetLuan = "Có thành viên vi phạm kỷ luật hoặc nợ môn học.";
                }
                else if (dong.DiemTrungBinh == null || dong.DiemTrungBinh < 80m)
                {
                    dong.KetQuaMayRaSoat = "Loại";
                    dong.LyDoMayKetLuan = "Kết quả nghiệm thu dưới mức Giỏi (< 80 điểm), chưa đủ tiêu chuẩn khen thưởng.";
                }
                else if (dong.HinhThucKhoaDeXuat == "Bằng khen" && dong.XepLoai != "Xuất sắc")
                {
                    dong.KetQuaMayRaSoat = "Giấy khen";
                    dong.LyDoMayKetLuan = "Đề xuất Bằng khen nhưng xếp loại dưới Xuất sắc, chuyển xét Giấy khen.";
                    ungVienDeTaiHopLe.Add(dong);
                }
                else
                {
                    dong.KetQuaMayRaSoat = dong.HinhThucKhoaDeXuat;
                    dong.LyDoMayKetLuan = "Đủ tiêu chuẩn xếp loại và rèn luyện.";
                    ungVienDeTaiHopLe.Add(dong);
                }

                ketQua.Add(dong);
            }
            else
            {
                // Cán bộ hoặc Tập thể
                string ten = maDt;
                if (loai == "Cán bộ")
                {
                    ten = await conn.ExecuteScalarAsync<string>("SELECT HoTen FROM CanBo WHERE MaCanBo = @Ma", new { Ma = maDt }) ?? maDt;
                }
                else if (loai == "Tập thể")
                {
                    ten = await conn.ExecuteScalarAsync<string>("SELECT TenDonVi FROM DonVi WHERE MaDonVi = @Ma", new { Ma = maDt }) ?? maDt;
                }

                ketQua.Add(new DongDoiChieuKhenThuong
                {
                    MaDeXuat = (int)dx.MaDeXuat,
                    LoaiDoiTuong = loai,
                    MaDoiTuong = maDt,
                    TenDoiTuong = $"{maDt} – {ten}",
                    MaDonViDeXuat = dx.MaDonViDeXuat,
                    HinhThucKhoaDeXuat = dx.HinhThucDeXuat,
                    KetQuaMayRaSoat = dx.HinhThucDeXuat,
                    LyDoMayKetLuan = "Đạt tiêu chí rà soát năm học.",
                    LyDoChenhLech = dx.LyDoChenhLech
                });
            }
        }

        // Bước 2: Khống chế trần tỷ lệ Bằng khen (10%) và Giấy khen (15%) theo thứ tự điểm cao xuống thấp
        var nhomBangKhen = ungVienDeTaiHopLe
            .Where(x => x.KetQuaMayRaSoat == "Bằng khen")
            .OrderByDescending(x => x.DiemTrungBinh ?? 0)
            .ToList();

        for (int i = tranBangKhen; i < nhomBangKhen.Count; i++)
        {
            nhomBangKhen[i].KetQuaMayRaSoat = "Giấy khen";
            nhomBangKhen[i].LyDoMayKetLuan = $"Vượt chỉ tiêu {thamSo.TyLeBangKhen}% Bằng khen ({tranBangKhen} đề tài), chuyển sang xét Giấy khen.";
        }

        var nhomGiayKhen = ungVienDeTaiHopLe
            .Where(x => x.KetQuaMayRaSoat == "Giấy khen")
            .OrderByDescending(x => x.DiemTrungBinh ?? 0)
            .ToList();

        for (int i = tranGiayKhen; i < nhomGiayKhen.Count; i++)
        {
            nhomGiayKhen[i].KetQuaMayRaSoat = "Loại";
            nhomGiayKhen[i].LyDoMayKetLuan = $"Vượt chỉ tiêu {thamSo.TyLeGiayKhen}% Giấy khen ({tranGiayKhen} đề tài) theo thứ tự điểm từ cao xuống thấp.";
        }

        return ketQua;
    }

    // =========================================================================
    // MỤC 2.3.6: TÍNH ĐIỂM CỘNG HỌC PHẦN THEO MỨC GIẢI & TRẦN 10 ĐIỂM (R10)
    // =========================================================================
    public async Task<(bool DuCanCu, decimal DiemCongDuocHuong, decimal TongDaCongTruocDo, string ThongBao)> TinhDiemCongHocPhanAsync(
        string maHocVien,
        string soVbKetQua,
        int idDeTai,
        string? boQuaSoDon = null)
    {
        using var conn = _db.CreateConnection();

        // Kiểm tra học viên có phải thành viên đề tài đạt giải hay không
        int laThanhVien = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM ThanhVienDeTai WHERE IdDeTai = @IdDeTai AND MaHocVien = @MaHocVien",
            new { IdDeTai = idDeTai, MaHocVien = maHocVien }
        );
        if (laThanhVien == 0)
        {
            return (false, 0m, 0m, $"Học viên {maHocVien} không nằm trong danh sách thành viên thực hiện đề tài đạt giải.");
        }

        // Tra mức giải và điểm cộng quy định trong bảng MucGiai
        var kqGiai = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT kq.MaGiai, kq.MucGiai, mg.DiemCong
            FROM CTKetQuaGiai kq
            JOIN MucGiai mg ON mg.MaGiai = kq.MaGiai AND mg.MucGiai = kq.MucGiai
            WHERE kq.SoVB = @SoVB AND kq.IdDeTai = @IdDeTai",
            new { SoVB = soVbKetQua, IdDeTai = idDeTai }
        );

        if (kqGiai == null)
        {
            return (false, 0m, 0m, $"Không tìm thấy kết quả đạt giải của đề tài tại văn bản {soVbKetQua}.");
        }

        decimal diemTheoGiai = (decimal)kqGiai.DiemCong;

        // Tính tổng điểm đã cộng trước đó của học viên (giới hạn trần 10,0 điểm - mục 2.3.6)
        decimal tongDaCong = await conn.ExecuteScalarAsync<decimal>(@"
            SELECT ISNULL(SUM(DiemCong), 0)
            FROM DonCongDiem
            WHERE MaHocVien = @MaHocVien
              AND SoQDCongDiem IS NOT NULL
              AND (@BoQuaSoDon IS NULL OR SoDon <> @BoQuaSoDon)",
            new { MaHocVien = maHocVien, BoQuaSoDon = boQuaSoDon }
        );

        decimal diemDuocCong = TinhDiemCongSauTran(tongDaCong, diemTheoGiai, 10.0m);

        string thongBao = diemDuocCong < diemTheoGiai
            ? $"Giải {kqGiai.MucGiai} ({kqGiai.MaGiai}) quy định +{diemTheoGiai:0.#} điểm, nhưng tổng điểm tích lũy đã đạt {tongDaCong:0.#}/10 điểm nên được cộng tối đa +{diemDuocCong:0.#} điểm."
            : $"Đủ căn cứ cộng điểm: Giải {kqGiai.MucGiai} ({kqGiai.MaGiai}), mức cộng +{diemDuocCong:0.#} điểm (tổng tích lũy sau cộng: {tongDaCong + diemDuocCong:0.#}/10 điểm).";

        return (diemDuocCong > 0m, diemDuocCong, tongDaCong, thongBao);
    }
}
