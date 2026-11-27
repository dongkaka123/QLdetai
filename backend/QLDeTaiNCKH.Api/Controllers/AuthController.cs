using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public record LoginRequest(string TenDangNhap, string MatKhau);

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ControlServices _control;
    private readonly IConfiguration _config;

    public AuthController(DbHelper db, ControlServices control, IConfiguration config)
    {
        _db = db;
        _control = control;
        _config = config;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.TenDangNhap) || string.IsNullOrWhiteSpace(req.MatKhau))
        {
            return BadRequest(new { message = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu." });
        }

        using var conn = _db.CreateConnection();
        var tk = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT tk.*,
                   ISNULL(cb.HoTen, ISNULL(hv.HoTen, tk.TenDangNhap)) AS HoTen,
                   vt.MaVaiTro, vt.TenVaiTro, tkvt.MaDonVi, dv.TenDonVi
            FROM TaiKhoan tk
            JOIN TaiKhoanVaiTro tkvt ON tkvt.MaTaiKhoan = tk.MaTaiKhoan
            JOIN VaiTro vt ON vt.MaVaiTro = tkvt.MaVaiTro
            JOIN DonVi dv ON dv.MaDonVi = tkvt.MaDonVi
            LEFT JOIN CanBo cb ON cb.MaCanBo = tk.MaCanBo
            LEFT JOIN HocVien hv ON hv.MaHocVien = tk.MaHocVien
            WHERE tk.TenDangNhap = @TenDangNhap",
            new { TenDangNhap = req.TenDangNhap.Trim() }
        );

        if (tk == null)
        {
            return Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không đúng." });
        }

        if ((string)tk.TrangThai != "Hoạt động")
        {
            return Unauthorized(new { message = $"Tài khoản đang ở trạng thái '{tk.TrangThai}', liên hệ Quản trị người dùng." });
        }

        // Kiểm tra khóa tạm do đăng nhập sai nhiều lần (mục 4.2.4)
        DateTime? khoaDenLuc = tk.KhoaDenLuc;
        if (khoaDenLuc.HasValue && khoaDenLuc.Value > DateTime.Now)
        {
            return Unauthorized(new { message = $"Tài khoản đang bị khóa tạm đến {khoaDenLuc.Value:HH:mm:ss dd/MM/yyyy} do nhập sai mật khẩu quá 5 lần." });
        }

        bool ok = PasswordAndJwtHelper.VerifyPassword(req.MatKhau, (string)tk.MatKhauBam);
        if (!ok)
        {
            int soLanSai = (int)tk.SoLanDangNhapSai + 1;
            DateTime? khoaMoi = soLanSai >= 5 ? DateTime.Now.AddMinutes(15) : null;
            await conn.ExecuteAsync(@"
                UPDATE TaiKhoan
                SET SoLanDangNhapSai = @SoLanSai, KhoaDenLuc = @KhoaDenLuc
                WHERE MaTaiKhoan = @MaTaiKhoan",
                new { SoLanSai = soLanSai, KhoaDenLuc = khoaMoi, MaTaiKhoan = (string)tk.MaTaiKhoan }
            );

            string canhBao = soLanSai >= 5
                ? "Nhập sai mật khẩu 5 lần liên tiếp. Tài khoản tạm khóa trong 15 phút."
                : $"Sai mật khẩu ({soLanSai}/5 lần cho phép).";
            return Unauthorized(new { message = canhBao });
        }

        // Đăng nhập thành công -> xóa bộ đếm sai
        await conn.ExecuteAsync(
            "UPDATE TaiKhoan SET SoLanDangNhapSai = 0, KhoaDenLuc = NULL WHERE MaTaiKhoan = @MaTaiKhoan",
            new { MaTaiKhoan = (string)tk.MaTaiKhoan }
        );

        var userInfo = new CurrentUserInfo(
            (string)tk.MaTaiKhoan,
            (string)tk.TenDangNhap,
            (string)tk.HoTen,
            (string)tk.MaVaiTro,
            (string)tk.TenVaiTro,
            (string)tk.MaDonVi,
            tk.MaCanBo as string,
            tk.MaHocVien as string
        );

        string token = PasswordAndJwtHelper.GenerateJwtToken(userInfo, _config);
        await _control.GhiNhatKyAsync(userInfo.MaTaiKhoan, "LOGIN", "TaiKhoan", userInfo.MaTaiKhoan, null, new { userInfo.TenDangNhap, userInfo.MaVaiTro }, HttpContext.Connection.RemoteIpAddress?.ToString());

        return Ok(new
        {
            token,
            user = new
            {
                userInfo.MaTaiKhoan,
                userInfo.TenDangNhap,
                userInfo.HoTen,
                userInfo.MaVaiTro,
                userInfo.TenVaiTro,
                userInfo.MaDonVi,
                TenDonVi = (string)tk.TenDonVi,
                userInfo.MaCanBo,
                userInfo.MaHocVien
            }
        });
    }

    [HttpGet("notifications")]
    [Authorize]
    public async Task<IActionResult> GetNotifications()
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var list = await conn.QueryAsync<dynamic>(
            "SELECT TOP 30 * FROM ThongBao WHERE MaTaiKhoanNhan = @Ma ORDER BY ThoiGianGui DESC",
            new { Ma = user.MaTaiKhoan }
        );
        return Ok(list);
    }

    [HttpPost("notifications/{id:int}/read")]
    [Authorize]
    public async Task<IActionResult> MarkNotificationRead(int id)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE ThongBao SET DaDoc = 1 WHERE MaThongBao = @Id AND MaTaiKhoanNhan = @Ma",
            new { Id = id, Ma = user.MaTaiKhoan }
        );
        return Ok(new { ok = true });
    }
}
