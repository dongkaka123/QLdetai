using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace QLDeTaiNCKH.Tests.Api;

/// <summary>
/// Tầng 3 (API Contract & Functional Workflow Tests): Khởi chạy toàn bộ ASP.NET Core 8 pipeline
/// ngay trong bộ nhớ qua WebApplicationFactory để kiểm thử đầu-cuối HTTP cho Auth và đủ 8 phân hệ M1–M8.
/// </summary>
public class FunctionalModulesApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FunctionalModulesApiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private async Task<(HttpClient Client, JsonElement User)> LoginAndCreateClientAsync(string username, string password = "123456")
    {
        var client = _factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new
        {
            TenDangNhap = username,
            MatKhau = password
        });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        string token = body.GetProperty("token").GetString()!;
        var user = body.GetProperty("user");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, user);
    }

    [Fact]
    public async Task Auth_Login_Notifications_And_InvalidCredentials_BehaveAsExpected()
    {
        var anonClient = _factory.CreateClient();

        // 1. Bỏ trống tài khoản/mật khẩu -> 400 BadRequest
        var emptyRes = await anonClient.PostAsJsonAsync("/api/auth/login", new { TenDangNhap = "", MatKhau = "" });
        Assert.Equal(HttpStatusCode.BadRequest, emptyRes.StatusCode);

        // 2. Tài khoản không tồn tại -> 401 Unauthorized
        var unknownRes = await anonClient.PostAsJsonAsync("/api/auth/login", new { TenDangNhap = "khong.ton.tai", MatKhau = "123456" });
        Assert.Equal(HttpStatusCode.Unauthorized, unknownRes.StatusCode);

        // 3. Đăng nhập hợp lệ -> nhận JWT và tải danh sách thông báo nội bộ
        var (qlClient, user) = await LoginAndCreateClientAsync("ql.khqs");
        Assert.Equal("QL", user.GetProperty("MaVaiTro").GetString());

        var notifRes = await qlClient.GetAsync("/api/auth/notifications");
        Assert.Equal(HttpStatusCode.OK, notifRes.StatusCode);
    }

    [Fact]
    public async Task M1_Proposals_Validation_SimilarTopics_And_DraftRegistrationCrud_Succeed()
    {
        // 1. Trợ lý Viện V4 lấy danh sách đề xuất thuộc phạm vi đơn vị
        var (tkClient, _) = await LoginAndCreateClientAsync("tk.v4");
        var propRes = await tkClient.GetAsync("/api/m1/proposals?maNamHoc=2025-2026");
        Assert.Equal(HttpStatusCode.OK, propRes.StatusCode);

        // 2. Học viên hv.nam tải dữ liệu khởi tạo đăng ký & kiểm tra tiêu chuẩn nhóm
        var (hvClient, _) = await LoginAndCreateClientAsync("hv.nam");
        var initRes = await hvClient.GetAsync("/api/m1/registration-init?maNamHoc=2025-2026");
        Assert.Equal(HttpStatusCode.OK, initRes.StatusCode);
        var initJson = await initRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(initJson.GetProperty("DeTaiDeXuat").GetArrayLength() > 0);

        var valRes = await hvClient.PostAsJsonAsync("/api/m1/registrations/validate", new
        {
            MaNamHoc = "2025-2026",
            IdDeTai = 2008,
            ThanhVien = new[]
            {
                new { MaHocVien = "20210012", VaiTro = "Chủ trì" },
                new { MaHocVien = "20210089", VaiTro = "Thành viên" } // TBC 6.2 < 6.5
            },
            CanBoHuongDan = new[]
            {
                new { MaCanBo = "CB0418", LoaiHuongDan = "Chính" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, valRes.StatusCode);
        var valJson = await valRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(valJson.GetProperty("HopLe").GetBoolean());
        Assert.Equal("Không đạt tiêu chuẩn", valJson.GetProperty("KetQuaChung").GetString());

        // 3. Lưu nháp một phiếu hợp lệ rồi xóa bản nháp ngay để giữ sạch CSDL
        var saveRes = await hvClient.PostAsJsonAsync("/api/m1/registrations/save", new
        {
            MaNamHoc = "2025-2026",
            IdDeTai = 2008,
            LaDeTaiMoBoSung = false,
            GuiNopNgay = false,
            ThanhVien = new[]
            {
                new { MaHocVien = "20210012", VaiTro = "Chủ trì" }
            },
            CanBoHuongDan = new[]
            {
                new { MaCanBo = "CB0418", LoaiHuongDan = "Chính" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, saveRes.StatusCode);
        var saveJson = await saveRes.Content.ReadFromJsonAsync<JsonElement>();
        string soPhieuMoi = saveJson.GetProperty("SoPhieuDK").GetString()!;
        Assert.Equal("Nháp", saveJson.GetProperty("TrangThai").GetString());

        var delRes = await hvClient.DeleteAsync($"/api/m1/registrations/{soPhieuMoi}");
        Assert.Equal(HttpStatusCode.OK, delRes.StatusCode);

        // 4. Tra cứu đề tài tương tự theo từ khóa
        var (qlClient, _) = await LoginAndCreateClientAsync("ql.khqs");
        var simRes = await qlClient.GetAsync("/api/m1/similar-topics?keyword=mạng");
        Assert.Equal(HttpStatusCode.OK, simRes.StatusCode);
    }

    [Fact]
    public async Task M2_ProgressSummary_And_Drilldown_ReturnValidDashboardMetrics()
    {
        var (qlClient, _) = await LoginAndCreateClientAsync("ql.khqs");

        var sumRes = await qlClient.GetAsync("/api/m2/summary?maNamHoc=2025-2026&dot=1&cheDoXem=khoa");
        Assert.Equal(HttpStatusCode.OK, sumRes.StatusCode);
        var sumJson = await sumRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(30, sumJson.GetProperty("NguongPhanTram").GetInt32());
        Assert.True(sumJson.GetProperty("DanhSachDonVi").GetArrayLength() > 0);

        var drillRes = await qlClient.GetAsync("/api/m2/drilldown?maNamHoc=2025-2026&dot=1&loaiLoc=all");
        Assert.Equal(HttpStatusCode.OK, drillRes.StatusCode);
        var drillJson = await drillRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(drillJson.GetProperty("DanhSach").GetArrayLength() > 0);
    }

    [Fact]
    public async Task M3_AcceptanceScoring_Councils_FinalReports_And_ProceedingsExport_Succeed()
    {
        var (tbClient, _) = await LoginAndCreateClientAsync("tb.tb05");

        var listRes = await tbClient.GetAsync("/api/m3/scoring-topics?maNamHoc=2025-2026");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);

        var detailRes = await tbClient.GetAsync("/api/m3/scoring/2004");
        Assert.Equal(HttpStatusCode.OK, detailRes.StatusCode);
        var detailJson = await detailRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("25.K11.03", detailJson.GetProperty("DeTai").GetProperty("MaDeTai").GetString());
        Assert.Equal(6, detailJson.GetProperty("TieuChi").GetArrayLength());
        Assert.Equal(5, detailJson.GetProperty("ThanhVienTieuBan").GetArrayLength());

        var (qlClient, _) = await LoginAndCreateClientAsync("ql.khqs");
        Assert.Equal(HttpStatusCode.OK, (await qlClient.GetAsync("/api/m3/councils")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await qlClient.GetAsync("/api/m3/reports?maNamHoc=2025-2026")).StatusCode);

        var procRes = await qlClient.GetAsync("/api/m3/proceedings?maNamHoc=2025-2026");
        Assert.Equal(HttpStatusCode.OK, procRes.StatusCode);
        Assert.Contains("text/html", procRes.Content.Headers.ContentType?.ToString() ?? "");
    }

    [Fact]
    public async Task M4_RewardDssReview_And_M5_AwardsBonusOverview_ReturnExpectedData()
    {
        var (qlClient, _) = await LoginAndCreateClientAsync("ql.khqs");
        var dssRes = await qlClient.GetAsync("/api/m4/dss-review?maNamHoc=2025-2026");
        Assert.True(dssRes.IsSuccessStatusCode, await dssRes.Content.ReadAsStringAsync());

        var (dtClient, _) = await LoginAndCreateClientAsync("dt.daotao");
        var m5Res = await dtClient.GetAsync("/api/m5/overview");
        Assert.True(m5Res.IsSuccessStatusCode, await m5Res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task M6_AnnualReports_TopicSearch_And_PrintableReportExport_Succeed()
    {
        var (ldClient, _) = await LoginAndCreateClientAsync("ld.hv");

        var repRes = await ldClient.GetAsync("/api/m6/reports-summary?maNamHoc=2025-2026&dot=1");
        Assert.Equal(HttpStatusCode.OK, repRes.StatusCode);
        var repJson = await repRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(repJson.TryGetProperty("BaoCao3_TongKetNamHoc", out _));

        var searchRes = await ldClient.GetAsync("/api/m6/search-topics?maNamHoc=2025-2026&tuKhoa=viễn%20thám");
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        string searchBody = await searchRes.Content.ReadAsStringAsync();
        Assert.Contains("25.V4.02", searchBody);

        var exportRes = await ldClient.GetAsync("/api/m6/export/tiendo?maNamHoc=2025-2026&dot=1");
        Assert.Equal(HttpStatusCode.OK, exportRes.StatusCode);
        string html = await exportRes.Content.ReadAsStringAsync();
        Assert.Contains("HỌC VIỆN KỸ THUẬT QUÂN SỰ", html);
    }

    [Fact]
    public async Task M7_AdvisorCatalogCrud_ProtectsLinkedAdvisor_And_AllowsUnlinkedLifecycle()
    {
        var (qtdlClient, _) = await LoginAndCreateClientAsync("admin.data");

        var catRes = await qtdlClient.GetAsync("/api/m7/catalogs?maNamHoc=2025-2026");
        Assert.Equal(HttpStatusCode.OK, catRes.StatusCode);

        var advRes = await qtdlClient.GetAsync("/api/m7/advisors?tuKhoa=CB0412");
        Assert.Equal(HttpStatusCode.OK, advRes.StatusCode);
        var advList = await advRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(advList[0].GetProperty("CoLienKet").GetBoolean());

        // Cố tình gọi DELETE cán bộ đã có liên kết -> API từ chối 400 BadRequest
        var delLinkedRes = await qtdlClient.DeleteAsync("/api/m7/advisors/CB0412");
        Assert.Equal(HttpStatusCode.BadRequest, delLinkedRes.StatusCode);

        // Vòng đời Thêm -> Sửa -> Xóa cán bộ mới chưa phát sinh liên kết (CB9988)
        await qtdlClient.DeleteAsync("/api/m7/advisors/CB9988"); // dọn phòng trường hợp tồn đọng
        var createRes = await qtdlClient.PostAsJsonAsync("/api/m7/advisors", new
        {
            MaCanBo = "CB9988",
            HoTen = "Lê Văn Kiểm Thử",
            CapBac = "Đại úy",
            HocHam = (string?)null,
            HocVi = "Thạc sĩ",
            MaDonVi = "BM_HTTT"
        });
        Assert.Equal(HttpStatusCode.OK, createRes.StatusCode);

        var updateRes = await qtdlClient.PutAsJsonAsync("/api/m7/advisors/CB9988", new
        {
            MaCanBo = "CB9988",
            HoTen = "Lê Văn Kiểm Thử (Đã cập nhật)",
            CapBac = "Thiếu tá",
            HocHam = (string?)null,
            HocVi = "Tiến sĩ",
            MaDonVi = "BM_HTTT"
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        var deleteRes = await qtdlClient.DeleteAsync("/api/m7/advisors/CB9988");
        Assert.Equal(HttpStatusCode.OK, deleteRes.StatusCode);
    }

    [Fact]
    public async Task M8_Milestones_RequireReasonWhenUnlocking_And_AuditLogsLoadCleanly()
    {
        var (qlClient, _) = await LoginAndCreateClientAsync("ql.khqs");

        var logsRes = await qlClient.GetAsync("/api/m8/audit-logs?top=10");
        Assert.Equal(HttpStatusCode.OK, logsRes.StatusCode);

        try
        {
            var lockRes = await qlClient.PostAsJsonAsync("/api/m8/milestones/lock", new
            {
                MaNamHoc = "2025-2026",
                LoaiMoc = "CHOT_KHEN_THUONG"
            });
            Assert.Equal(HttpStatusCode.OK, lockRes.StatusCode);

            // Mở khóa nhưng để trống lý do -> phải bị từ chối 400 BadRequest
            var badUnlockRes = await qlClient.PostAsJsonAsync("/api/m8/milestones/unlock", new
            {
                MaNamHoc = "2025-2026",
                LoaiMoc = "CHOT_KHEN_THUONG",
                LyDoMoKhoa = ""
            });
            Assert.Equal(HttpStatusCode.BadRequest, badUnlockRes.StatusCode);
        }
        finally
        {
            var goodUnlockRes = await qlClient.PostAsJsonAsync("/api/m8/milestones/unlock", new
            {
                MaNamHoc = "2025-2026",
                LoaiMoc = "CHOT_KHEN_THUONG",
                LyDoMoKhoa = "Hoàn trả trạng thái Mở sau khi chạy kiểm thử tự động"
            });
            Assert.Equal(HttpStatusCode.OK, goodUnlockRes.StatusCode);
        }
    }
}
