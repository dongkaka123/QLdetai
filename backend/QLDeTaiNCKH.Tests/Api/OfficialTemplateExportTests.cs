using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace QLDeTaiNCKH.Tests.Api;

/// <summary>
/// Kiểm thử hợp đồng cấu trúc, phông chữ, cỡ chữ, lề trang A4 dọc/ngang, bảng nền trắng viền đen và dữ liệu SQL
/// cho toàn bộ 16 mẫu biểu &amp; báo cáo hành chính xuất ra từ hệ thống (M1–M6).
/// </summary>
public class OfficialTemplateExportTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OfficialTemplateExportTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/api/m1/proposals/export?maNamHoc=2025-2026&maDonVi=V4", "TỔNG HỢP ĐỀ XUẤT", "VIỆN CÔNG NGHỆ THÔNG TIN VÀ TT", "2.5cm 1.5cm 2cm 3cm", false, true)]
    [InlineData("/api/m1/registrations/PDK-25-07/export", "PHIẾU ĐĂNG KÝ", "TIỂU ĐOÀN 1", "2.5cm 1.5cm 2cm 2.23cm", true, false)]
    [InlineData("/api/m1/decisions/1920%2FQ%C4%90-HVKTQS", "QUYẾT ĐỊNH", "BỘ QUỐC PHÒNG", "2.5cm 1.5cm 2cm 3cm", true, true)]
    [InlineData("/api/m2/progress/PTD-25-D1-01/export", "PHIẾU BÁO CÁO TIẾN ĐỘ LẦN 1", "Chủ trì đề tài", "2cm 1.5cm 2cm 2.5cm", true, false)]
    [InlineData("/api/m2/adjustments/export/2105%2FQ%C4%90-HVKTQS", "Dừng thực hiện, điều chỉnh và mở bổ sung", "25.V4.02", "2.5cm 1.5cm 2cm 3cm", true, true)]
    [InlineData("/api/m3/reports/BC-25-01/export-summary", "TÓM TẮT BÁO CÁO", "Giáo viên hướng dẫn", "1.6cm 1.5cm 1.6cm 2.5cm", true, false)]
    [InlineData("/api/m3/councils/export-decision?maNamHoc=2025-2026", "Thành lập tiểu ban KH&amp;CN nghiệm thu", "DANH SÁCH TIỂU BAN NGHIỆM THU", "2.5cm 1.5cm 2cm 3cm", true, false)]
    [InlineData("/api/m3/scoring/2001/export", "BIÊN BẢN", "TIỂU BAN SỐ 01", "2.54cm 2.54cm 2.54cm 2.54cm", true, false)]
    [InlineData("/api/m3/scoring/2001/evaluation-sheets", "PHIẾU ĐÁNH GIÁ", "NGƯỜI ĐÁNH GIÁ", "2cm 1.5cm 2cm 3cm", true, false)]
    [InlineData("/api/m3/proceedings?maNamHoc=2025-2026", "KỶ YẾU", "TUỔI TRẺ SÁNG TẠO KHOA HỌC", "2.5cm 1.5cm 2cm 3cm", true, false)]
    [InlineData("/api/m4/decisions/1120%2FQ%C4%90-HVKTQS", "Khen thưởng các nhóm học viên, sinh viên", "1.500.000", "2.5cm 1.5cm 2cm 3cm", true, true)]
    [InlineData("/api/m5/nominations/680%2FVB-HVKTQS", "VĂN BẢN ĐỀ CỬ DỰ GIẢI", "24.V4.01", "2.5cm 1.5cm 2cm 3cm", true, false)]
    [InlineData("/api/m5/bonus-decisions/export/95%2FQ%C4%90-V4", "Về việc cộng điểm học phần", "XÁC NHẬN CỦA PHÒNG KHQS", "2.5cm 1.5cm 2cm 3cm", true, false)]
    [InlineData("/api/m6/export/dangky?maNamHoc=2025-2026", "902/BC-KHQS", "PHÒNG KHOA HỌC QUÂN SỰ", "2.5cm 1.5cm 2cm 3.5cm", true, true)]
    [InlineData("/api/m6/export/tiendo?maNamHoc=2025-2026&dot=1", "1582/BC-KHQS", "PHÒNG KHOA HỌC QUÂN SỰ", "2.5cm 1.5cm 2cm 3.5cm", true, true)]
    [InlineData("/api/m6/export/namhoc?maNamHoc=2025-2026", "480/BC-KHQS", "KẾT QUẢ NGHIỆM THU ĐỀ TÀI THEO KHOA, VIỆN", "2.5cm 1.5cm 2cm 3.5cm", true, true)]
    public async Task All16OfficialTemplates_MatchExactTypography_Margins_WhiteGrid_And_Orientation(
        string url,
        string expectedTitleOrCode,
        string expectedBodySnippet,
        string expectedMarginCss,
        bool expectsPortraitSection,
        bool expectsLandscapeSection)
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("text/html", res.Content.Headers.ContentType?.MediaType);

        string html = await res.Content.ReadAsStringAsync();

        // 1. Bắt buộc Times New Roman toàn cục và tuyệt đối không dùng nền xám ở bảng biểu
        Assert.Contains("font-family: 'Times New Roman', Times, serif !important;", html);
        Assert.Contains("border: 1px solid #000000;", html);
        Assert.Contains("background: #ffffff;", html);
        Assert.DoesNotContain("#eaeef3", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("#f3f4f6", html, StringComparison.OrdinalIgnoreCase);

        // 2. Đúng thông số lề trang cm theo từng mẫu biểu gốc & hỗ trợ xuất Word (.doc) + In PDF
        Assert.Contains(expectedMarginCss, html);
        Assert.Contains("window.print()", html);
        Assert.Contains("downloadWordDoc()", html);

        // 3. Đúng phân đoạn khổ giấy A4 dọc (Portrait) và/hoặc Phụ lục A4 ngang (Landscape)
        if (expectsPortraitSection)
        {
            Assert.Contains("<section class='doc-section portrait'>", html);
        }
        if (expectsLandscapeSection)
        {
            Assert.Contains("<section class='doc-section landscape'>", html);
        }

        // 4. Khớp tiêu đề, cơ quan ban hành & dữ liệu thực từ SQL Server
        Assert.Contains(expectedTitleOrCode, html);
        Assert.Contains(expectedBodySnippet, html);

        // 5. Không rò rỉ mã đặc tả nội bộ
        Assert.DoesNotMatch(new Regex(@"\b(MB0\d|MT1\d|MT21|BP[1-4]|Hình 4\.\d)\b"), html);
    }

    [Fact]
    public async Task BM17_AcceptanceMinutes_Renders9Column2HeaderRowMatrix_And_OfficialSignatures()
    {
        var client = _factory.CreateClient();
        string html = await client.GetStringAsync("/api/m3/scoring/2001/export");

        // Ma trận 9 cột x 2 dòng tiêu đề chuẩn BM17.KHQS.04
        Assert.Contains("<th rowspan='2' style='width:6%;'>TT</th>", html);
        Assert.Contains("<th rowspan='2' style='width:31%;'>Nội dung đánh giá</th>", html);
        Assert.Contains("<th colspan='7' style='width:63%;'>Điểm đánh giá</th>", html);
        for (int i = 1; i <= 5; i++)
        {
            Assert.Contains($"Thành viên {i}", html);
        }
        Assert.Contains(">TBC<", html);
        Assert.Contains("92,40", html);
        Assert.Contains("Xuất sắc", html);

        // Đủ 3 khối chữ ký chuẩn BM17: Thư ký, Trưởng tiểu ban và Xác nhận của cơ quan quản lý
        Assert.Contains("THƯ KÝ", html);
        Assert.Contains("TRƯỞNG TIỂU BAN", html);
        Assert.Contains("XÁC NHẬN CỦA CƠ QUAN QUẢN LÝ", html);
        Assert.Contains("TL. GIÁM ĐỐC", html);
        Assert.Contains("KT. TRƯỞNG PHÒNG KHQS", html);
    }

    [Fact]
    public async Task BM03_RegistrationForm_RendersPaddedAdvisorAndStudentRows_And_4ColumnSignatureFooter()
    {
        var client = _factory.CreateClient();
        string html = await client.GetStringAsync("/api/m1/registrations/PDK-25-07/export");

        Assert.Contains("I. THÔNG TIN ĐỀ TÀI", html);
        Assert.Contains("II. THÔNG TIN CÁN BỘ HƯỚNG DẪN", html);
        Assert.Contains("III. THÔNG TIN HỌC VIÊN (SINH VIÊN) THỰC HIỆN", html);
        Assert.Contains("Nguyễn Văn Minh – HD1", html);
        Assert.Contains("Nguyễn Hoàng Nam - CT", html);

        // Đủ 5 dòng học viên (1..5) và 4 cột chữ ký dưới chân phiếu chuẩn BM03.KHQS.04
        Assert.Contains("<td class='ta-c'>5</td>", html);
        Assert.Contains("CÁN BỘ HƯỚNG DẪN", html);
        Assert.Contains("CHỈ HUY KHOA (VIỆN, TT)", html);
        Assert.Contains("CHỈ HUY ĐƠN VỊ", html);
        Assert.Contains("HỌC VIÊN (SINH VIÊN)", html);
    }

    [Fact]
    public async Task NonExistentExportKeys_Return404NotFound()
    {
        var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/m1/registrations/KHONG-TON-TAI/export")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/m2/progress/KHONG-TON-TAI/export")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/m3/scoring/999999/export")).StatusCode);
    }
}
