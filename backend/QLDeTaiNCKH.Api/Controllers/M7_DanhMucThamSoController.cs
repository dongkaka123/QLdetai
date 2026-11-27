using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public class CanBoUpsertRequest
{
    public string MaCanBo { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string? CapBac { get; set; }
    public string? HocHam { get; set; }
    public string? HocVi { get; set; }
    public string MaDonVi { get; set; } = "";
}

public class HocVienUpsertRequest
{
    public string MaHocVien { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateTime NgaySinh { get; set; } = new DateTime(2003, 1, 1);
    public string LoaiDaoTao { get; set; } = "Học viên";
    public string HeDaoTao { get; set; } = "Thường";
    public string MaDonVi { get; set; } = "";
    public decimal DiemTBC { get; set; } = 7.5m;
    public bool NoMon { get; set; }
    public bool LuuBan { get; set; }
    public bool ViPhamKyLuat { get; set; }
}

[ApiController]
[Route("api/m7")]
[Authorize]
public class M7_DanhMucThamSoController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly ControlServices _control;

    public M7_DanhMucThamSoController(DbHelper db, ControlServices control)
    {
        _db = db;
        _control = control;
    }

    // =========================================================================
    // A. QUẢN LÝ DANH MỤC CÁN BỘ HƯỚNG DẪN (KHỚP 100% HÌNH 4.7 MỤC 4.7)
    // =========================================================================
    [HttpGet("advisors")]
    public async Task<IActionResult> GetAdvisors([FromQuery] string? tuKhoa = null, [FromQuery] string? maDonVi = null)
    {
        using var conn = _db.CreateConnection();
        var all = (await conn.QueryAsync<dynamic>(@"
            SELECT cb.MaCanBo, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi, cb.MaDonVi,
                   dv.TenDonVi, dv.MaDonViCha, cha.TenDonVi AS TenDonViCha,
                   (SELECT COUNT(DISTINCT hd.IdDeTai) FROM HuongDanDeTai hd
                    JOIN DeTai dt ON dt.IdDeTai = hd.IdDeTai
                    WHERE hd.MaCanBo = cb.MaCanBo AND dt.MaNamHoc = '2025-2026' AND dt.TrangThai <> N'Dừng') AS SoDeTaiDangHD,
                   (SELECT COUNT(1) FROM PhieuDeXuat WHERE MaCanBo = cb.MaCanBo)
                 + (SELECT COUNT(1) FROM HuongDanDangKy WHERE MaCanBo = cb.MaCanBo)
                 + (SELECT COUNT(1) FROM HuongDanDeTai WHERE MaCanBo = cb.MaCanBo)
                 + (SELECT COUNT(1) FROM ThanhVienTieuBan WHERE MaCanBo = cb.MaCanBo) AS TongLienKet
            FROM CanBo cb
            JOIN DonVi dv ON dv.MaDonVi = cb.MaDonVi
            LEFT JOIN DonVi cha ON cha.MaDonVi = dv.MaDonViCha
            ORDER BY cb.MaCanBo")).ToList();

        if (!string.IsNullOrWhiteSpace(maDonVi))
        {
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(maDonVi);
            all = all.Where(x => phamVi.Contains((string)x.MaDonVi)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            string kw = tuKhoa.Trim().ToLowerInvariant();
            all = all.Where(x => ($"{x.MaCanBo} {x.HoTen}").ToLowerInvariant().Contains(kw)).ToList();
        }

        var output = all.Select(x => new
        {
            x.MaCanBo,
            x.HoTen,
            x.CapBac,
            x.HocHam,
            x.HocVi,
            x.MaDonVi,
            TenBoMonDonVi = x.TenDonViCha != null ? $"{x.TenDonVi} – {x.TenDonViCha}" : (string)x.TenDonVi,
            SoDeTaiDangHD = (int)x.SoDeTaiDangHD,
            CoLienKet = (int)x.TongLienKet > 0
        });

        return Ok(output);
    }

    [HttpPost("advisors")]
    [Authorize(Roles = "QTDL")]
    public async Task<IActionResult> CreateAdvisor([FromBody] CanBoUpsertRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (string.IsNullOrWhiteSpace(req.MaCanBo) || string.IsNullOrWhiteSpace(req.HoTen) || string.IsNullOrWhiteSpace(req.MaDonVi))
        {
            return BadRequest(new { message = "Bắt buộc nhập Mã cán bộ, Họ và tên và Bộ môn/Đơn vị." });
        }

        using var conn = _db.CreateConnection();
        int dup = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM CanBo WHERE MaCanBo = @Ma", new { Ma = req.MaCanBo.Trim() });
        if (dup > 0)
        {
            return BadRequest(new { message = $"Mã cán bộ '{req.MaCanBo}' đã tồn tại trong CSDL, không được phép trùng!" });
        }

        await conn.ExecuteAsync(@"
            INSERT INTO CanBo (MaCanBo, HoTen, CapBac, HocHam, HocVi, MaDonVi)
            VALUES (@MaCanBo, @HoTen, @CapBac, @HocHam, @HocVi, @MaDonVi);",
            new { MaCanBo = req.MaCanBo.Trim(), HoTen = req.HoTen.Trim(), req.CapBac, req.HocHam, req.HocVi, req.MaDonVi }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "CanBo", req.MaCanBo.Trim(), null, req);
        return Ok(new { message = $"Đã thêm mới cán bộ {req.MaCanBo} – {req.HoTen} thành công." });
    }

    [HttpPut("advisors/{maCanBo}")]
    [Authorize(Roles = "QTDL")]
    public async Task<IActionResult> UpdateAdvisor(string maCanBo, [FromBody] CanBoUpsertRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (string.IsNullOrWhiteSpace(req.HoTen) || string.IsNullOrWhiteSpace(req.MaDonVi))
        {
            return BadRequest(new { message = "Bắt buộc nhập Họ và tên và Bộ môn/Đơn vị." });
        }

        using var conn = _db.CreateConnection();
        var oldRow = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM CanBo WHERE MaCanBo = @Ma", new { Ma = maCanBo });
        if (oldRow == null) return NotFound(new { message = "Không tìm thấy cán bộ." });

        await conn.ExecuteAsync(@"
            UPDATE CanBo
            SET HoTen = @HoTen, CapBac = @CapBac, HocHam = @HocHam, HocVi = @HocVi, MaDonVi = @MaDonVi
            WHERE MaCanBo = @MaCanBo;",
            new { MaCanBo = maCanBo, HoTen = req.HoTen.Trim(), req.CapBac, req.HocHam, req.HocVi, req.MaDonVi }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UPDATE", "CanBo", maCanBo, oldRow, req);
        return Ok(new { message = $"Đã cập nhật thông tin cán bộ {maCanBo} thành công." });
    }

    // Xóa có điều kiện: chặn tuyệt đối nếu đã phát sinh dữ liệu ở 4 bảng liên kết (Hình 4.7)
    [HttpDelete("advisors/{maCanBo}")]
    [Authorize(Roles = "QTDL")]
    public async Task<IActionResult> DeleteAdvisor(string maCanBo)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var oldRow = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM CanBo WHERE MaCanBo = @Ma", new { Ma = maCanBo });
        if (oldRow == null) return NotFound(new { message = "Không tìm thấy cán bộ." });

        int tongLienKet = await conn.ExecuteScalarAsync<int>(@"
            SELECT (SELECT COUNT(1) FROM PhieuDeXuat WHERE MaCanBo = @Ma)
                 + (SELECT COUNT(1) FROM HuongDanDangKy WHERE MaCanBo = @Ma)
                 + (SELECT COUNT(1) FROM HuongDanDeTai WHERE MaCanBo = @Ma)
                 + (SELECT COUNT(1) FROM ThanhVienTieuBan WHERE MaCanBo = @Ma)",
            new { Ma = maCanBo }
        );

        if (tongLienKet > 0)
        {
            return BadRequest(new
            {
                message = $"Không thể xóa cán bộ {maCanBo} vì đã phát sinh {tongLienKet} hồ sơ đề xuất, hướng dẫn đề tài hoặc tham gia tiểu ban nghiệm thu."
            });
        }

        await conn.ExecuteAsync("DELETE FROM CanBo WHERE MaCanBo = @Ma", new { Ma = maCanBo });
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "DELETE", "CanBo", maCanBo, oldRow, null);
        return Ok(new { message = $"Đã xóa cán bộ {maCanBo} khỏi danh mục." });
    }

    // =========================================================================
    // B. CÁC DANH MỤC & THAM SỐ CÒN LẠI (DonVi, HocVien, NamHoc, TieuChi, GiaiThuong, MucThuong)
    // =========================================================================
    [HttpGet("catalogs")]
    public async Task<IActionResult> GetAllCatalogs([FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        var donVis = await conn.QueryAsync<dynamic>("SELECT * FROM DonVi ORDER BY LoaiDonVi, MaDonVi");
        var namHocs = await conn.QueryAsync<NamHocParams>("SELECT * FROM NamHoc ORDER BY MaNamHoc DESC");
        var tieuChis = await conn.QueryAsync<dynamic>("SELECT * FROM TieuChiDanhGia ORDER BY MaTieuChi");
        var giaiThuongs = await conn.QueryAsync<dynamic>("SELECT * FROM GiaiThuong ORDER BY MaGiai");
        var mucGiais = await conn.QueryAsync<dynamic>("SELECT * FROM MucGiai ORDER BY MaGiai, DiemCong DESC");
        var mucThuongs = await conn.QueryAsync<dynamic>("SELECT * FROM MucThuong WHERE MaNamHoc = @MaNamHoc", new { MaNamHoc = maNamHoc });
        var hocViens = await conn.QueryAsync<dynamic>(@"
            SELECT hv.*, v.TenLop, v.TenDaiDoi, v.TenTieuDoan,
                   ISNULL(hs.DiemTBC, 0) AS DiemTBC, ISNULL(hs.NoMon, 0) AS NoMon,
                   ISNULL(hs.LuuBan, 0) AS LuuBan, ISNULL(hs.ViPhamKyLuat, 0) AS ViPhamKyLuat
            FROM HocVien hv
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = hv.MaHocVien
            LEFT JOIN HoSoHocTap hs ON hs.MaHocVien = hv.MaHocVien AND hs.MaNamHoc = @MaNamHoc
            ORDER BY hv.MaHocVien",
            new { MaNamHoc = maNamHoc }
        );

        return Ok(new
        {
            DonVis = donVis,
            NamHocs = namHocs,
            TieuChiDanhGias = tieuChis,
            GiaiThuongs = giaiThuongs,
            MucGiais = mucGiais,
            MucThuongs = mucThuongs,
            HocViens = hocViens
        });
    }

    // Cập nhật 15 tham số quy định của Năm học (chỉ dành riêng cho Quản trị dữ liệu QTDL - mục 4.3 & 4.6.3)
    [HttpPut("academic-years/{maNamHoc}")]
    [Authorize(Roles = "QTDL")]
    public async Task<IActionResult> UpdateNamHocParams(string maNamHoc, [FromBody] NamHocParams req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var oldRow = await conn.QueryFirstOrDefaultAsync<NamHocParams>("SELECT * FROM NamHoc WHERE MaNamHoc = @Ma", new { Ma = maNamHoc });

        if (oldRow == null)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO NamHoc (
                    MaNamHoc, NguongCTThuong, NguongCTQT, NguongTVThuong, NguongTVQT,
                    SoDeTaiToiDaHV, SoChuTriToiDaHV, SoHVToiDa, SoCBHDToiDa, SoHDChinhToiDa,
                    NguongTienDo1, NguongTienDo2, TyLeBangKhen, TyLeGiayKhen, VanBanCanCu
                ) VALUES (
                    @MaNamHoc, @NguongCTThuong, @NguongCTQT, @NguongTVThuong, @NguongTVQT,
                    @SoDeTaiToiDaHV, @SoChuTriToiDaHV, @SoHVToiDa, @SoCBHDToiDa, @SoHDChinhToiDa,
                    @NguongTienDo1, @NguongTienDo2, @TyLeBangKhen, @TyLeGiayKhen, @VanBanCanCu
                );", req);
        }
        else
        {
            await conn.ExecuteAsync(@"
                UPDATE NamHoc SET
                    NguongCTThuong = @NguongCTThuong, NguongCTQT = @NguongCTQT,
                    NguongTVThuong = @NguongTVThuong, NguongTVQT = @NguongTVQT,
                    SoDeTaiToiDaHV = @SoDeTaiToiDaHV, SoChuTriToiDaHV = @SoChuTriToiDaHV,
                    SoHVToiDa = @SoHVToiDa, SoCBHDToiDa = @SoCBHDToiDa, SoHDChinhToiDa = @SoHDChinhToiDa,
                    NguongTienDo1 = @NguongTienDo1, NguongTienDo2 = @NguongTienDo2,
                    TyLeBangKhen = @TyLeBangKhen, TyLeGiayKhen = @TyLeGiayKhen, VanBanCanCu = @VanBanCanCu
                WHERE MaNamHoc = @MaNamHoc;",
                new
                {
                    MaNamHoc = maNamHoc,
                    req.NguongCTThuong, req.NguongCTQT, req.NguongTVThuong, req.NguongTVQT,
                    req.SoDeTaiToiDaHV, req.SoChuTriToiDaHV, req.SoHVToiDa, req.SoCBHDToiDa, req.SoHDChinhToiDa,
                    req.NguongTienDo1, req.NguongTienDo2, req.TyLeBangKhen, req.TyLeGiayKhen, req.VanBanCanCu
                }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UPDATE_PARAMS", "NamHoc", maNamHoc, oldRow, req);
        return Ok(new { message = $"Đã cập nhật tham số quy định năm học {maNamHoc}." });
    }

    // Thêm / Cập nhật Học viên & Hồ sơ học tập (chỉ QTDL)
    [HttpPost("students")]
    [Authorize(Roles = "QTDL")]
    public async Task<IActionResult> SaveStudent([FromBody] HocVienUpsertRequest req, [FromQuery] string maNamHoc = "2025-2026")
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM HocVien WHERE MaHocVien = @Ma", new { Ma = req.MaHocVien.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO HocVien (MaHocVien, HoTen, NgaySinh, LoaiDaoTao, HeDaoTao, MaDonVi)
                VALUES (@MaHocVien, @HoTen, @NgaySinh, @LoaiDaoTao, @HeDaoTao, @MaDonVi);",
                new { MaHocVien = req.MaHocVien.Trim(), req.HoTen, req.NgaySinh, req.LoaiDaoTao, req.HeDaoTao, req.MaDonVi }
            );
        }
        else
        {
            await conn.ExecuteAsync(@"
                UPDATE HocVien SET HoTen = @HoTen, NgaySinh = @NgaySinh, LoaiDaoTao = @LoaiDaoTao, HeDaoTao = @HeDaoTao, MaDonVi = @MaDonVi
                WHERE MaHocVien = @MaHocVien;",
                new { MaHocVien = req.MaHocVien.Trim(), req.HoTen, req.NgaySinh, req.LoaiDaoTao, req.HeDaoTao, req.MaDonVi }
            );
        }

        int hasHs = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM HoSoHocTap WHERE MaNamHoc = @Nam AND MaHocVien = @Ma",
            new { Nam = maNamHoc, Ma = req.MaHocVien.Trim() }
        );
        if (hasHs == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO HoSoHocTap (MaNamHoc, MaHocVien, DiemTBC, NoMon, LuuBan, ViPhamKyLuat, HoanThanhNhiemVu, NgayCapNhat)
                VALUES (@Nam, @Ma, @Diem, @NoMon, @LuuBan, @ViPham, 1, CAST(SYSDATETIME() AS DATE));",
                new { Nam = maNamHoc, Ma = req.MaHocVien.Trim(), Diem = req.DiemTBC, req.NoMon, req.LuuBan, ViPham = req.ViPhamKyLuat }
            );
        }
        else
        {
            await conn.ExecuteAsync(@"
                UPDATE HoSoHocTap SET DiemTBC = @Diem, NoMon = @NoMon, LuuBan = @LuuBan, ViPhamKyLuat = @ViPham, NgayCapNhat = CAST(SYSDATETIME() AS DATE)
                WHERE MaNamHoc = @Nam AND MaHocVien = @Ma;",
                new { Nam = maNamHoc, Ma = req.MaHocVien.Trim(), Diem = req.DiemTBC, req.NoMon, req.LuuBan, ViPham = req.ViPhamKyLuat }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UPSERT", "HocVien/HoSoHocTap", req.MaHocVien.Trim(), null, req);
        return Ok(new { message = $"Đã lưu hồ sơ học viên {req.MaHocVien} – {req.HoTen}." });
    }
}
