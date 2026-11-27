using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public class TaoTaiKhoanRequest
{
    public string MaTaiKhoan { get; set; } = "";
    public string TenDangNhap { get; set; } = "";
    public string MatKhau { get; set; } = "123456";
    public string? MaCanBo { get; set; }
    public string? MaHocVien { get; set; }
    public string MaVaiTro { get; set; } = "HV";
    public string MaDonVi { get; set; } = "HVKTQS";
}

public record KhoaMocRequest(string MaNamHoc, string LoaiMoc);
public record MoKhoaMocRequest(string MaNamHoc, string LoaiMoc, string LyDoMoKhoa);

[ApiController]
[Route("api/m8")]
[Authorize]
public class M8_QuanTriHeThongController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ControlServices _control;
    private readonly IConfiguration _config;

    public M8_QuanTriHeThongController(DbHelper db, ControlServices control, IConfiguration config)
    {
        _db = db;
        _control = control;
        _config = config;
    }

    // 1. Danh sách Tài khoản & Phân quyền vai trò (tách biệt độc lập chỉ dành cho QTND - mục 4.3 & 4.6.3)
    [HttpGet("accounts")]
    [Authorize(Roles = "QTND")]
    public async Task<IActionResult> GetAccounts()
    {
        using var conn = _db.CreateConnection();
        var accounts = await conn.QueryAsync<dynamic>(@"
            SELECT tk.MaTaiKhoan, tk.TenDangNhap, tk.MaCanBo, tk.MaHocVien,
                   ISNULL(cb.HoTen, ISNULL(hv.HoTen, tk.TenDangNhap)) AS HoTen,
                   tk.TrangThai, tk.SoLanDangNhapSai, tk.KhoaDenLuc, tk.NgayTao,
                   tkvt.MaVaiTro, vt.TenVaiTro, tkvt.MaDonVi, dv.TenDonVi
            FROM TaiKhoan tk
            LEFT JOIN TaiKhoanVaiTro tkvt ON tkvt.MaTaiKhoan = tk.MaTaiKhoan
            LEFT JOIN VaiTro vt ON vt.MaVaiTro = tkvt.MaVaiTro
            LEFT JOIN DonVi dv ON dv.MaDonVi = tkvt.MaDonVi
            LEFT JOIN CanBo cb ON cb.MaCanBo = tk.MaCanBo
            LEFT JOIN HocVien hv ON hv.MaHocVien = tk.MaHocVien
            ORDER BY tk.MaTaiKhoan");

        var roles = await conn.QueryAsync<dynamic>("SELECT * FROM VaiTro ORDER BY MaVaiTro");
        var units = await conn.QueryAsync<dynamic>("SELECT MaDonVi, TenDonVi, LoaiDonVi FROM DonVi ORDER BY MaDonVi");
        return Ok(new { TaiKhoans = accounts, VaiTros = roles, DonVis = units });
    }

    [HttpPost("accounts")]
    public async Task<IActionResult> CreateOrUpdateAccount([FromBody] TaoTaiKhoanRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QTND")
        {
            return StatusCode(403, new { message = "Chỉ Quản trị người dùng mới có thẩm quyền cấp tài khoản và phân quyền vai trò." });
        }

        using var conn = _db.CreateConnection();
        string pwdHash = PasswordAndJwtHelper.HashPassword(req.MatKhau);

        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM TaiKhoan WHERE MaTaiKhoan = @Ma", new { Ma = req.MaTaiKhoan.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO TaiKhoan (MaTaiKhoan, TenDangNhap, MatKhauBam, MaCanBo, MaHocVien, TrangThai, SoLanDangNhapSai)
                VALUES (@MaTaiKhoan, @TenDangNhap, @MatKhauBam, @MaCanBo, @MaHocVien, N'Hoạt động', 0);",
                new
                {
                    MaTaiKhoan = req.MaTaiKhoan.Trim(),
                    TenDangNhap = req.TenDangNhap.Trim(),
                    MatKhauBam = pwdHash,
                    MaCanBo = string.IsNullOrWhiteSpace(req.MaCanBo) ? null : req.MaCanBo,
                    MaHocVien = string.IsNullOrWhiteSpace(req.MaHocVien) ? null : req.MaHocVien
                }
            );
        }
        else
        {
            await conn.ExecuteAsync("DELETE FROM TaiKhoanVaiTro WHERE MaTaiKhoan = @Ma", new { Ma = req.MaTaiKhoan.Trim() });
        }

        await conn.ExecuteAsync(@"
            INSERT INTO TaiKhoanVaiTro (MaTaiKhoan, MaVaiTro, MaDonVi, NgayCap)
            VALUES (@MaTaiKhoan, @MaVaiTro, @MaDonVi, CAST(SYSDATETIME() AS DATE));",
            new { MaTaiKhoan = req.MaTaiKhoan.Trim(), req.MaVaiTro, req.MaDonVi }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "GRANT_ROLE", "TaiKhoan/TaiKhoanVaiTro", req.MaTaiKhoan.Trim(), null, new { req.TenDangNhap, req.MaVaiTro, req.MaDonVi });
        return Ok(new { message = $"Đã lưu tài khoản {req.TenDangNhap} với vai trò {req.MaVaiTro} ({req.MaDonVi})." });
    }

    [HttpPost("accounts/{maTaiKhoan}/unlock")]
    public async Task<IActionResult> UnlockAccount(string maTaiKhoan)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QTND") return Forbid();

        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE TaiKhoan SET SoLanDangNhapSai = 0, KhoaDenLuc = NULL, TrangThai = N'Hoạt động' WHERE MaTaiKhoan = @Ma",
            new { Ma = maTaiKhoan }
        );
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UNLOCK_ACCOUNT", "TaiKhoan", maTaiKhoan, null, new { TrangThai = "Hoạt động" });
        return Ok(new { message = $"Đã mở khóa tài khoản {maTaiKhoan}." });
    }

    // 2. Quản lý Mốc chốt dữ liệu năm học (QL chốt và mở khóa bắt buộc kèm lý do - mục 4.2.3)
    [HttpGet("milestones")]
    public async Task<IActionResult> GetMilestones([FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        var list = await conn.QueryAsync<dynamic>(@"
            SELECT mc.*, tk1.TenDangNhap AS NguoiChotTen, tk2.TenDangNhap AS NguoiMoTen
            FROM MocChot mc
            LEFT JOIN TaiKhoan tk1 ON tk1.MaTaiKhoan = mc.MaTaiKhoan
            LEFT JOIN TaiKhoan tk2 ON tk2.MaTaiKhoan = mc.NguoiMoKhoa
            WHERE mc.MaNamHoc = @MaNamHoc
            ORDER BY mc.LoaiMoc",
            new { MaNamHoc = maNamHoc }
        );
        return Ok(list);
    }

    [HttpPost("milestones/lock")]
    public async Task<IActionResult> LockMilestone([FromBody] KhoaMocRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return StatusCode(403, new { message = "Chỉ Trợ lý Ban QLKHQS (QL) mới có thẩm quyền khóa mốc chốt dữ liệu." });

        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE MocChot
            SET TrangThai = N'Đã khóa', ThoiDiemChot = SYSDATETIME(), MaTaiKhoan = @User
            WHERE MaNamHoc = @MaNamHoc AND LoaiMoc = @LoaiMoc",
            new { User = user.MaTaiKhoan, req.MaNamHoc, req.LoaiMoc }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "LOCK_MILESTONE", "MocChot", $"{req.MaNamHoc}:{req.LoaiMoc}", null, new { TrangThai = "Đã khóa" });
        return Ok(new { message = $"Đã chốt khóa mốc '{req.LoaiMoc}' năm học {req.MaNamHoc}. Dữ liệu liên quan đã chuyển sang chế độ chỉ đọc." });
    }

    [HttpPost("milestones/unlock")]
    public async Task<IActionResult> UnlockMilestone([FromBody] MoKhoaMocRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return StatusCode(403, new { message = "Chỉ Ban Quản lý KHQS mới có thẩm quyền duyệt mở khóa dữ liệu sau khi chốt." });
        if (string.IsNullOrWhiteSpace(req.LyDoMoKhoa))
        {
            return BadRequest(new { message = "Vui lòng nhập rõ Lý do mở khóa để lưu vết kiểm tra vào nhật ký hệ thống." });
        }

        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE MocChot
            SET TrangThai = N'Mở', LyDoMoKhoa = @LyDo, NguoiMoKhoa = @User, ThoiDiemMoKhoa = SYSDATETIME()
            WHERE MaNamHoc = @MaNamHoc AND LoaiMoc = @LoaiMoc",
            new { LyDo = req.LyDoMoKhoa.Trim(), User = user.MaTaiKhoan, req.MaNamHoc, req.LoaiMoc }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UNLOCK_MILESTONE", "MocChot", $"{req.MaNamHoc}:{req.LoaiMoc}", new { TrangThai = "Đã khóa" }, new { TrangThai = "Mở", req.LyDoMoKhoa });
        return Ok(new { message = $"Đã mở khóa mốc '{req.LoaiMoc}' và ghi nhận lý do vào nhật ký hệ thống." });
    }

    // 3. Xem Nhật ký giao dịch bất biến (chỉ đọc cho LD, QTND, QTDL, QL)
    [HttpGet("audit-logs")]
    [Authorize(Roles = "LD,QTND,QTDL,QL")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] int top = 100)
    {
        using var conn = _db.CreateConnection();
        var logs = await conn.QueryAsync<dynamic>(@"
            SELECT TOP (@Top) nk.*, tk.TenDangNhap
            FROM NhatKy nk
            LEFT JOIN TaiKhoan tk ON tk.MaTaiKhoan = nk.MaTaiKhoan
            ORDER BY nk.SoNhatKy DESC",
            new { Top = Math.Clamp(top, 10, 500) }
        );
        return Ok(logs);
    }

    // 4. Sao lưu dữ liệu dự phòng trước các mốc chốt (mục 4.2.2 & 4.4.2)
    [HttpPost("backup")]
    [Authorize(Roles = "QTDL,QL")]
    public async Task<IActionResult> CreateDatabaseSnapshotBackup()
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        string storageRoot = _config["StorageRoot"] ?? @"D:\QL_DETAI_NCKH\src\storage";
        string backupDir = Path.Combine(storageRoot, "backups");
        Directory.CreateDirectory(backupDir);

        string fileName = $"backup_QL_DeTai_NCKH_{DateTime.Now:yyyyMMdd_HHmmss}.json";
        string fullPath = Path.Combine(backupDir, fileName);

        using var conn = _db.CreateConnection();
        var snapshot = new
        {
            CreatedAt = DateTime.Now,
            CreatedBy = user.TenDangNhap,
            NamHoc = await conn.QueryAsync("SELECT * FROM NamHoc"),
            DeTai = await conn.QueryAsync("SELECT * FROM DeTai"),
            PhieuDangKy = await conn.QueryAsync("SELECT * FROM PhieuDangKy"),
            PhieuTienDo = await conn.QueryAsync("SELECT * FROM PhieuTienDo"),
            BienBanNghiemThu = await conn.QueryAsync("SELECT * FROM BienBanNghiemThu"),
            MocChot = await conn.QueryAsync("SELECT * FROM MocChot")
        };

        await System.IO.File.WriteAllTextAsync(fullPath, JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true }));
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "BACKUP_DB", "System", fileName, null, new { Path = fullPath });

        return Ok(new { FileName = fileName, Path = fullPath, message = $"Đã tạo bản sao lưu an toàn: {fileName}" });
    }
}
