using System.Net;
using System.Security.Cryptography;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public record SanPhamInput(string LoaiSanPham, string MoTa);

public class NopBaoCaoTongKetRequest
{
    public int IdDeTai { get; set; }
    public int SoTrang { get; set; } = 65;
    public string TepBaoCao { get; set; } = "";
    public string TomTat { get; set; } = "";
    public List<SanPhamInput> SanPhams { get; set; } = new();
}

public class TaoTieuBanRequest
{
    public string MaTieuBan { get; set; } = "";
    public int SoTieuBan { get; set; }
    public string LinhVuc { get; set; } = "";
    public DateTime ThoiGian { get; set; } = DateTime.Today.AddDays(14);
    public string DiaDiem { get; set; } = "";
    public string? SoQD { get; set; }
    public List<ThanhVienTieuBanInput> ThanhViens { get; set; } = new();
    public List<int> DanhSachIdDeTai { get; set; } = new();
}

public record ThanhVienTieuBanInput(string MaCanBo, string ChucDanh);

public class LuuDiemNghiemThuRequest
{
    public string HanhDong { get; set; } = "nhap"; // nhap | in | chot
    public string? KetLuan { get; set; }
    public bool DeNghiKhen { get; set; }
    public string? TepBanKy { get; set; }
    public List<DiemThanhVienInput> DanhSachDiem { get; set; } = new();
}

[ApiController]
[Route("api/m3")]
[Authorize]
public class M3_NghiemThuController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly RuleEngineService _rules;
    private readonly ControlServices _control;

    public M3_NghiemThuController(DbHelper db, RuleEngineService rules, ControlServices control)
    {
        _db = db;
        _rules = rules;
        _control = control;
    }

    // =========================================================================
    // A. BÁO CÁO TỔNG KẾT, MÃ BĂM SHA-256 & PHÂN QUYỀN MỨC ĐỘ MẬT (MỤC 4.2.3 & 4.4.1)
    // =========================================================================
    [HttpGet("reports")]
    public async Task<IActionResult> GetFinalReports([FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        var reports = (await conn.QueryAsync<dynamic>(@"
            SELECT bc.*, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi, dv.TenDonVi, dt.MucDoMat
            FROM BaoCaoTongKet bc
            JOIN DeTai dt ON dt.IdDeTai = bc.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE dt.MaNamHoc = @MaNamHoc
            ORDER BY bc.NgayNop DESC",
            new { MaNamHoc = maNamHoc }
        )).ToList();

        var products = (await conn.QueryAsync<dynamic>("SELECT * FROM SanPham ORDER BY SoBaoCao, STT")).ToList();

        return Ok(reports.Select(r => new
        {
            BaoCao = r,
            SanPhams = products.Where(p => (string)p.SoBaoCao == (string)r.SoBaoCao).ToList()
        }));
    }

    [HttpPost("reports")]
    [Authorize(Roles = "HV,QL")]
    public async Task<IActionResult> SubmitFinalReport([FromBody] NopBaoCaoTongKetRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM DeTai WHERE IdDeTai = @Id", new { Id = req.IdDeTai });
        if (dt == null) return NotFound(new { message = "Không tìm thấy đề tài." });

        var (locked, lockMsg) = await _control.KiemTraMocChotAsync((string)dt.MaNamHoc, "CHOT_NGHIEM_THU");
        if (locked) return StatusCode(423, new { message = lockMsg });

        // Tính mã kiểm tra toàn vẹn SHA-256 (MaKiemTra - mục 4.4.1)
        string rawForHash = $"{req.IdDeTai}|{req.TepBaoCao}|{req.SoTrang}|{req.TomTat}";
        string sha256Hex = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawForHash))).ToLowerInvariant();

        var existing = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT SoBaoCao FROM BaoCaoTongKet WHERE IdDeTai = @Id",
            new { Id = req.IdDeTai }
        );

        string soBaoCao;
        if (existing == null)
        {
            soBaoCao = $"BC-{((string)dt.MaNamHoc).Substring(2, 2)}-{req.IdDeTai}";
            await conn.ExecuteAsync(@"
                INSERT INTO BaoCaoTongKet (
                    SoBaoCao, NgayNop, SoTrang, TepBaoCao, TomTat, IdDeTai, MaKiemTra, DaXacNhanCBHD, NguoiTao, NgayTao
                ) VALUES (
                    @SoBaoCao, CAST(SYSDATETIME() AS DATE), @SoTrang, @TepBaoCao, @TomTat, @IdDeTai, @MaKiemTra, 0, @NguoiTao, SYSDATETIME()
                );",
                new
                {
                    SoBaoCao = soBaoCao,
                    req.SoTrang,
                    TepBaoCao = string.IsNullOrWhiteSpace(req.TepBaoCao) ? $"reports/detai_{req.IdDeTai}.pdf" : req.TepBaoCao,
                    req.TomTat,
                    req.IdDeTai,
                    MaKiemTra = sha256Hex,
                    NguoiTao = user.MaTaiKhoan
                }
            );
        }
        else
        {
            soBaoCao = (string)existing.SoBaoCao;
            await conn.ExecuteAsync(@"
                UPDATE BaoCaoTongKet
                SET NgayNop = CAST(SYSDATETIME() AS DATE), SoTrang = @SoTrang, TepBaoCao = @TepBaoCao,
                    TomTat = @TomTat, MaKiemTra = @MaKiemTra, NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
                WHERE SoBaoCao = @SoBaoCao;",
                new
                {
                    SoBaoCao = soBaoCao,
                    req.SoTrang,
                    TepBaoCao = string.IsNullOrWhiteSpace(req.TepBaoCao) ? $"reports/detai_{req.IdDeTai}.pdf" : req.TepBaoCao,
                    req.TomTat,
                    MaKiemTra = sha256Hex,
                    NguoiSua = user.MaTaiKhoan
                }
            );
            await conn.ExecuteAsync("DELETE FROM SanPham WHERE SoBaoCao = @So", new { So = soBaoCao });
        }

        int stt = 1;
        foreach (var sp in req.SanPhams)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO SanPham (SoBaoCao, STT, LoaiSanPham, MoTa, NguoiTao, NgayTao)
                VALUES (@SoBaoCao, @STT, @LoaiSanPham, @MoTa, @NguoiTao, SYSDATETIME());",
                new { SoBaoCao = soBaoCao, STT = stt++, sp.LoaiSanPham, sp.MoTa, NguoiTao = user.MaTaiKhoan }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "SUBMIT_FINAL_REPORT", "BaoCaoTongKet", soBaoCao, null, new { req.IdDeTai, MaKiemTra = sha256Hex });
        return Ok(new { SoBaoCao = soBaoCao, MaKiemTra = sha256Hex, message = $"Đã lưu báo cáo tổng kết {soBaoCao} kèm mã kiểm tra SHA-256." });
    }

    [HttpPost("reports/{soBaoCao}/confirm")]
    [Authorize(Roles = "CB,QL")]
    public async Task<IActionResult> ConfirmFinalReport(string soBaoCao)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE BaoCaoTongKet
            SET DaXacNhanCBHD = 1, NgayXacNhanCBHD = SYSDATETIME(), NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
            WHERE SoBaoCao = @So",
            new { NguoiSua = user.MaTaiKhoan, So = soBaoCao }
        );
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "CONFIRM_REPORT_CBHD", "BaoCaoTongKet", soBaoCao, null, new { DaXacNhanCBHD = true });
        return Ok(new { message = $"Cán bộ hướng dẫn đã xác nhận báo cáo tổng kết {soBaoCao}." });
    }

    // Kiểm tra quyền mức độ mật trước khi cho phép mở tệp toàn văn (mục 4.2.3 & 4.4.1)
    [HttpGet("reports/{soBaoCao}/open-fulltext")]
    public async Task<IActionResult> OpenFullTextReport(string soBaoCao)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var bc = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT bc.*, dt.MaDeTai, dt.TenDeTai, dt.MucDoMat
            FROM BaoCaoTongKet bc JOIN DeTai dt ON dt.IdDeTai = bc.IdDeTai
            WHERE bc.SoBaoCao = @So",
            new { So = soBaoCao }
        );
        if (bc == null) return NotFound(new { message = "Không tìm thấy báo cáo." });

        bool allowed = await _control.CoQuyenXemToanVanDeTaiAsync(user, (int)bc.IdDeTai);
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, allowed ? "DOWNLOAD_FULLTEXT" : "DENIED_FULLTEXT", "BaoCaoTongKet", soBaoCao, null, new { bc.MucDoMat, Allowed = allowed });

        if (!allowed)
        {
            return StatusCode(403, new { message = $"Đề tài có mức độ mật '{bc.MucDoMat}'. Tài khoản hiện tại không có thẩm quyền xem tệp toàn văn (thao tác đã được ghi nhận vào Nhật ký)." });
        }

        return Ok(new
        {
            bc.SoBaoCao,
            bc.TepBaoCao,
            bc.MaKiemTra,
            bc.TomTat,
            bc.MucDoMat,
            message = $"Đã xác thực quyền truy cập tệp toàn văn ({bc.TepBaoCao}) — Mã SHA-256: {bc.MaKiemTra}"
        });
    }

    // =========================================================================
    // B. THÀNH LẬP TIỂU BAN NGHIỆM THU (KIỂM TRA ĐỦ 5 THÀNH VIÊN)
    // =========================================================================
    [HttpGet("councils")]
    public async Task<IActionResult> GetCouncils()
    {
        using var conn = _db.CreateConnection();
        var councils = (await conn.QueryAsync<dynamic>("SELECT * FROM TieuBan ORDER BY SoTieuBan")).ToList();
        var members = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.*, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi, cb.MaDonVi
            FROM ThanhVienTieuBan tv JOIN CanBo cb ON cb.MaCanBo = tv.MaCanBo")).ToList();
        var topics = (await conn.QueryAsync<dynamic>(
            "SELECT IdDeTai, MaDeTai, TenDeTai, MaDonVi, MaTieuBan, TrangThai FROM DeTai WHERE SoQDPheDuyet IS NOT NULL")).ToList();

        return Ok(new
        {
            TieuBans = councils.Select(tb => new
            {
                TieuBan = tb,
                ThanhViens = members.Where(m => (string)m.MaTieuBan == (string)tb.MaTieuBan).ToList(),
                DeTais = topics.Where(t => (string?)t.MaTieuBan == (string)tb.MaTieuBan).ToList()
            }),
            DeTaiChuaPhanTieuBan = topics.Where(t => t.MaTieuBan == null).ToList()
        });
    }

    [HttpPost("councils")]
    [Authorize(Roles = "TK,QL")]
    public async Task<IActionResult> SaveCouncil([FromBody] TaoTieuBanRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (req.ThanhViens.Count != 5)
        {
            return BadRequest(new { message = $"Mỗi tiểu ban nghiệm thu phải có đúng 5 thành viên (Trưởng, Phó, Thư ký và 2 Ủy viên); hiện có {req.ThanhViens.Count}." });
        }

        using var conn = _db.CreateConnection();
        if (!string.IsNullOrWhiteSpace(req.SoQD))
        {
            int hasQd = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM QDThanhLapTieuBan WHERE SoQD = @So", new { So = req.SoQD.Trim() });
            if (hasQd == 0)
            {
                await conn.ExecuteAsync(@"
                    INSERT INTO QDThanhLapTieuBan (SoQD, NgayKy, NguoiKy, NguoiTao, NgayTao)
                    VALUES (@SoQD, CAST(SYSDATETIME() AS DATE), N'Thiếu tướng Phan Văn Hùng', @NguoiTao, SYSDATETIME());",
                    new { SoQD = req.SoQD.Trim(), NguoiTao = user.MaTaiKhoan }
                );
            }
        }

        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM TieuBan WHERE MaTieuBan = @Ma", new { Ma = req.MaTieuBan });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO TieuBan (MaTieuBan, SoTieuBan, LinhVuc, ThoiGian, DiaDiem, SoQD, NguoiTao, NgayTao)
                VALUES (@MaTieuBan, @SoTieuBan, @LinhVuc, @ThoiGian, @DiaDiem, @SoQD, @NguoiTao, SYSDATETIME());",
                new { req.MaTieuBan, req.SoTieuBan, req.LinhVuc, req.ThoiGian, req.DiaDiem, req.SoQD, NguoiTao = user.MaTaiKhoan }
            );
        }
        else
        {
            await conn.ExecuteAsync(@"
                UPDATE TieuBan SET SoTieuBan = @SoTieuBan, LinhVuc = @LinhVuc, ThoiGian = @ThoiGian, DiaDiem = @DiaDiem, SoQD = @SoQD
                WHERE MaTieuBan = @MaTieuBan;",
                new { req.MaTieuBan, req.SoTieuBan, req.LinhVuc, req.ThoiGian, req.DiaDiem, req.SoQD }
            );
            await conn.ExecuteAsync("DELETE FROM ThanhVienTieuBan WHERE MaTieuBan = @Ma", new { Ma = req.MaTieuBan });
        }

        foreach (var tv in req.ThanhViens)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO ThanhVienTieuBan (MaTieuBan, MaCanBo, ChucDanh, NguoiTao, NgayTao)
                VALUES (@MaTieuBan, @MaCanBo, @ChucDanh, @NguoiTao, SYSDATETIME());",
                new { req.MaTieuBan, tv.MaCanBo, tv.ChucDanh, NguoiTao = user.MaTaiKhoan }
            );
        }

        foreach (int idDt in req.DanhSachIdDeTai)
        {
            await conn.ExecuteAsync("UPDATE DeTai SET MaTieuBan = @Ma WHERE IdDeTai = @Id", new { Ma = req.MaTieuBan, Id = idDt });
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "SAVE_COUNCIL", "TieuBan", req.MaTieuBan, null, req);
        return Ok(new { message = $"Đã lưu Tiểu ban {req.MaTieuBan} (5 thành viên, {req.DanhSachIdDeTai.Count} đề tài)." });
    }

    // =========================================================================
    // C. MÀN HÌNH NHẬP ĐIỂM NGHIỆM THU & LẬP BIÊN BẢN (KHỚP 100% HÌNH 4.4)
    // =========================================================================
    [HttpGet("scoring-topics")]
    [Authorize(Roles = "TB,QL")]
    public async Task<IActionResult> GetScoringTopics([FromQuery] string maNamHoc = "2025-2026")
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var list = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi, dv.TenDonVi, dt.MaTieuBan,
                   tb.SoTieuBan, tb.LinhVuc AS LinhVucTieuBan, tb.DiaDiem,
                   bb.SoBienBan, ISNULL(bb.TrangThai, N'Nháp') AS TrangThaiBienBan,
                   bb.DiemTrungBinh, bb.XepLoai
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            JOIN TieuBan tb ON tb.MaTieuBan = dt.MaTieuBan
            LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            WHERE dt.MaNamHoc = @MaNamHoc
            ORDER BY CASE WHEN ISNULL(bb.TrangThai, N'Nháp') = N'Nháp' THEN 0 ELSE 1 END, dt.MaDeTai",
            new { MaNamHoc = maNamHoc }
        )).ToList();

        if (user.MaVaiTro == "TB" && !string.IsNullOrEmpty(user.MaCanBo))
        {
            var myCouncils = (await conn.QueryAsync<string>(
                "SELECT MaTieuBan FROM ThanhVienTieuBan WHERE MaCanBo = @Cb",
                new { Cb = user.MaCanBo }
            )).ToHashSet();
            list = list.Where(x => myCouncils.Contains((string)x.MaTieuBan)).ToList();
        }

        var tieuChis = await conn.QueryAsync<dynamic>("SELECT * FROM TieuChiDanhGia ORDER BY MaTieuChi");
        return Ok(new { DanhSachDeTai = list, TieuChiDanhGia = tieuChis });
    }

    [HttpGet("scoring/{idDeTai:int}")]
    public async Task<IActionResult> GetScoringDetail(int idDeTai)
    {
        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT dt.*, dv.TenDonVi, tb.SoTieuBan, tb.LinhVuc AS LinhVucTieuBan, tb.ThoiGian, tb.DiaDiem,
                   (SELECT STRING_AGG(hv.HoTen + N' (' + tv.VaiTro + N')', N', ')
                    FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai) AS NhomHocVien
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN TieuBan tb ON tb.MaTieuBan = dt.MaTieuBan
            WHERE dt.IdDeTai = @Id",
            new { Id = idDeTai }
        );
        if (dt == null) return NotFound(new { message = "Không tìm thấy đề tài." });

        var tieuChis = (await conn.QueryAsync<dynamic>("SELECT * FROM TieuChiDanhGia ORDER BY MaTieuChi")).ToList();

        var thanhVienTb = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.MaCanBo, tv.ChucDanh, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi
            FROM ThanhVienTieuBan tv
            JOIN CanBo cb ON cb.MaCanBo = tv.MaCanBo
            WHERE tv.MaTieuBan = @MaTb
            ORDER BY CASE tv.ChucDanh
                WHEN N'Trưởng tiểu ban' THEN 1
                WHEN N'Phó tiểu ban' THEN 2
                WHEN N'Thư ký' THEN 3
                ELSE 4 END, tv.MaCanBo",
            new { MaTb = (string?)dt.MaTieuBan ?? "" }
        )).ToList();

        var bienBan = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT * FROM BienBanNghiemThu WHERE IdDeTai = @Id",
            new { Id = idDeTai }
        );

        var diemList = new List<dynamic>();
        if (bienBan != null)
        {
            diemList = (await conn.QueryAsync<dynamic>(
                "SELECT MaCanBo, MaTieuChi, Diem FROM PhieuDanhGia WHERE SoBienBan = @So",
                new { So = (string)bienBan.SoBienBan }
            )).ToList();
        }

        return Ok(new
        {
            DeTai = dt,
            TieuChi = tieuChis,
            ThanhVienTieuBan = thanhVienTb,
            BienBan = bienBan,
            PhieuDanhGia = diemList
        });
    }

    // Lưu nháp / Lưu & In / Chốt biên bản nghiệm thu (Hình 4.4)
    [HttpPost("scoring/{idDeTai:int}/save")]
    public async Task<IActionResult> SaveScoring(int idDeTai, [FromBody] LuuDiemNghiemThuRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "TB" && user.MaVaiTro != "QL")
        {
            return StatusCode(403, new { message = "Chỉ Thư ký tiểu ban hoặc Ban QLKHQS mới có thẩm quyền nhập điểm và lập biên bản." });
        }

        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM DeTai WHERE IdDeTai = @Id", new { Id = idDeTai });
        if (dt == null) return NotFound(new { message = "Không tìm thấy đề tài." });

        string maNamHoc = (string)dt.MaNamHoc;
        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(maNamHoc, "CHOT_NGHIEM_THU");
        if (locked) return StatusCode(423, new { message = lockMsg });

        var bienBan = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT * FROM BienBanNghiemThu WHERE IdDeTai = @Id",
            new { Id = idDeTai }
        );

        // Nếu biên bản đã chốt -> chặn sửa trực tiếp (mục 4.2.3 & Hình 4.4: "Sau khi chốt, lưới chỉ còn xem")
        if (bienBan != null && (string)bienBan.TrangThai == "Đã chốt")
        {
            return StatusCode(423, new { message = $"Biên bản {bienBan.SoBienBan} đã chốt. Dữ liệu điểm bị khóa để đảm bảo tính toàn vẹn; muốn sửa phải do Ban QLKHQS mở khóa có lý do." });
        }

        int soTvTieuBan = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM ThanhVienTieuBan WHERE MaTieuBan = @MaTb",
            new { MaTb = (string?)dt.MaTieuBan ?? "" }
        );

        var ketQuaTinh = await _rules.TinhVaKiemTraDiemNghiemThuAsync(req.DanhSachDiem, Math.Max(3, soTvTieuBan));

        // Nếu nhấn Chốt biên bản: không được có bất kỳ ô điểm vượt trần nào và phải đủ thành viên có mặt (Hình 4.4)
        if (req.HanhDong == "chot")
        {
            if (!ketQuaTinh.HopLe)
            {
                return BadRequest(new
                {
                    message = "Chưa thể chốt biên bản do có ô điểm vượt mức tối đa của tiêu chí!",
                    calculation = ketQuaTinh
                });
            }
            if (ketQuaTinh.SoThanhVienDaNhap < Math.Max(3, soTvTieuBan))
            {
                return BadRequest(new
                {
                    message = $"Chưa nhập đủ điểm của các thành viên tiểu ban có mặt ({ketQuaTinh.SoThanhVienDaNhap}/{soTvTieuBan} thành viên) — không cho phép chốt biên bản.",
                    calculation = ketQuaTinh
                });
            }
        }
        else if (!ketQuaTinh.HopLe)
        {
            return BadRequest(new
            {
                message = "Có ô điểm không hợp lệ (âm hoặc vượt mức tối đa tiêu chí), vui lòng sửa lại ô màu đỏ.",
                calculation = ketQuaTinh
            });
        }

        string trangThaiMoi = req.HanhDong switch
        {
            "chot" => "Đã chốt",
            "in" => "Đã in",
            _ => "Nháp"
        };

        string soBienBan;
        if (bienBan == null)
        {
            soBienBan = $"BB-{maNamHoc.Substring(2, 2)}-{idDeTai}";
            await conn.ExecuteAsync(@"
                INSERT INTO BienBanNghiemThu (
                    SoBienBan, NgayHop, KetLuan, DeNghiKhen, IdDeTai,
                    DiemTrungBinh, XepLoai, TrangThai, TepBanKy, NguoiTao, NgayTao
                ) VALUES (
                    @SoBienBan, CAST(SYSDATETIME() AS DATE), @KetLuan, @DeNghiKhen, @IdDeTai,
                    @DiemTB, @XepLoai, @TrangThai, @TepBanKy, @NguoiTao, SYSDATETIME()
                );",
                new
                {
                    SoBienBan = soBienBan,
                    req.KetLuan,
                    req.DeNghiKhen,
                    IdDeTai = idDeTai,
                    DiemTB = ketQuaTinh.DiemTrungBinh,
                    XepLoai = ketQuaTinh.XepLoai,
                    TrangThai = trangThaiMoi,
                    req.TepBanKy,
                    NguoiTao = user.MaTaiKhoan
                }
            );
        }
        else
        {
            soBienBan = (string)bienBan.SoBienBan;
            await conn.ExecuteAsync(@"
                UPDATE BienBanNghiemThu
                SET KetLuan = @KetLuan,
                    DeNghiKhen = @DeNghiKhen,
                    DiemTrungBinh = @DiemTB,
                    XepLoai = @XepLoai,
                    TrangThai = @TrangThai,
                    TepBanKy = ISNULL(@TepBanKy, TepBanKy),
                    NguoiSua = @NguoiSua,
                    ThoiGianSua = SYSDATETIME()
                WHERE SoBienBan = @SoBienBan;",
                new
                {
                    SoBienBan = soBienBan,
                    req.KetLuan,
                    req.DeNghiKhen,
                    DiemTB = ketQuaTinh.DiemTrungBinh,
                    XepLoai = ketQuaTinh.XepLoai,
                    TrangThai = trangThaiMoi,
                    req.TepBanKy,
                    NguoiSua = user.MaTaiKhoan
                }
            );
            await conn.ExecuteAsync("DELETE FROM PhieuDanhGia WHERE SoBienBan = @So", new { So = soBienBan });
        }

        foreach (var d in req.DanhSachDiem)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO PhieuDanhGia (SoBienBan, MaCanBo, MaTieuChi, Diem, NguoiTao, NgayTao)
                VALUES (@SoBienBan, @MaCanBo, @MaTieuChi, @Diem, @NguoiTao, SYSDATETIME());",
                new { SoBienBan = soBienBan, d.MaCanBo, d.MaTieuChi, d.Diem, NguoiTao = user.MaTaiKhoan }
            );
        }

        if (trangThaiMoi == "Đã chốt")
        {
            await conn.ExecuteAsync(
                "UPDATE DeTai SET TrangThai = N'Đã nghiệm thu', NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME() WHERE IdDeTai = @Id",
                new { NguoiSua = user.MaTaiKhoan, Id = idDeTai }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, $"SCORING_{req.HanhDong.ToUpperInvariant()}", "BienBanNghiemThu", soBienBan, bienBan, new { TrangThai = trangThaiMoi, ketQuaTinh.DiemTrungBinh, ketQuaTinh.XepLoai });

        return Ok(new
        {
            SoBienBan = soBienBan,
            TrangThai = trangThaiMoi,
            Calculation = ketQuaTinh,
            message = trangThaiMoi == "Đã chốt"
                ? $"Đã CHỐT biên bản nghiệm thu {soBienBan}: Điểm TB = {ketQuaTinh.DiemTrungBinh:0.00} ({ketQuaTinh.XepLoai}). Lưới điểm đã chuyển sang chế độ chỉ đọc."
                : $"Đã lưu biên bản {soBienBan} (trạng thái: {trangThaiMoi}, Điểm TB tạm tính: {ketQuaTinh.DiemTrungBinh:0.00} – {ketQuaTinh.XepLoai})."
        });
    }

    // Cho phép Ban QLKHQS mở khóa riêng 1 biên bản đã chốt kèm lý do (mục 4.2.3)
    [HttpPost("scoring/{idDeTai:int}/unlock")]
    public async Task<IActionResult> UnlockBienBan(int idDeTai, [FromQuery] string lyDo)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return StatusCode(403, new { message = "Chỉ Ban Quản lý KHQS mới có thẩm quyền duyệt mở khóa biên bản đã chốt." });
        if (string.IsNullOrWhiteSpace(lyDo)) return BadRequest(new { message = "Bắt buộc phải nhập lý do mở khóa biên bản." });

        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE BienBanNghiemThu SET TrangThai = N'Nháp', NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME() WHERE IdDeTai = @Id",
            new { NguoiSua = user.MaTaiKhoan, Id = idDeTai }
        );
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UNLOCK_BIENBAN", "BienBanNghiemThu", idDeTai.ToString(), new { TrangThai = "Đã chốt" }, new { TrangThai = "Nháp", LyDo = lyDo });
        return Ok(new { message = $"Đã mở khóa biên bản đề tài #{idDeTai} và lưu vết lý do vào Nhật ký." });
    }

    // Xuất Phiếu Tóm tắt báo cáo đề tài chuẩn BM16b.KHQS.04
    [HttpGet("reports/{soBaoCao}/export-summary")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportReportSummarySheet(string soBaoCao)
    {
        soBaoCao = Uri.UnescapeDataString(soBaoCao);
        using var conn = _db.CreateConnection();
        var bc = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT bc.*, dt.MaDeTai, dt.TenDeTai, dt.MaNamHoc, dt.MaDonVi, dv.TenDonVi
            FROM BaoCaoTongKet bc
            JOIN DeTai dt ON dt.IdDeTai = bc.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE bc.SoBaoCao = @So",
            new { So = soBaoCao }
        );
        if (bc == null) return NotFound("Không tìm thấy báo cáo tổng kết.");

        int idDeTai = (int)bc.IdDeTai;
        var hvs = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.VaiTro, hv.HoTen, v.TenLop, v.TenDaiDoi, v.TenTieuDoan
            FROM ThanhVienDeTai tv
            JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
            WHERE tv.IdDeTai = @Id
            ORDER BY CASE WHEN tv.VaiTro = N'Chủ trì' THEN 0 ELSE 1 END, tv.MaHocVien",
            new { Id = idDeTai }
        )).ToList();

        var cbs = (await conn.QueryAsync<dynamic>(@"
            SELECT hd.LoaiHuongDan, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi, bm.TenDonVi AS TenDonViCB
            FROM HuongDanDeTai hd
            JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo
            LEFT JOIN DonVi bm ON bm.MaDonVi = cb.MaDonVi
            WHERE hd.IdDeTai = @Id
            ORDER BY CASE WHEN hd.LoaiHuongDan = N'Chính' THEN 0 ELSE 1 END, cb.MaCanBo",
            new { Id = idDeTai }
        )).ToList();

        DateTime ngayNop = (DateTime)bc.NgayNop;
        var chuTri = hvs.FirstOrDefault();

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildTwoColumnFormHeaderHtml(
            "BỘ QUỐC PHÒNG",
            "HỌC VIỆN KỸ THUẬT QUÂN SỰ",
            "<div>TÓM TẮT BÁO CÁO</div><div>ĐỀ TÀI NCKH CỦA HỌC VIÊN, SINH VIÊN</div>",
            rightFontPt: 13));

        sb.AppendLine($"<p class='doc-p no-indent'><b>1. Tên đề tài:</b> {DocumentExportHelper.H(bc.TenDeTai)} (Mã số: <b>{DocumentExportHelper.H(bc.MaDeTai)}</b>)</p>");
        sb.AppendLine("<p class='doc-p no-indent'><b>2. Danh sách học viên, sinh viên thực hiện và cán bộ hướng dẫn:</b></p>");

        sb.AppendLine(@"<table class='grid fs-13'>
            <thead>
                <tr>
                    <th style='width:8%;'>TT</th>
                    <th style='width:52%;'>Họ và tên</th>
                    <th style='width:40%;'>Đơn vị</th>
                </tr>
            </thead>
            <tbody>
                <tr><td class='ta-c fw-b'>A</td><td class='fw-b'>Học viên thực hiện</td><td>&nbsp;</td></tr>");

        int hvRows = Math.Max(5, hvs.Count);
        for (int i = 0; i < hvRows; i++)
        {
            if (i < hvs.Count)
            {
                var h = hvs[i];
                string roleNote = (string)h.VaiTro == "Chủ trì" ? " - CT" : "";
                string unit = string.Join(", ", new[] { (string?)h.TenLop, (string?)h.TenDaiDoi, (string?)h.TenTieuDoan }.Where(x => !string.IsNullOrWhiteSpace(x)));
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>{DocumentExportHelper.H($"{h.HoTen}{roleNote}")}</td><td>{DocumentExportHelper.H(unit)}</td></tr>");
            }
            else
            {
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>&nbsp;</td><td>&nbsp;</td></tr>");
            }
        }

        sb.AppendLine("<tr><td class='ta-c fw-b'>B</td><td class='fw-b'>Giáo viên hướng dẫn</td><td>&nbsp;</td></tr>");
        int cbRows = Math.Max(2, cbs.Count);
        for (int i = 0; i < cbRows; i++)
        {
            if (i < cbs.Count)
            {
                var c = cbs[i];
                string prefix = string.Join(" ", new[] { (string?)c.CapBac, (string?)c.HocHam, (string?)c.HocVi }.Where(x => !string.IsNullOrWhiteSpace(x)));
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>{DocumentExportHelper.H($"{prefix} {c.HoTen}".Trim())}</td><td>{DocumentExportHelper.H(c.TenDonViCB ?? bc.TenDonVi)}</td></tr>");
            }
            else
            {
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>&nbsp;</td><td>&nbsp;</td></tr>");
            }
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<p class='doc-p no-indent'><b>3. Tóm tắt đề tài:</b></p>");
        sb.AppendLine($"<p class='doc-p'>{DocumentExportHelper.H(bc.TomTat)}</p>");

        sb.AppendLine($"<div class='ta-r fs-13 fs-i' style='margin-top:12pt;'>{DocumentExportHelper.FormatDateLine(ngayNop, includeLocation: false)}</div>");
        sb.AppendLine($@"<table class='sig-table' style='margin-top:4pt;'>
            <tr>
                <td style='width:50%;text-align:center;' class='fs-13 fw-b'>
                    <div>XÁC NHẬN CỦA</div>
                    <div>CÁN BỘ HƯỚNG DẪN</div>
                    <div class='sig-space'></div>
                    <div>{DocumentExportHelper.H(cbs.FirstOrDefault()?.HoTen ?? "")}</div>
                </td>
                <td style='width:50%;text-align:center;' class='fs-13 fw-b'>
                    <div>HỌC VIÊN CHỦ TRÌ</div>
                    <div style='height:17pt;'></div>
                    <div class='sig-space'></div>
                    <div>{DocumentExportHelper.H(chuTri?.HoTen ?? "")}</div>
                </td>
            </tr>
        </table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Tóm tắt báo cáo đề tài {soBaoCao}",
            $"BM16b-Tom-tat-{soBaoCao}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "1.6cm 1.5cm 1.6cm 2.5cm");
        return Content(html, "text/html; charset=utf-8");
    }

    // Xuất Quyết định thành lập Tiểu ban nghiệm thu chuẩn mẫu 1782/QĐ-HV
    [HttpGet("councils/export-decision")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportCouncilDecision([FromQuery] string? soQD = null, [FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        dynamic? qd = string.IsNullOrWhiteSpace(soQD)
            ? await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT TOP 1 * FROM QDThanhLapTieuBan ORDER BY NgayKy DESC")
            : await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM QDThanhLapTieuBan WHERE SoQD = @So", new { So = Uri.UnescapeDataString(soQD) });
        if (qd == null) return NotFound("Chưa có quyết định thành lập tiểu ban.");

        string targetQd = (string)qd.SoQD;
        DateTime ngayKy = (DateTime)qd.NgayKy;

        var councils = (await conn.QueryAsync<dynamic>(
            "SELECT * FROM TieuBan WHERE SoQD = @So ORDER BY SoTieuBan",
            new { So = targetQd }
        )).ToList();

        var councilMembers = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.MaTieuBan, tv.ChucDanh, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi, cb.MaDonVi
            FROM ThanhVienTieuBan tv
            JOIN CanBo cb ON cb.MaCanBo = tv.MaCanBo
            ORDER BY CASE tv.ChucDanh
                WHEN N'Trưởng tiểu ban' THEN 1
                WHEN N'Phó tiểu ban' THEN 2
                WHEN N'Thư ký' THEN 3
                ELSE 4 END, tv.MaCanBo")).ToList();

        var topics = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi, dv.TenDonVi, dt.MaTieuBan,
                   (SELECT STRING_AGG(hv.HoTen + CASE WHEN tv.VaiTro = N'Chủ trì' THEN N' - CT' ELSE N'' END, N'; ')
                    FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai) AS NhomHV,
                   (SELECT STRING_AGG(cb.HoTen, N'; ')
                    FROM HuongDanDeTai hd JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo WHERE hd.IdDeTai = dt.IdDeTai) AS NhomCB
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE dt.MaTieuBan IS NOT NULL
            ORDER BY dt.MaDeTai")).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("BỘ QUỐC PHÒNG", "HỌC VIỆN KỸ THUẬT QUÂN SỰ", targetQd, ngayKy));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "QUYẾT ĐỊNH",
            "Thành lập tiểu ban KH&CN nghiệm thu, đánh giá kết quả",
            $"đề tài NCKH của học viên thực hiện trong năm học {maNamHoc}"));
        sb.AppendLine("<div class='doc-authority-center'>GIÁM ĐỐC HỌC VIỆN KỸ THUẬT QUÂN SỰ</div>");
        sb.AppendLine("<p class='doc-p italic'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về hoạt động nghiên cứu khoa học của học viên, sinh viên;</p>");
        sb.AppendLine("<p class='doc-p italic'>Theo đề nghị của đồng chí Trưởng phòng Khoa học quân sự.</p>");
        sb.AppendLine("<div class='doc-authority-center'>QUYẾT ĐỊNH:</div>");

        int totalTopicsInCouncils = topics.Count(t => councils.Any(c => (string)c.MaTieuBan == (string)t.MaTieuBan));
        sb.AppendLine($"<p class='doc-p'><b>Điều 1.</b> Thành lập <b>{councils.Count:D2}</b> tiểu ban KH&amp;CN nghiệm thu, đánh giá kết quả <b>{totalTopicsInCouncils:D2}</b> đề tài NCKH của học viên năm học {DocumentExportHelper.H(maNamHoc)}.</p>");
        sb.AppendLine("<p class='doc-p center italic'>(Chi tiết tại Phụ lục kèm theo)</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 2.</b> Nhiệm vụ của các tiểu ban KH&amp;CN: Tổ chức họp đánh giá, chấm điểm khách quan theo thang điểm 100 và lập biên bản nghiệm thu theo đúng quy định hiện hành của Học viện.</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 3.</b> Quyết định này có hiệu lực thi hành kể từ ngày ký. Trưởng phòng Khoa học quân sự, Thủ trưởng các đơn vị và các cá nhân có tên tại Điều 1 chịu trách nhiệm thi hành Quyết định này./.</p>");
        sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
            new[]
            {
                "Như Điều 3;",
                "Các khoa, viện, trung tâm;",
                "Các đơn vị quản lý học viên;",
                "Lưu: VT, P6."
            },
            "KT. GIÁM ĐỐC<br/>PHÓ GIÁM ĐỐC",
            (string)qd.NguoiKy));
        sb.AppendLine("</section>");

        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine("<div class='doc-title-block'>");
        sb.AppendLine("<div class='doc-title-main'>Phụ lục</div>");
        sb.AppendLine("<div class='doc-title-sub'>DANH SÁCH TIỂU BAN NGHIỆM THU, ĐÁNH GIÁ KẾT QUẢ ĐỀ TÀI NCKH CỦA HỌC VIÊN</div>");
        sb.AppendLine($"<div class='fs-13 fs-i'>(Kèm theo Quyết định số {DocumentExportHelper.H(targetQd)} ngày {ngayKy:dd/MM/yyyy} của Học viện KTQS)</div>");
        sb.AppendLine("</div>");

        int tbIdx = 1;
        foreach (var tb in councils)
        {
            string maTb = (string)tb.MaTieuBan;
            DateTime tg = (DateTime)tb.ThoiGian;
            var tvs = councilMembers.Where(m => (string)m.MaTieuBan == maTb).ToList();
            var dts = topics.Where(t => (string)t.MaTieuBan == maTb).ToList();

            sb.AppendLine($"<div class='doc-section-heading'>{tbIdx++}. Tiểu ban số {tb.SoTieuBan:D2} – Lĩnh vực: {DocumentExportHelper.H(tb.LinhVuc)}</div>");
            sb.AppendLine($"<p class='doc-p no-indent fs-13'>* Địa điểm: {DocumentExportHelper.H(tb.DiaDiem)} &nbsp;&nbsp;&nbsp;&nbsp; * Thời gian: ngày {tg:dd/MM/yyyy}</p>");
            sb.AppendLine("<p class='doc-p no-indent fs-13'>* Danh sách thành viên Tiểu ban:</p>");
            for (int i = 0; i < tvs.Count; i++)
            {
                var m = tvs[i];
                string prefix = string.Join(", ", new[] { (string?)m.CapBac, (string?)m.HocHam, (string?)m.HocVi }.Where(x => !string.IsNullOrWhiteSpace(x)));
                sb.AppendLine($"<p class='doc-p no-indent fs-13' style='margin-left:0.6cm;'>{i + 1}. {DocumentExportHelper.H($"{prefix} {m.HoTen}".Trim())} – {DocumentExportHelper.H(m.ChucDanh)}</p>");
            }

            sb.AppendLine("<p class='doc-p no-indent fs-13' style='margin-top:4pt;'>* Danh sách đề tài bảo vệ tại Tiểu ban:</p>");
            sb.AppendLine(@"<table class='grid'>
                <thead>
                    <tr>
                        <th style='width:7%;'>TT</th>
                        <th style='width:43%;'>Tên đề tài</th>
                        <th style='width:37%;'>Học viên thực hiện, cán bộ hướng dẫn</th>
                        <th style='width:13%;'>Ghi chú</th>
                    </tr>
                </thead>
                <tbody>");
            int sttDt = 1;
            foreach (var dt in dts)
            {
                sb.AppendLine($@"<tr>
                    <td class='ta-c'>{sttDt++}</td>
                    <td class='ta-j'>{DocumentExportHelper.H(dt.TenDeTai)}</td>
                    <td><b>Học viên thực hiện:</b> {DocumentExportHelper.H(dt.NhomHV)}<br/><b>Cán bộ hướng dẫn:</b> {DocumentExportHelper.H(dt.NhomCB)}</td>
                    <td class='ta-c fw-b'>{DocumentExportHelper.H(dt.MaDeTai)}</td>
                </tr>");
            }
            sb.AppendLine("</tbody></table>");
        }
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Quyết định thành lập Tiểu ban {targetQd}",
            $"QD-Tieu-ban-{targetQd.Replace('/', '-')}",
            sb.ToString(),
            defaultLandscape: false);
        return Content(html, "text/html; charset=utf-8");
    }

    // Xuất Biên bản họp Tiểu ban nghiệm thu chuẩn 100% BM17.KHQS.04 (ma trận 9 cột x 2 dòng tiêu đề, lề 2.54cm)
    [HttpGet("scoring/{idDeTai:int}/export")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportBienBan(int idDeTai)
    {
        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT dt.*, dv.TenDonVi, tb.SoTieuBan, tb.ThoiGian AS ThoiGianTieuBan, tb.DiaDiem, tb.SoQD AS SoQDTieuBan,
                   qdtb.NgayKy AS NgayKyQDTieuBan,
                   bb.SoBienBan, bb.NgayHop, bb.KetLuan, bb.DiemTrungBinh, bb.XepLoai, bb.DeNghiKhen
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN TieuBan tb ON tb.MaTieuBan = dt.MaTieuBan
            LEFT JOIN QDThanhLapTieuBan qdtb ON qdtb.SoQD = tb.SoQD
            LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            WHERE dt.IdDeTai = @Id",
            new { Id = idDeTai }
        );
        if (dt == null || dt.SoBienBan == null) return NotFound("Chưa có biên bản nghiệm thu.");

        var hvs = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.VaiTro, hv.HoTen, v.TenLop, v.TenDaiDoi, v.TenTieuDoan
            FROM ThanhVienDeTai tv
            JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
            WHERE tv.IdDeTai = @Id
            ORDER BY CASE WHEN tv.VaiTro = N'Chủ trì' THEN 0 ELSE 1 END, tv.MaHocVien",
            new { Id = idDeTai }
        )).ToList();

        var tieuChis = (await conn.QueryAsync<dynamic>("SELECT * FROM TieuChiDanhGia ORDER BY MaTieuChi")).ToList();

        var members = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.MaCanBo, tv.ChucDanh, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi
            FROM ThanhVienTieuBan tv
            JOIN CanBo cb ON cb.MaCanBo = tv.MaCanBo
            WHERE tv.MaTieuBan = @MaTb
            ORDER BY CASE tv.ChucDanh
                WHEN N'Trưởng tiểu ban' THEN 1
                WHEN N'Phó tiểu ban' THEN 2
                WHEN N'Thư ký' THEN 3
                ELSE 4 END, tv.MaCanBo",
            new { MaTb = (string?)dt.MaTieuBan ?? "" }
        )).ToList();

        var scores = (await conn.QueryAsync<dynamic>(
            "SELECT MaCanBo, MaTieuChi, Diem FROM PhieuDanhGia WHERE SoBienBan = @So",
            new { So = (string)dt.SoBienBan }
        )).ToList();

        var scoreMap = scores.ToDictionary(x => $"{x.MaCanBo}_{x.MaTieuChi}", x => (decimal)x.Diem);
        int presentCount = members.Count(m => tieuChis.Any(tc => scoreMap.ContainsKey($"{m.MaCanBo}_{tc.MaTieuChi}")));
        int totalCouncil = Math.Max(5, members.Count);
        int absentCount = Math.Max(0, totalCouncil - presentCount);

        decimal computedAvg = dt.DiemTrungBinh != null ? (decimal)dt.DiemTrungBinh : 0m;
        if (dt.DiemTrungBinh == null && presentCount > 0)
        {
            decimal totalScoreAll = scores.Sum(s => (decimal)s.Diem);
            computedAvg = Math.Round(totalScoreAll / presentCount, 2);
        }
        string xepLoai = (string?)dt.XepLoai ?? (computedAvg >= 90 ? "Xuất sắc" : computedAvg >= 80 ? "Giỏi" : computedAvg >= 70 ? "Khá" : computedAvg >= 50 ? "Đạt" : "Không đạt");

        DateTime ngayHop = dt.NgayHop != null ? (DateTime)dt.NgayHop : DateTime.Today;
        string ngayQdTb = dt.NgayKyQDTieuBan != null ? ((DateTime)dt.NgayKyQDTieuBan).ToString("dd/MM/yyyy") : ".../.../20...";
        var truongTb = members.FirstOrDefault(m => (string)m.ChucDanh == "Trưởng tiểu ban");
        var thuKyTb = members.FirstOrDefault(m => (string)m.ChucDanh == "Thư ký");

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml(
            "HỌC VIỆN KỸ THUẬT QUÂN SỰ",
            $"TIỂU BAN SỐ {dt.SoTieuBan:D2}",
            null,
            ngayHop,
            showNumberLine: false));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "BIÊN BẢN",
            $"Họp Tiểu ban nghiệm thu, đánh giá đề tài NCKH",
            $"của học viên, sinh viên năm học {dt.MaNamHoc}",
            withDividerLine: true));

        sb.AppendLine($"<p class='doc-p no-indent'>1. Tên đề tài: <b>{DocumentExportHelper.H(dt.TenDeTai)}</b> (Mã số: <b>{DocumentExportHelper.H(dt.MaDeTai)}</b>)</p>");
        sb.AppendLine("<p class='doc-p no-indent'>2. Học viên (Sinh viên) thực hiện:</p>");
        foreach (var hv in hvs)
        {
            string ct = (string)hv.VaiTro == "Chủ trì" ? " - CT" : "";
            string unit = string.Join(", ", new[] { (string?)hv.TenLop, (string?)hv.TenDaiDoi, (string?)hv.TenTieuDoan }.Where(x => !string.IsNullOrWhiteSpace(x)));
            sb.AppendLine($"<p class='doc-p no-indent' style='margin-left:0.5cm;'>- {DocumentExportHelper.H($"{hv.HoTen}{ct}")} ({DocumentExportHelper.H(unit)})</p>");
        }
        sb.AppendLine($"<p class='doc-p no-indent'>3. Quyết định thành lập Tiểu ban số {DocumentExportHelper.H(dt.SoQDTieuBan ?? "....../QĐ-HV")} ngày {ngayQdTb} của Học viện KTQS</p>");
        sb.AppendLine($"<p class='doc-p no-indent'>4. Thời gian họp Hội đồng: ngày {ngayHop:dd/MM/yyyy}</p>");
        sb.AppendLine($"<p class='doc-p no-indent'>5. Địa điểm: {DocumentExportHelper.H(dt.DiaDiem)}</p>");
        sb.AppendLine($"<p class='doc-p no-indent'>6. Thành viên của Tiểu ban: Tổng số: <b>{totalCouncil}</b> &nbsp;&nbsp;&nbsp; có mặt: <b>{presentCount}</b> &nbsp;&nbsp;&nbsp; vắng mặt: <b>{absentCount}</b></p>");
        sb.AppendLine($"<p class='doc-p no-indent'>7. Điểm trung bình chung: <b>{DocumentExportHelper.FormatVnNumber(computedAvg, 2)}</b> <i>(Tổng điểm/Số thành viên có mặt)</i></p>");

        // Bảng ma trận 9 cột x 2 dòng tiêu đề chuẩn BM17.KHQS.04
        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th rowspan='2' style='width:6%;'>TT</th>
                    <th rowspan='2' style='width:31%;'>Nội dung đánh giá</th>
                    <th colspan='7' style='width:63%;'>Điểm đánh giá</th>
                </tr>
                <tr>
                    <th style='width:9%;'>Mức tối đa</th>
                    <th style='width:9%;padding:4px 3px;'>Thành viên 1</th>
                    <th style='width:9%;padding:4px 3px;'>Thành viên 2</th>
                    <th style='width:9%;padding:4px 3px;'>Thành viên 3</th>
                    <th style='width:9%;padding:4px 3px;'>Thành viên 4</th>
                    <th style='width:9%;padding:4px 3px;'>Thành viên 5</th>
                    <th style='width:9%;'>TBC</th>
                </tr>
            </thead>
            <tbody>");

        var memberTotals = new decimal[5];
        foreach (var tc in tieuChis)
        {
            int maTc = (int)tc.MaTieuChi;
            decimal maxPt = (decimal)tc.DiemToiDa;
            decimal rowSum = 0m;
            int rowCnt = 0;

            sb.AppendLine($"<tr><td class='ta-c'>{maTc}</td><td class='ta-j'>{DocumentExportHelper.H(tc.TenTieuChi)}</td><td class='ta-c fw-b'>{DocumentExportHelper.FormatVnNumber(maxPt, maxPt % 1 == 0 ? 0 : 1)}</td>");
            for (int col = 0; col < 5; col++)
            {
                if (col < members.Count && scoreMap.TryGetValue($"{members[col].MaCanBo}_{maTc}", out decimal val))
                {
                    memberTotals[col] += val;
                    rowSum += val;
                    rowCnt++;
                    sb.AppendLine($"<td class='ta-c'>{DocumentExportHelper.FormatVnNumber(val, 1)}</td>");
                }
                else
                {
                    sb.AppendLine("<td class='ta-c'>&nbsp;</td>");
                }
            }
            string tcAvg = rowCnt > 0 ? DocumentExportHelper.FormatVnNumber(Math.Round(rowSum / rowCnt, 2), 2) : "";
            sb.AppendLine($"<td class='ta-c fw-b'>{tcAvg}</td></tr>");
        }

        sb.AppendLine("<tr class='sum-row'><td class='ta-c'>&nbsp;</td><td>Cộng</td><td class='ta-c'>100</td>");
        for (int col = 0; col < 5; col++)
        {
            string mTot = col < members.Count && memberTotals[col] > 0 ? DocumentExportHelper.FormatVnNumber(memberTotals[col], 1) : "";
            sb.AppendLine($"<td class='ta-c'>{mTot}</td>");
        }
        sb.AppendLine($"<td class='ta-c'>{DocumentExportHelper.FormatVnNumber(computedAvg, 2)}</td></tr>");
        sb.AppendLine("</tbody></table>");

        sb.AppendLine($"<p class='doc-p no-indent'>8. Xếp loại: <b>{DocumentExportHelper.H(xepLoai)}</b></p>");
        string khenText = (bool)dt.DeNghiKhen ? " Đề nghị Học viện xét khen thưởng đề tài." : "";
        sb.AppendLine($"<p class='doc-p no-indent'>9. Kết luận và kiến nghị của Tiểu ban: {DocumentExportHelper.H((string?)dt.KetLuan ?? "")}{khenText}</p>");

        sb.AppendLine($@"<table class='sig-table' style='margin-top:12pt;'>
            <tr>
                <td style='width:46%;text-align:center;'>
                    <div class='sig-authority'>THƯ KÝ</div>
                    <div class='sig-space'></div>
                    <div class='sig-name'>{DocumentExportHelper.H(thuKyTb != null ? $"{thuKyTb.CapBac} {thuKyTb.HoTen}".Trim() : "")}</div>
                </td>
                <td style='width:8%;'>&nbsp;</td>
                <td style='width:46%;text-align:center;'>
                    <div class='sig-authority'>TRƯỞNG TIỂU BAN</div>
                    <div class='sig-space'></div>
                    <div class='sig-name'>{DocumentExportHelper.H(truongTb != null ? $"{truongTb.CapBac} {truongTb.HoTen}".Trim() : "")}</div>
                </td>
            </tr>
            <tr>
                <td colspan='3' style='text-align:center;padding-top:14pt;'>
                    <div class='sig-authority'>XÁC NHẬN CỦA CƠ QUAN QUẢN LÝ<br/>TL. GIÁM ĐỐC<br/>KT. TRƯỞNG PHÒNG KHQS<br/>PHÓ TRƯỞNG PHÒNG</div>
                    <div class='sig-space'></div>
                </td>
            </tr>
        </table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Biên bản nghiệm thu {dt.SoBienBan}",
            $"BM17-Bien-ban-nghiem-thu-{dt.SoBienBan}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "2.54cm 2.54cm 2.54cm 2.54cm");
        return Content(html, "text/html; charset=utf-8");
    }

    // Xuất Phiếu đánh giá của từng thành viên Tiểu ban chuẩn 100% BM18.KHQS.04
    [HttpGet("scoring/{idDeTai:int}/evaluation-sheets")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportMemberEvaluationSheets(int idDeTai)
    {
        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT dt.*, tb.SoTieuBan, bb.SoBienBan, bb.NgayHop
            FROM DeTai dt
            LEFT JOIN TieuBan tb ON tb.MaTieuBan = dt.MaTieuBan
            LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            WHERE dt.IdDeTai = @Id",
            new { Id = idDeTai }
        );
        if (dt == null) return NotFound("Không tìm thấy đề tài.");

        var hvs = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.VaiTro, hv.HoTen, v.TenLop, v.TenDaiDoi, v.TenTieuDoan
            FROM ThanhVienDeTai tv
            JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
            WHERE tv.IdDeTai = @Id
            ORDER BY CASE WHEN tv.VaiTro = N'Chủ trì' THEN 0 ELSE 1 END, tv.MaHocVien",
            new { Id = idDeTai }
        )).ToList();

        var tieuChis = (await conn.QueryAsync<dynamic>("SELECT * FROM TieuChiDanhGia ORDER BY MaTieuChi")).ToList();

        var members = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.MaCanBo, tv.ChucDanh, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi
            FROM ThanhVienTieuBan tv
            JOIN CanBo cb ON cb.MaCanBo = tv.MaCanBo
            WHERE tv.MaTieuBan = @MaTb
            ORDER BY CASE tv.ChucDanh
                WHEN N'Trưởng tiểu ban' THEN 1
                WHEN N'Phó tiểu ban' THEN 2
                WHEN N'Thư ký' THEN 3
                ELSE 4 END, tv.MaCanBo",
            new { MaTb = (string?)dt.MaTieuBan ?? "" }
        )).ToList();

        var scores = dt.SoBienBan != null
            ? (await conn.QueryAsync<dynamic>(
                "SELECT MaCanBo, MaTieuChi, Diem FROM PhieuDanhGia WHERE SoBienBan = @So",
                new { So = (string)dt.SoBienBan })).ToList()
            : new List<dynamic>();

        var scoreMap = scores.ToDictionary(x => $"{x.MaCanBo}_{x.MaTieuChi}", x => (decimal)x.Diem);
        DateTime ngayHop = dt.NgayHop != null ? (DateTime)dt.NgayHop : DateTime.Today;

        var sb = new StringBuilder();
        foreach (var tv in members)
        {
            decimal total = 0m;
            foreach (var tc in tieuChis)
            {
                if (scoreMap.TryGetValue($"{tv.MaCanBo}_{tc.MaTieuChi}", out decimal d)) total += d;
            }
            string xepLoaiTv = total >= 90 ? "Xuất sắc" : total >= 80 ? "Giỏi" : total >= 70 ? "Khá" : total >= 50 ? "Đạt" : (total > 0 ? "Không đạt" : "");
            string prefix = string.Join(", ", new[] { (string?)tv.CapBac, (string?)tv.HocHam, (string?)tv.HocVi }.Where(x => !string.IsNullOrWhiteSpace(x)));

            sb.AppendLine("<section class='doc-section portrait'>");
            sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml(
                "HỌC VIỆN KỸ THUẬT QUÂN SỰ",
                $"TIỂU BAN SỐ {dt.SoTieuBan:D2}",
                null,
                ngayHop,
                showNumberLine: false));
            sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
                "PHIẾU ĐÁNH GIÁ",
                $"Đề tài NCKH của học viên, sinh viên năm học {dt.MaNamHoc}",
                withDividerLine: false));

            sb.AppendLine($"<p class='doc-p no-indent fs-13'>1. Tên đề tài: <b>{DocumentExportHelper.H(dt.TenDeTai)}</b></p>");
            sb.AppendLine("<p class='doc-p no-indent fs-13'>2. Học viên (Sinh viên) thực hiện:</p>");
            foreach (var hv in hvs)
            {
                string ct = (string)hv.VaiTro == "Chủ trì" ? " - CT" : "";
                sb.AppendLine($"<p class='doc-p no-indent fs-13' style='margin-left:0.5cm;'>- {DocumentExportHelper.H($"{hv.HoTen}{ct}")} ({DocumentExportHelper.H(hv.TenLop)})</p>");
            }
            sb.AppendLine($"<p class='doc-p no-indent fs-13'>3. Chuyên gia đánh giá: <b>{DocumentExportHelper.H($"{prefix} {tv.HoTen}".Trim())}</b> ({DocumentExportHelper.H(tv.ChucDanh)})</p>");
            sb.AppendLine("<p class='doc-p no-indent fs-13'>4. Điểm đánh giá:</p>");

            sb.AppendLine(@"<table class='grid'>
                <thead>
                    <tr>
                        <th style='width:8%;'>TT</th>
                        <th style='width:62%;'>Nội dung đánh giá</th>
                        <th style='width:15%;'>Mức tối đa</th>
                        <th style='width:15%;'>Điểm đánh giá</th>
                    </tr>
                </thead>
                <tbody>");
            foreach (var tc in tieuChis)
            {
                decimal maxPt = (decimal)tc.DiemToiDa;
                string diemStr = scoreMap.TryGetValue($"{tv.MaCanBo}_{tc.MaTieuChi}", out decimal val)
                    ? DocumentExportHelper.FormatVnNumber(val, 1)
                    : "";
                sb.AppendLine($@"<tr>
                    <td class='ta-c'>{tc.MaTieuChi}</td>
                    <td class='ta-j'>{DocumentExportHelper.H(tc.TenTieuChi)}</td>
                    <td class='ta-c fw-b'>{DocumentExportHelper.FormatVnNumber(maxPt, maxPt % 1 == 0 ? 0 : 1)}</td>
                    <td class='ta-c'>{diemStr}</td>
                </tr>");
            }
            sb.AppendLine($@"<tr class='sum-row'>
                <td>&nbsp;</td>
                <td>Cộng</td>
                <td class='ta-c'>100</td>
                <td class='ta-c'>{(total > 0 ? DocumentExportHelper.FormatVnNumber(total, 1) : "")}</td>
            </tr>");
            sb.AppendLine("</tbody></table>");

            sb.AppendLine($"<p class='doc-p no-indent fs-13'>5. Xếp loại: <b>{DocumentExportHelper.H(xepLoaiTv)}</b></p>");
            sb.AppendLine("<p class='doc-p no-indent fs-12 fs-i'><u><b>Ghi chú:</b></u> Đề tài được xếp loại ở mức xuất sắc: từ 90 điểm trở lên; mức giỏi: từ 80 điểm đến 89 điểm; mức khá: từ 70 điểm đến 79 điểm; mức đạt: từ 50 điểm đến 69 điểm và không đạt: dưới 50 điểm.</p>");
            sb.AppendLine("<p class='doc-p no-indent fs-13'>6. Nhận xét và kiến nghị: Đề tài hoàn thành nội dung nghiên cứu theo thuyết minh đăng ký.</p>");
            sb.AppendLine($@"<table class='sig-table'>
                <tr>
                    <td style='width:50%;'>&nbsp;</td>
                    <td style='width:50%;text-align:center;'>
                        <div class='sig-authority'>NGƯỜI ĐÁNH GIÁ</div>
                        <div class='sig-space'></div>
                        <div class='sig-name'>{DocumentExportHelper.H($"{tv.CapBac} {tv.HoTen}".Trim())}</div>
                    </td>
                </tr>
            </table>");
            sb.AppendLine("</section>");
        }

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Phiếu đánh giá đề tài {dt.MaDeTai}",
            $"BM18-Phieu-danh-gia-{dt.MaDeTai}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "2cm 1.5cm 2cm 3cm");
        return Content(html, "text/html; charset=utf-8");
    }

    // Xuất Kỷ yếu hội nghị khoa học từ bản tóm tắt (Trang bìa + Nội dung phân nhóm theo Lĩnh vực chuẩn Phụ lục mẫu biểu)
    [HttpGet("proceedings")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportProceedings([FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        var items = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.LinhVuc, dv.TenDonVi, bc.TomTat,
                   (SELECT STRING_AGG(hv.HoTen + N' (' + v.TenLop + N')', N', ')
                    FROM ThanhVienDeTai tv
                    JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien
                    JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
                    WHERE tv.IdDeTai = dt.IdDeTai) AS TacGia,
                   (SELECT STRING_AGG(ISNULL(cb.HocVi + N' ', N'') + cb.HoTen, N', ')
                    FROM HuongDanDeTai hd JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo WHERE hd.IdDeTai = dt.IdDeTai) AS CBHD
            FROM BaoCaoTongKet bc
            JOIN DeTai dt ON dt.IdDeTai = bc.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE dt.MaNamHoc = @MaNamHoc
            ORDER BY dt.LinhVuc, dt.MaDeTai",
            new { MaNamHoc = maNamHoc }
        )).ToList();

        var sb = new StringBuilder();

        // Trang bìa Kỷ yếu chuẩn mẫu Phụ lục
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine($@"<div style='border:3px double #000000;padding:32pt 20pt;min-height:24cm;display:flex;flex-direction:column;justify-content:space-between;text-align:center;'>
            <div>
                <div class='fs-14 fw-b'>HỌC VIỆN KỸ THUẬT QUÂN SỰ</div>
                <div class='fs-13 fw-b' style='margin-top:2pt;'>PHÒNG KHOA HỌC QUÂN SỰ</div>
                <div class='agency-line' style='width:30%;margin-top:4pt;'></div>
            </div>
            <div>
                <div class='fs-18 fw-b' style='letter-spacing:1px;margin-bottom:10pt;'>KỶ YẾU</div>
                <div class='fs-16 fw-b' style='margin-bottom:8pt;'>HỘI NGHỊ &quot;TUỔI TRẺ SÁNG TẠO KHOA HỌC&quot;</div>
                <div class='fs-14 fw-b'>PHIÊN TIỂU BAN – NĂM HỌC {DocumentExportHelper.H(maNamHoc)}</div>
            </div>
            <div class='fs-14 fs-i'>Hà Nội, tháng {DateTime.Today:MM} năm {DateTime.Today:yyyy}</div>
        </div>");
        sb.AppendLine("</section>");

        // Trang nội dung tóm tắt theo từng Lĩnh vực
        sb.AppendLine("<section class='doc-section portrait'>");
        foreach (var grp in items.GroupBy(x => (string)x.LinhVuc))
        {
            sb.AppendLine($"<div class='doc-section-heading' style='text-transform:uppercase;border-bottom:1px solid #000000;padding-bottom:2pt;margin-bottom:8pt;'>LĨNH VỰC: {DocumentExportHelper.H(grp.Key)}</div>");
            foreach (var it in grp)
            {
                sb.AppendLine("<div style='margin-bottom:12pt;page-break-inside:avoid;'>");
                sb.AppendLine($"<p class='doc-p no-indent'><b>Mã đề tài:</b> {DocumentExportHelper.H(it.MaDeTai)} &nbsp;&nbsp;&nbsp;&nbsp; <b>Tên đề tài:</b> <b>{DocumentExportHelper.H(it.TenDeTai)}</b></p>");
                sb.AppendLine($"<p class='doc-p no-indent'><b>Nhóm thực hiện:</b> {DocumentExportHelper.H(it.TacGia)}</p>");
                sb.AppendLine($"<p class='doc-p no-indent'><b>Cán bộ hướng dẫn:</b> {DocumentExportHelper.H(it.CBHD)} ({DocumentExportHelper.H(it.TenDonVi)})</p>");
                sb.AppendLine($"<p class='doc-p'><b>Tóm tắt:</b> {DocumentExportHelper.H(it.TomTat)}</p>");
                sb.AppendLine("</div>");
            }
        }
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Kỷ yếu Hội nghị NCKH năm học {maNamHoc}",
            $"Ky-yeu-NCKH-{maNamHoc}",
            sb.ToString(),
            defaultLandscape: false);
        return Content(html, "text/html; charset=utf-8");
    }
}
