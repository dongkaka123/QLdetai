using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Tests.Unit;

/// <summary>
/// Tầng 1 (Unit Tests): Kiểm thử đơn vị cô lập các hàm tính toán giá trị biên, định dạng mã,
/// tiện ích phiên đăng nhập và xuất biểu mẫu văn bản hành chính (chạy dưới 50ms, không phụ thuộc CSDL).
/// </summary>
public class UnitHelperAndBoundaryTests
{
    [Theory]
    [InlineData(0, "Không đạt")]
    [InlineData(49.99, "Không đạt")]
    [InlineData(50.00, "Đạt")]
    [InlineData(69.99, "Đạt")]
    [InlineData(70.00, "Khá")]
    [InlineData(79.99, "Khá")]
    [InlineData(80.00, "Giỏi")]
    [InlineData(89.99, "Giỏi")]
    [InlineData(90.00, "Xuất sắc")]
    [InlineData(100.00, "Xuất sắc")]
    public void XepLoaiNghiemThu_AllBoundaryValues_MatchSpecification(double diem, string expectedXepLoai)
    {
        string actual = RuleEngineService.XepLoaiNghiemThu((decimal)diem);
        Assert.Equal(expectedXepLoai, actual);
    }

    [Theory]
    [InlineData(0.0, 2.0, 2.0)]
    [InlineData(6.0, 3.0, 3.0)]
    [InlineData(8.5, 2.0, 1.5)]
    [InlineData(9.5, 1.5, 0.5)]
    [InlineData(10.0, 2.0, 0.0)]
    [InlineData(11.0, 1.0, 0.0)]
    public void TinhDiemCongSauTran_EnforcesMaximumTenPointCap(double daCong, double diemGiai, double expectedDuocCong)
    {
        decimal actual = RuleEngineService.TinhDiemCongSauTran((decimal)daCong, (decimal)diemGiai, 10.0m);
        Assert.Equal((decimal)expectedDuocCong, actual);
    }

    [Theory]
    [InlineData("", "V4", 1, "25.V4.01")]
    [InlineData("2025", "V4", 2, "25.V4.02")]
    [InlineData("2025-2026", "V4", 1, "25.V4.01")]
    [InlineData("2025-2026", "K11", 4, "25.K11.04")]
    [InlineData("2026-2027", "K1", 12, "26.K1.12")]
    public void DinhDangMaDeTai_GeneratesStandardAcademyTopicCode(string maNamHoc, string maDonVi, int stt, string expected)
    {
        string actual = RuleEngineService.DinhDangMaDeTai(maNamHoc, maDonVi, stt);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1, "Mở bổ sung", true)]
    [InlineData(1, "Dừng", true)]
    [InlineData(1, "Đổi tên, nội dung", true)]
    [InlineData(2, null, true)]
    [InlineData(2, "", true)]
    [InlineData(2, "Đổi thành viên", true)]
    [InlineData(2, "Đổi CBHD", true)]
    [InlineData(2, "Sửa chính tả", true)]
    [InlineData(2, "Mở bổ sung", false)]
    [InlineData(2, "Dừng", false)]
    [InlineData(2, "Đổi tên, nội dung", false)]
    public void LaDieuChinhHopLeTheoDot_RestrictsDisallowedTypesInRound2(int dot, string? loai, bool expected)
    {
        bool actual = RuleEngineService.LaDieuChinhHopLeTheoDot(dot, loai);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(4, 10, 1)]   // Số lượng nhỏ vẫn bảo đảm tối thiểu 1 suất xét chọn
    [InlineData(20, 10, 2)]  // 20 * 10% = 2
    [InlineData(20, 15, 3)]  // 20 * 15% = 3
    [InlineData(40, 15, 6)]  // 40 * 15% = 6
    public void TinhSoSuatChiTieuKhenThuong_CalculatesPercentageQuotaAccurately(int tongNghiemThu, int tyLe, int expectedSuat)
    {
        int actual = RuleEngineService.TinhSoSuatChiTieuKhenThuong(tongNghiemThu, tyLe);
        Assert.Equal(expectedSuat, actual);
    }

    [Fact]
    public void PasswordHelper_SupportsBothPbkdf2AndSeedSha256Formats()
    {
        // 1. Định dạng PBKDF2$ khi tạo tài khoản mới qua phần mềm
        string hashPbkdf2 = PasswordAndJwtHelper.HashPassword("MatKhauNoiBo2026");
        Assert.StartsWith("PBKDF2$", hashPbkdf2);
        Assert.True(PasswordAndJwtHelper.VerifyPassword("MatKhauNoiBo2026", hashPbkdf2));
        Assert.False(PasswordAndJwtHelper.VerifyPassword("SaiMatKhau", hashPbkdf2));

        // 2. Định dạng SHA2_256 khởi tạo từ 03_seed_mta_data.sql ("MTA_2026:" + password)
        byte[] shaBytes = SHA256.HashData(Encoding.ASCII.GetBytes("MTA_2026:123456"));
        string seedHex = Convert.ToHexString(shaBytes);
        Assert.True(PasswordAndJwtHelper.VerifyPassword("123456", seedHex));
        Assert.False(PasswordAndJwtHelper.VerifyPassword("654321", seedHex));
    }

    [Fact]
    public void JwtHelper_GeneratesAndParsesUserClaimsRoundTrip()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "MTA_QL_DETAI_NCKH_2026_SECRET_KEY_32BYTES_MIN!",
                ["Jwt:Issuer"] = "QLDeTaiNCKH.Api",
                ["Jwt:Audience"] = "QLDeTaiNCKH.Client"
            })
            .Build();

        var original = new CurrentUserInfo(
            "TK_TKV4",
            "tk.v4",
            "Đỗ Văn Thắng",
            "TK",
            "Trợ lý Khoa, Viện, Trung tâm",
            "V4",
            "CB0601",
            null
        );

        string jwt = PasswordAndJwtHelper.GenerateJwtToken(original, config);
        Assert.False(string.IsNullOrWhiteSpace(jwt));

        var handler = new JwtSecurityTokenHandler();
        var parsedToken = handler.ReadJwtToken(jwt);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(parsedToken.Claims, "jwt"));

        var restored = PasswordAndJwtHelper.GetCurrentUser(principal);
        Assert.Equal(original.MaTaiKhoan, restored.MaTaiKhoan);
        Assert.Equal(original.TenDangNhap, restored.TenDangNhap);
        Assert.Equal(original.HoTen, restored.HoTen);
        Assert.Equal(original.MaVaiTro, restored.MaVaiTro);
        Assert.Equal(original.MaDonVi, restored.MaDonVi);
        Assert.Equal("CB0601", restored.MaCanBo);
        Assert.Null(restored.MaHocVien);
    }

    [Fact]
    public void DocumentExportHelper_BuildsStandardMilitaryAdministrativeHtml()
    {
        string html = DocumentExportHelper.BuildOfficialHtmlDocument(
            documentTitle: "Quyết định phê duyệt đề tài",
            soHieu: "1920/QĐ-HVKTQS",
            tieuDeChinh: "QUYẾT ĐỊNH",
            phuDe: "Về việc giao đề tài NCKH học viên năm học 2025-2026",
            bodyHtml: "<table class='grid'><tr><th>Mã đề tài</th></tr><tr><td>25.V4.01</td></tr></table>",
            nguoiKy: "GIÁM ĐỐC HỌC VIỆN"
        );

        string decoded = System.Net.WebUtility.HtmlDecode(html);
        Assert.Contains("BỘ QUỐC PHÒNG", decoded);
        Assert.Contains("HỌC VIỆN KỸ THUẬT QUÂN SỰ", decoded);
        Assert.Contains("1920/QĐ-HVKTQS", decoded);
        Assert.Contains("QUYẾT ĐỊNH", decoded);
        Assert.Contains("25.V4.01", decoded);
        Assert.Contains("GIÁM ĐỐC HỌC VIỆN", decoded);
    }
}
