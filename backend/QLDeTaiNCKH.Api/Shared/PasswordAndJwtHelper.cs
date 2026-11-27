using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace QLDeTaiNCKH.Api.Shared;

public record CurrentUserInfo(
    string MaTaiKhoan,
    string TenDangNhap,
    string HoTen,
    string MaVaiTro,
    string TenVaiTro,
    string MaDonVi,
    string? MaCanBo,
    string? MaHocVien
);

public static class PasswordAndJwtHelper
{
    // Băm mật khẩu mới bằng PBKDF2-SHA256 chuẩn của .NET
    public static string HashPassword(string plainPassword)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(plainPassword),
            salt,
            10000,
            HashAlgorithmName.SHA256,
            32
        );
        return $"PBKDF2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    // Kiểm tra mật khẩu (hỗ trợ cả PBKDF2 và mã băm SHA2_256 khởi tạo từ file SQL mẫu)
    public static bool VerifyPassword(string plainPassword, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(storedHash)) return false;

        if (storedHash.StartsWith("PBKDF2$"))
        {
            string[] parts = storedHash.Split('$');
            if (parts.Length != 3) return false;
            try
            {
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expected = Convert.FromBase64String(parts[2]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                    Encoding.UTF8.GetBytes(plainPassword),
                    salt,
                    10000,
                    HashAlgorithmName.SHA256,
                    32
                );
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        // Khớp với HASHBYTES('SHA2_256', 'MTA_2026:' + plainPassword) trong 03_seed_mta_data.sql
        byte[] shaBytes = SHA256.HashData(Encoding.ASCII.GetBytes("MTA_2026:" + plainPassword));
        string hexUpper = Convert.ToHexString(shaBytes);
        return string.Equals(hexUpper, storedHash.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static string GenerateJwtToken(CurrentUserInfo user, IConfiguration config)
    {
        string secret = config["Jwt:SecretKey"] ?? "MTA_QL_DETAI_NCKH_2026_SECRET_KEY_32BYTES_MIN!";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new("MaTaiKhoan", user.MaTaiKhoan),
            new("TenDangNhap", user.TenDangNhap),
            new("HoTen", user.HoTen),
            new(ClaimTypes.Role, user.MaVaiTro),
            new("MaVaiTro", user.MaVaiTro),
            new("TenVaiTro", user.TenVaiTro),
            new("MaDonVi", user.MaDonVi),
            new("MaCanBo", user.MaCanBo ?? ""),
            new("MaHocVien", user.MaHocVien ?? "")
        };

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"] ?? "QLDeTaiNCKH.Api",
            audience: config["Jwt:Audience"] ?? "QLDeTaiNCKH.Client",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static CurrentUserInfo GetCurrentUser(ClaimsPrincipal principal)
    {
        string maTk = principal.FindFirstValue("MaTaiKhoan") ?? "TK_QL01";
        string user = principal.FindFirstValue("TenDangNhap") ?? "ql.khqs";
        string hoTen = principal.FindFirstValue("HoTen") ?? user;
        string vaiTro = principal.FindFirstValue("MaVaiTro") ?? principal.FindFirstValue(ClaimTypes.Role) ?? "QL";
        string tenVaiTro = principal.FindFirstValue("TenVaiTro") ?? vaiTro;
        string maDonVi = principal.FindFirstValue("MaDonVi") ?? "HVKTQS";
        string? maCb = principal.FindFirstValue("MaCanBo");
        string? maHv = principal.FindFirstValue("MaHocVien");

        return new CurrentUserInfo(
            maTk,
            user,
            hoTen,
            vaiTro,
            tenVaiTro,
            maDonVi,
            string.IsNullOrWhiteSpace(maCb) ? null : maCb,
            string.IsNullOrWhiteSpace(maHv) ? null : maHv
        );
    }
}
