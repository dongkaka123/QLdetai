using Dapper;
using Microsoft.Data.SqlClient;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Tests;

/// <summary>
/// Bộ kiểm thử tự động kiểm chứng trực tiếp CSDL 45 bảng, Trigger bất biến NhatKy và toàn bộ quy tắc R1–R10.
/// </summary>
public class RuleAndDatabaseTests
{
    private const string ConnStr = "Server=(localdb)\\MSSQLLocalDB;Database=QL_DeTai_NCKH;Trusted_Connection=True;TrustServerCertificate=True;";

    private DbHelper CreateDb() => new DbHelper(ConnStr);

    [Fact]
    public async Task Database_MustHaveExactly45Tables_And_ImmutableAuditLogTrigger()
    {
        var db = CreateDb();
        using var conn = db.CreateConnection();

        int tableCount = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'"
        );
        Assert.Equal(45, tableCount);

        // Thử xóa hoặc sửa bảng NhatKy -> bắt buộc bị Trigger TRG_NhatKy_KhongSuaXoa chặn lại!
        var ex = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await conn.ExecuteAsync("DELETE FROM NhatKy WHERE SoNhatKy = 1");
        });
        Assert.Contains("NhatKy", ex.Message);
    }

    [Fact]
    public async Task Rule_R1_R2_R3_R4_ValidateStudentStandardAndAdvisorQuota()
    {
        var rules = new RuleEngineService(CreateDb());

        // Ca 1: Học viên hệ Thường 20210089 có điểm TBC 6.2 (< ngưỡng 6.5) -> phải bị từ chối (R1)!
        var kqKhongDat = await rules.KiemTraPhieuDangKyAsync(
            "2025-2026",
            null,
            null,
            new List<HocVienDangKyInput>
            {
                new() { MaHocVien = "20210012", VaiTro = "Chủ trì" },
                new() { MaHocVien = "20210089", VaiTro = "Thành viên" }
            },
            new List<CanBoDangKyInput>
            {
                new() { MaCanBo = "CB0412", LoaiHuongDan = "Chính" }
            }
        );
        Assert.False(kqKhongDat.HopLe);
        Assert.Equal("Không đạt tiêu chuẩn", kqKhongDat.KetQuaChung);
        Assert.Contains(kqKhongDat.ChiTietHocVien, x => x.MaHocVien == "20210089" && !x.DatTieuChuan);

        // Ca 2: Học viên Hệ Quốc tế 20210401 cũng điểm 6.2 (>= ngưỡng 6.0 của Hệ Quốc tế) -> ĐẠT thành viên!
        var kqQuocTeDat = await rules.KiemTraPhieuDangKyAsync(
            "2025-2026",
            null,
            2002, // bỏ qua chính đề tài 2002 mà HV này đang tham gia
            new List<HocVienDangKyInput>
            {
                new() { MaHocVien = "20210012", VaiTro = "Chủ trì" },
                new() { MaHocVien = "20210401", VaiTro = "Thành viên" }
            },
            new List<CanBoDangKyInput>
            {
                new() { MaCanBo = "CB0412", LoaiHuongDan = "Chính" }
            }
        );
        Assert.True(kqQuocTeDat.HopLe);
        Assert.Equal("Đạt", kqQuocTeDat.KetQuaChung);
    }

    [Fact]
    public async Task Rule_R5_GenerateSequentialTopicCode_WithoutCollision()
    {
        var rules = new RuleEngineService(CreateDb());
        // Khoa V4 đã có 25.V4.01, 25.V4.02, 25.V4.03 -> mã tiếp theo phải là 25.V4.04
        string nextCodeV4 = await rules.CapMaDeTaiMoiAsync("2025-2026", "V4");
        Assert.Equal("25.V4.04", nextCodeV4);

        // Khoa K11 đã có 25.K11.03 -> mã tiếp theo phải là 25.K11.04
        string nextCodeK11 = await rules.CapMaDeTaiMoiAsync("2025-2026", "K11");
        Assert.Equal("25.K11.04", nextCodeK11);
    }

    [Fact]
    public async Task Rule_R6_ValidateProgressThresholdAndRound2Adjustments()
    {
        var rules = new RuleEngineService(CreateDb());

        // Đợt 1 khối lượng 25% (< 30%) -> Dưới ngưỡng nhưng cho phép đề nghị "Mở bổ sung"
        var d1 = await rules.KiemTraTienDoAsync("2025-2026", 1, 25, "Mở bổ sung");
        Assert.Equal("Dưới ngưỡng", d1.KetQuaNguong);
        Assert.True(d1.HopLeDieuChinh);

        // Đợt 2 đề nghị "Dừng" hoặc "Đổi tên, nội dung" -> Bị chặn theo R6!
        var d2 = await rules.KiemTraTienDoAsync("2025-2026", 2, 75, "Đổi tên, nội dung");
        Assert.Equal("Đạt ngưỡng", d2.KetQuaNguong);
        Assert.False(d2.HopLeDieuChinh);
    }

    [Fact]
    public async Task Rule_R7_R8_AcceptanceScoring_MaxCapAndClassification()
    {
        var rules = new RuleEngineService(CreateDb());

        // Ca lỗi: TC2 nhập 22 > tối đa 20 -> Không hợp lệ (khớp Hình 4.4)!
        var badScores = new List<DiemThanhVienInput>
        {
            new() { MaCanBo = "CB0501", MaTieuChi = 1, Diem = 9 },
            new() { MaCanBo = "CB0501", MaTieuChi = 2, Diem = 22 }
        };
        var resBad = await rules.TinhVaKiemTraDiemNghiemThuAsync(badScores, 5);
        Assert.False(resBad.HopLe);
        Assert.Contains(resBad.DanhSachLoi, e => e.Contains("TC2"));

        // Ca hợp lệ: 3 thành viên đạt 91, 90, 92 -> Trung bình 91.0 -> Xuất sắc
        var goodScores = new List<DiemThanhVienInput>();
        foreach (var (cb, c4) in new[] { ("CB1", 37m), ("CB2", 36m), ("CB3", 38m) })
        {
            goodScores.Add(new() { MaCanBo = cb, MaTieuChi = 1, Diem = 9 });
            goodScores.Add(new() { MaCanBo = cb, MaTieuChi = 2, Diem = 18 });
            goodScores.Add(new() { MaCanBo = cb, MaTieuChi = 3, Diem = 14 });
            goodScores.Add(new() { MaCanBo = cb, MaTieuChi = 4, Diem = c4 });
            goodScores.Add(new() { MaCanBo = cb, MaTieuChi = 5, Diem = 4 });
            goodScores.Add(new() { MaCanBo = cb, MaTieuChi = 6, Diem = 9 });
        }
        var resGood = await rules.TinhVaKiemTraDiemNghiemThuAsync(goodScores, 3);
        Assert.True(resGood.HopLe);
        Assert.Equal(91.00m, resGood.DiemTrungBinh);
        Assert.Equal("Xuất sắc", resGood.XepLoai);
    }

    [Fact]
    public async Task Rule_R9_R10_RewardReviewAndBonusPointsCap()
    {
        var rules = new RuleEngineService(CreateDb());

        // R9: Đề tài 2005 có học viên 20210308 vi phạm kỷ luật -> máy tự động kết luận "Loại"
        var dss = await rules.RaSoatDeXuatKhenThuongAsync("2025-2026");
        Assert.Contains(dss, x => x.MaDoiTuong == "2005" && x.KetQuaMayRaSoat == "Loại");
        Assert.Contains(dss, x => x.MaDoiTuong == "2001" && x.KetQuaMayRaSoat == "Bằng khen");

        // R10: Học viên 20210045 thuộc đề tài đạt giải Nhì TTST (1001) -> được cộng +2.0 điểm
        var bonus = await rules.TinhDiemCongHocPhanAsync("20210045", "45/QĐ-BQP-TTST", 1001);
        Assert.True(bonus.DuCanCu);
        Assert.Equal(2.0m, bonus.DiemCongDuocHuong);
    }

    [Fact]
    public async Task Rbac_10Roles_UnitScope_And_ConfidentialTopicAccessControl()
    {
        var db = CreateDb();
        var control = new ControlServices(db);
        using var conn = db.CreateConnection();

        // 1. Đúng 10 vai trò chuẩn mục 4.3 trong CSDL
        var roles = (await conn.QueryAsync<string>("SELECT MaVaiTro FROM VaiTro")).ToHashSet();
        Assert.Equal(10, roles.Count);
        foreach (var r in new[] { "HV", "CB", "TK", "TD", "TB", "QL", "LD", "DT", "QTND", "QTDL" })
        {
            Assert.Contains(r, roles);
        }

        // 2. Cây đơn vị đệ quy: Trợ lý Viện V4 chỉ quản lý V4 và 3 Bộ môn trực thuộc (không lấn sang K11, K1, K2)
        var phamViV4 = await control.LayDanhSachDonViPhamViAsync("V4");
        Assert.Contains("V4", phamViV4);
        Assert.Contains("BM_HTTT", phamViV4);
        Assert.DoesNotContain("K11", phamViV4);
        Assert.DoesNotContain("TD1", phamViV4);

        // 3. Trợ lý Tiểu đoàn 1 (TD1) chỉ quản lý các Đại đội & Lớp thuộc Tiểu đoàn 1 (không lấn sang TD2/VK59A)
        var phamViTd1 = await control.LayDanhSachDonViPhamViAsync("TD1");
        Assert.Contains("CNTT59C", phamViTd1);
        Assert.DoesNotContain("VK59A", phamViTd1);

        // 4. Phân quyền mức độ mật (Đề tài 2004 = 'Mật'):
        // - Học viên ngoài nhóm (hv.nam - 20210012) và Trợ lý Khoa khác (tk.v4) -> BỊ CHẶN (false)
        // - Học viên chủ trì đề tài 2004 (hv.tru - 20210201), Thư ký tiểu ban TB25_05 (CB0430) và Ban QLKHQS -> ĐƯỢC PHÉP (true)
        var hvNgoaiNhom = new CurrentUserInfo("TK_HV01", "hv.nam", "Nguyễn Hoàng Nam", "HV", "Học viên", "CNTT59C", null, "20210012");
        var tkKhoaKhac = new CurrentUserInfo("TK_TKV4", "tk.v4", "Đỗ Văn Thắng", "TK", "Trợ lý khoa", "V4", "CB0601", null);
        var hvChuTri2004 = new CurrentUserInfo("TK_HV02", "hv.tru", "Đinh Công Trứ", "HV", "Học viên", "VK59A", null, "20210201");
        var thuKyTb05 = new CurrentUserInfo("TK_TB05", "tb.tb05", "Phạm Đức Anh", "TB", "Thư ký tiểu ban", "V4", "CB0430", null);
        var banQlKhqs = new CurrentUserInfo("TK_QL01", "ql.khqs", "Trịnh Xuân Bách", "QL", "Ban QLKHQS", "HVKTQS", "CB0701", null);

        Assert.False(await control.CoQuyenXemToanVanDeTaiAsync(hvNgoaiNhom, 2004));
        Assert.False(await control.CoQuyenXemToanVanDeTaiAsync(tkKhoaKhac, 2004));
        Assert.True(await control.CoQuyenXemToanVanDeTaiAsync(hvChuTri2004, 2004));
        Assert.True(await control.CoQuyenXemToanVanDeTaiAsync(thuKyTb05, 2004));
        Assert.True(await control.CoQuyenXemToanVanDeTaiAsync(banQlKhqs, 2004));
    }
}
