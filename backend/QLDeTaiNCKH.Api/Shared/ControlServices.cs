using System.Text.Json;
using Dapper;

namespace QLDeTaiNCKH.Api.Shared;

/// <summary>
/// Dịch vụ dùng chung cho Kiểm soát: Ghi nhật ký bất biến (NhatKy), Khóa mốc chốt (MocChot),
/// Thông báo (ThongBao) và Tra cứu phạm vi cây đơn vị (DonVi).
/// </summary>
public class ControlServices
{
    private readonly DbHelper _db;

    public ControlServices(DbHelper db)
    {
        _db = db;
    }

    // 1. Ghi vết thao tác vào bảng NhatKy (chỉ thêm, không sửa, không xóa - mục 4.4.1)
    public async Task GhiNhatKyAsync(
        string? maTaiKhoan,
        string thaoTac,
        string tenBang,
        string? khoaBanGhi,
        object? giaTriCu,
        object? giaTriMoi,
        string? mayTram = "127.0.0.1")
    {
        using var conn = _db.CreateConnection();
        string? jsonCu = giaTriCu == null ? null : (giaTriCu is string s1 ? s1 : JsonSerializer.Serialize(giaTriCu));
        string? jsonMoi = giaTriMoi == null ? null : (giaTriMoi is string s2 ? s2 : JsonSerializer.Serialize(giaTriMoi));

        const string sql = @"
            INSERT INTO NhatKy (ThoiGian, MaTaiKhoan, ThaoTac, TenBang, KhoaBanGhi, GiaTriCu, GiaTriMoi, MayTram)
            VALUES (SYSDATETIME(), @MaTaiKhoan, @ThaoTac, @TenBang, @KhoaBanGhi, @GiaTriCu, @GiaTriMoi, @MayTram);";

        await conn.ExecuteAsync(sql, new
        {
            MaTaiKhoan = maTaiKhoan,
            ThaoTac = thaoTac,
            TenBang = tenBang,
            KhoaBanGhi = khoaBanGhi,
            GiaTriCu = jsonCu,
            GiaTriMoi = jsonMoi,
            MayTram = mayTram
        });
    }

    // 2. Kiểm tra mốc chốt dữ liệu (mục 4.2.3 & 4.4.1)
    public async Task<(bool IsLocked, string Message)> KiemTraMocChotAsync(string maNamHoc, string loaiMoc)
    {
        using var conn = _db.CreateConnection();
        var moc = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT TrangThai, ThoiDiemChot FROM MocChot WHERE MaNamHoc = @MaNamHoc AND LoaiMoc = @LoaiMoc",
            new { MaNamHoc = maNamHoc, LoaiMoc = loaiMoc }
        );

        if (moc != null && (string)moc.TrangThai == "Đã khóa")
        {
            return (true, $"Dữ liệu mốc '{loaiMoc}' của năm học {maNamHoc} đã bị khóa chốt. Muốn chỉnh sửa phải được Ban QLKHQS mở khóa có lý do.");
        }

        return (false, "");
    }

    // 3. Gửi thông báo nội bộ tới tài khoản cá nhân
    public async Task GuiThongBaoAsync(string maTaiKhoanNhan, string tieuDe, string noiDung)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO ThongBao (MaTaiKhoanNhan, TieuDe, NoiDung, ThoiGianGui, DaDoc)
            VALUES (@MaTaiKhoanNhan, @TieuDe, @NoiDung, SYSDATETIME(), 0);",
            new { MaTaiKhoanNhan = maTaiKhoanNhan, TieuDe = tieuDe, NoiDung = noiDung });
    }

    // 4. Lấy danh sách toàn bộ mã đơn vị thuộc phạm vi quản lý (gồm đơn vị gốc và các bộ môn/đại đội/lớp trực thuộc)
    public async Task<List<string>> LayDanhSachDonViPhamViAsync(string maDonViGoc)
    {
        if (string.IsNullOrWhiteSpace(maDonViGoc) || maDonViGoc == "HVKTQS" || maDonViGoc == "PKHQS" || maDonViGoc == "PDT")
        {
            using var connAll = _db.CreateConnection();
            var all = await connAll.QueryAsync<string>("SELECT MaDonVi FROM DonVi");
            return all.ToList();
        }

        using var conn = _db.CreateConnection();
        const string sqlCte = @"
            WITH CayDonVi AS (
                SELECT MaDonVi FROM DonVi WHERE MaDonVi = @Goc
                UNION ALL
                SELECT dv.MaDonVi FROM DonVi dv
                INNER JOIN CayDonVi c ON dv.MaDonViCha = c.MaDonVi
            )
            SELECT DISTINCT MaDonVi FROM CayDonVi;";

        var list = await conn.QueryAsync<string>(sqlCte, new { Goc = maDonViGoc });
        return list.ToList();
    }

    // 5. Kiểm tra quyền xem tệp toàn văn theo mức độ mật (mục 4.2.3 & 4.4.1)
    public async Task<bool> CoQuyenXemToanVanDeTaiAsync(CurrentUserInfo user, int idDeTai)
    {
        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT IdDeTai, MaDonVi, MaTieuBan, MucDoMat FROM DeTai WHERE IdDeTai = @IdDeTai",
            new { IdDeTai = idDeTai }
        );
        if (dt == null) return false;

        string mucDoMat = dt.MucDoMat ?? "Thường";
        if (mucDoMat == "Thường") return true;

        // Ban QLKHQS và Thủ trưởng luôn có quyền kiểm tra
        if (user.MaVaiTro == "QL" || user.MaVaiTro == "LD") return true;

        // Học viên là thành viên của chính đề tài đó
        if (!string.IsNullOrEmpty(user.MaHocVien))
        {
            int isMember = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM ThanhVienDeTai WHERE IdDeTai = @Id AND MaHocVien = @Hv",
                new { Id = idDeTai, Hv = user.MaHocVien }
            );
            if (isMember > 0) return true;
        }

        // Cán bộ hướng dẫn hoặc thành viên tiểu ban chấm đề tài đó, hoặc trợ lý khoa chủ trì (với mức Hạn chế)
        if (!string.IsNullOrEmpty(user.MaCanBo))
        {
            int isAdvisor = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM HuongDanDeTai WHERE IdDeTai = @Id AND MaCanBo = @Cb",
                new { Id = idDeTai, Cb = user.MaCanBo }
            );
            if (isAdvisor > 0) return true;

            if (dt.MaTieuBan != null)
            {
                int isCouncil = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM ThanhVienTieuBan WHERE MaTieuBan = @Tb AND MaCanBo = @Cb",
                    new { Tb = (string)dt.MaTieuBan, Cb = user.MaCanBo }
                );
                if (isCouncil > 0) return true;
            }

            if (mucDoMat == "Hạn chế" && user.MaVaiTro == "TK" && user.MaDonVi == (string)dt.MaDonVi)
            {
                return true;
            }
        }

        return false;
    }
}
