namespace QLDeTaiNCKH.Api.Shared;

/// <summary>
/// Các hàm công thức tính toán nghiệp vụ thuần túy (Pure Functions) cho đề tài NCKH:
/// Định dạng mã đề tài, kiểm tra điều chỉnh theo đợt, xếp loại nghiệm thu, chỉ tiêu khen thưởng và trần cộng điểm.
/// </summary>
public static class RuleMathHelper
{
    public static string DinhDangMaDeTai(string maNamHoc, string maDonVi, int sttMoi)
    {
        string yy = maNamHoc.Length >= 4 ? maNamHoc.Substring(2, 2) : "25";
        return $"{yy}.{maDonVi}.{sttMoi:D2}";
    }

    public static bool LaDieuChinhHopLeTheoDot(int dot, string? loaiDieuChinh)
    {
        if (string.IsNullOrWhiteSpace(loaiDieuChinh) || dot != 2) return true;
        var choPhepDot2 = new[] { "Đổi thành viên", "Đổi CBHD", "Sửa chính tả" };
        foreach (string loai in choPhepDot2)
        {
            if (string.Equals(loaiDieuChinh.Trim(), loai, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    public static string XepLoaiNghiemThu(decimal diemTB)
    {
        if (diemTB >= 90m) return "Xuất sắc";
        if (diemTB >= 80m) return "Giỏi";
        if (diemTB >= 70m) return "Khá";
        if (diemTB >= 50m) return "Đạt";
        return "Không đạt";
    }

    public static int TinhSoSuatChiTieuKhenThuong(int tongDeTaiNghiemThu, int tyLePhanTram)
    {
        return Math.Max(1, (int)Math.Round(tongDeTaiNghiemThu * tyLePhanTram / 100.0));
    }

    public static decimal TinhDiemCongSauTran(decimal tongDaCong, decimal diemTheoGiai, decimal tranToiDa = 10.0m)
    {
        if (tongDaCong + diemTheoGiai > tranToiDa)
        {
            return Math.Max(0m, tranToiDa - tongDaCong);
        }
        return diemTheoGiai;
    }
}
