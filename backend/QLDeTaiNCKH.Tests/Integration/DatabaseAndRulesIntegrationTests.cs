using System.Transactions;
using Dapper;
using Microsoft.Data.SqlClient;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Tests.Integration;

/// <summary>
/// Tầng 2 (Integration Tests): Kiểm thử tích hợp sâu với CSDL SQL Server (45 bảng, ràng buộc khóa ngoại,
/// miền giá trị, Trigger nhật ký và các trường hợp biên của RuleEngineService + ControlServices).
/// Mọi thao tác ghi thử nghiệm đều bọc trong TransactionScope tự động Rollback để giữ nguyên dữ liệu mẫu.
/// </summary>
public class DatabaseAndRulesIntegrationTests
{
    private const string ConnStr = "Server=(localdb)\\MSSQLLocalDB;Database=QL_DeTai_NCKH;Trusted_Connection=True;TrustServerCertificate=True;";

    private DbHelper CreateDb() => new DbHelper(ConnStr);

    [Fact]
    public async Task DatabaseConstraints_BlockAuditUpdate_ForeignKeyDelete_And_InvalidCheckValues()
    {
        var db = CreateDb();
        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        using var conn = db.CreateConnection();

        // 1. Trigger TRG_NhatKy_KhongSuaXoa phải chặn cả lệnh UPDATE trên bảng NhatKy
        var exUpdateAudit = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await conn.ExecuteAsync("UPDATE NhatKy SET ThaoTac = 'SUA_TRAI_PHEP' WHERE SoNhatKy = 1");
        });
        Assert.Contains("NhatKy", exUpdateAudit.Message);

        // 2. Khóa ngoại phải chặn việc xóa trực tiếp Cán bộ đang hướng dẫn đề tài (CB0412)
        await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await conn.ExecuteAsync("DELETE FROM CanBo WHERE MaCanBo = 'CB0412'");
        });

        // 3. Ràng buộc CHECK phải chặn giá trị điểm TBC vượt thang điểm 10 trên bảng HoSoHocTap
        await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await conn.ExecuteAsync("UPDATE HoSoHocTap SET DiemTBC = 12.50 WHERE MaHocVien = '20210012'");
        });
    }

    [Fact]
    public async Task RuleEngine_RegistrationValidation_HandlesGroupStructure_Duplicates_And_AdvisorQuota()
    {
        var db = CreateDb();
        var rules = new RuleEngineService(db);

        // Ca 1: Nhóm không có học viên Chủ trì (0 chủ trì) -> Vượt định mức / Không hợp lệ
        var noLeader = await rules.KiemTraPhieuDangKyAsync(
            "2025-2026",
            null,
            null,
            new List<HocVienDangKyInput>
            {
                new() { MaHocVien = "20210012", VaiTro = "Thành viên" }
            },
            new List<CanBoDangKyInput>
            {
                new() { MaCanBo = "CB0412", LoaiHuongDan = "Chính" }
            }
        );
        Assert.False(noLeader.HopLe);
        Assert.Equal("Vượt định mức", noLeader.KetQuaChung);

        // Ca 2: Khai trùng 1 học viên 2 lần trong cùng phiếu -> Không hợp lệ
        var dupStudent = await rules.KiemTraPhieuDangKyAsync(
            "2025-2026",
            null,
            null,
            new List<HocVienDangKyInput>
            {
                new() { MaHocVien = "20210012", VaiTro = "Chủ trì" },
                new() { MaHocVien = "20210012", VaiTro = "Thành viên" }
            },
            new List<CanBoDangKyInput>
            {
                new() { MaCanBo = "CB0412", LoaiHuongDan = "Chính" }
            }
        );
        Assert.False(dupStudent.HopLe);
        Assert.Contains(dupStudent.DanhSachLoi, x => x.Contains("trùng"));

        // Ca 3: Mã học viên không tồn tại trong danh mục -> Không đạt tiêu chuẩn
        var missingStudent = await rules.KiemTraPhieuDangKyAsync(
            "2025-2026",
            null,
            null,
            new List<HocVienDangKyInput>
            {
                new() { MaHocVien = "99999999", VaiTro = "Chủ trì" }
            },
            new List<CanBoDangKyInput>
            {
                new() { MaCanBo = "CB0412", LoaiHuongDan = "Chính" }
            }
        );
        Assert.False(missingStudent.HopLe);
        Assert.Equal("Không đạt tiêu chuẩn", missingStudent.KetQuaChung);

        // Ca 4: Cán bộ CB0412 đang hướng dẫn chính 2 đề tài (2001, 2003); giả lập thêm đề tài thứ 3 trong TransactionScope -> Chạm trần 3/3!
        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        using (var conn = db.CreateConnection())
        {
            await conn.ExecuteAsync(@"
                INSERT INTO DeTai (IdDeTai, MaDeTai, TenDeTai, LinhVuc, MucTieu, NoiDung, SanPhamDuKien, TrangThai, PhienToanThe, MaNamHoc, MaDonVi, MucDoMat, KetQuaXetChon)
                VALUES (9901, '25.V4.99', N'Đề tài giả lập kiểm tra trần định mức CBHD', N'CNTT', N'Mục tiêu thử', N'Nội dung thử', N'Báo cáo', N'Đang thực hiện', 0, '2025-2026', 'V4', N'Thường', N'Đạt');
                INSERT INTO HuongDanDeTai (IdDeTai, MaCanBo, LoaiHuongDan, NgayBatDau)
                VALUES (9901, 'CB0412', N'Chính', '2025-09-25');");
        }

        var quotaFull = await rules.KiemTraPhieuDangKyAsync(
            "2025-2026",
            null,
            null,
            new List<HocVienDangKyInput>
            {
                new() { MaHocVien = "20210012", VaiTro = "Chủ trì" }
            },
            new List<CanBoDangKyInput>
            {
                new() { MaCanBo = "CB0412", LoaiHuongDan = "Chính" }
            }
        );
        Assert.False(quotaFull.HopLe);
        Assert.Equal("Vượt định mức", quotaFull.KetQuaChung);
        Assert.Equal(3, quotaFull.SoDeTaiCBHDChinhDangHD);
    }

    [Fact]
    public async Task RuleEngine_ProgressBoundaries_ScoringValidation_And_BonusPointCapInDb()
    {
        var db = CreateDb();
        var rules = new RuleEngineService(db);

        // 1. Biên ngưỡng tiến độ Đợt 1 (30%) và Đợt 2 (70%)
        var r1Below = await rules.KiemTraTienDoAsync("2025-2026", 1, 29, null);
        var r1Exact = await rules.KiemTraTienDoAsync("2025-2026", 1, 30, null);
        var r2Below = await rules.KiemTraTienDoAsync("2025-2026", 2, 69, "Đổi thành viên");
        var r2Exact = await rules.KiemTraTienDoAsync("2025-2026", 2, 70, "Đổi thành viên");

        Assert.Equal("Dưới ngưỡng", r1Below.KetQuaNguong);
        Assert.Equal("Đạt ngưỡng", r1Exact.KetQuaNguong);
        Assert.Equal("Dưới ngưỡng", r2Below.KetQuaNguong);
        Assert.Equal("Đạt ngưỡng", r2Exact.KetQuaNguong);
        Assert.True(r2Exact.HopLeDieuChinh);

        // 2. Điểm nghiệm thu âm hoặc danh sách rỗng -> Không hợp lệ
        var emptyScores = await rules.TinhVaKiemTraDiemNghiemThuAsync(new List<DiemThanhVienInput>(), 5);
        Assert.False(emptyScores.HopLe);

        var negativeScore = await rules.TinhVaKiemTraDiemNghiemThuAsync(
            new List<DiemThanhVienInput> { new() { MaCanBo = "CB0501", MaTieuChi = 1, Diem = -2 } },
            5
        );
        Assert.False(negativeScore.HopLe);

        // 3. Cộng điểm học phần: Học viên ngoài nhóm đề tài đạt giải bị từ chối; khi đã tích lũy 9.0 điểm chỉ được cộng thêm tối đa 1.0
        var outsiderBonus = await rules.TinhDiemCongHocPhanAsync("20210201", "45/QĐ-BQP-TTST", 1001);
        Assert.False(outsiderBonus.DuCanCu);
        Assert.Equal(0m, outsiderBonus.DiemCongDuocHuong);

        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        using (var conn = db.CreateConnection())
        {
            await conn.ExecuteAsync(@"
                INSERT INTO QDCongDiem (SoQD, NgayKy, MaDonVi)
                VALUES (N'QD-TEST-99', '2025-05-01', 'V4');
                INSERT INTO DonCongDiem (SoDon, NgayNop, HocPhan, KetQuaKiemTra, MaHocVien, SoVBKetQua, IdDeTai, SoQDCongDiem, DiemCong)
                VALUES ('DON-TEST-99', '2025-05-01', N'An toàn mạng', N'Đủ căn cứ', '20210045', N'45/QĐ-BQP-TTST', 1001, N'QD-TEST-99', 9.0);");
        }

        var cappedBonus = await rules.TinhDiemCongHocPhanAsync("20210045", "45/QĐ-BQP-TTST", 1001);
        Assert.True(cappedBonus.DuCanCu);
        Assert.Equal(9.0m, cappedBonus.TongDaCongTruocDo);
        Assert.Equal(1.0m, cappedBonus.DiemCongDuocHuong);
    }

    [Fact]
    public async Task ControlServices_MilestoneLock_And_Notification_OperateCleanlyInTransaction()
    {
        var db = CreateDb();
        var control = new ControlServices(db);

        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        using var conn = db.CreateConnection();

        // Mặc định mốc CHOT_DANH_MUC đang Mở
        var initialState = await control.KiemTraMocChotAsync("2025-2026", "CHOT_DANH_MUC");
        Assert.False(initialState.IsLocked);

        // Khóa mốc chốt trong TransactionScope -> KiemTraMocChotAsync phải báo Đã khóa
        await conn.ExecuteAsync(
            "UPDATE MocChot SET TrangThai = N'Đã khóa', ThoiDiemChot = SYSDATETIME() WHERE MaNamHoc = '2025-2026' AND LoaiMoc = 'CHOT_DANH_MUC'"
        );
        var lockedState = await control.KiemTraMocChotAsync("2025-2026", "CHOT_DANH_MUC");
        Assert.True(lockedState.IsLocked);

        // Gửi thông báo nội bộ -> đọc lại thấy bản ghi mới
        int beforeCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM ThongBao WHERE MaTaiKhoanNhan = 'TK_HV01'");
        await control.GuiThongBaoAsync("TK_HV01", "Thông báo kiểm thử", "Nội dung thông báo trong TransactionScope");
        int afterCount = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM ThongBao WHERE MaTaiKhoanNhan = 'TK_HV01'");
        Assert.Equal(beforeCount + 1, afterCount);
    }
}
