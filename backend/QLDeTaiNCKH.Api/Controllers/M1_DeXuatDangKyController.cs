using System.Net;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public class DeXuatMoiRequest
{
    public string MaNamHoc { get; set; } = "2025-2026";
    public string MaCanBo { get; set; } = "";
    public string MaDonVi { get; set; } = "";
    public string TenDeTai { get; set; } = "";
    public string LinhVuc { get; set; } = "";
    public string MucTieu { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public string SanPhamDuKien { get; set; } = "";
    public string? YeuCauHocVien { get; set; }
    public string MucDoMat { get; set; } = "Thường";
}

public class KiemTraDangKyRequest
{
    public string MaNamHoc { get; set; } = "2025-2026";
    public string? SoPhieuDK { get; set; }
    public int? IdDeTai { get; set; }
    public List<HocVienDangKyInput> ThanhVien { get; set; } = new();
    public List<CanBoDangKyInput> CanBoHuongDan { get; set; } = new();
}

public class LuuPhieuDangKyRequest
{
    public string? SoPhieuDK { get; set; }
    public string MaNamHoc { get; set; } = "2025-2026";
    public int? IdDeTai { get; set; }
    // Cho phép học viên mở bổ sung đề tài mới ở Đợt 1 hoặc lúc đăng ký (mục 4.7)
    public bool LaDeTaiMoBoSung { get; set; }
    public string? TenDeTaiMoi { get; set; }
    public string? LinhVucMoi { get; set; }
    public string? MucTieuMoi { get; set; }
    public string? NoiDungMoi { get; set; }
    public string? SanPhamDuKienMoi { get; set; }
    public string? MaDonViChuTriMoi { get; set; }
    public string MucDoMat { get; set; } = "Thường";
    public bool GuiNopNgay { get; set; } // false = Lưu nháp, true = Gửi nộp
    public List<HocVienDangKyInput> ThanhVien { get; set; } = new();
    public List<CanBoDangKyInput> CanBoHuongDan { get; set; } = new();
}

public record DuyetPhieuDangKyRequest(string HanhDong, string? LyDoTraLai);
public record LapQDPheDuyetRequest(string SoQD, DateTime NgayKy, string NguoiKy, string MaNamHoc, List<string> DanhSachSoPhieuDK);

[ApiController]
[Route("api/m1")]
[Authorize]
public class M1_DeXuatDangKyController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly RuleEngineService _rules;
    private readonly ControlServices _control;

    public M1_DeXuatDangKyController(DbHelper db, RuleEngineService rules, ControlServices control)
    {
        _db = db;
        _rules = rules;
        _control = control;
    }

    // 1. Danh sách đề xuất đề tài (kèm cảnh báo sớm số đề tài CBHD đang hướng dẫn - mục 4.6.2)
    [HttpGet("proposals")]
    public async Task<IActionResult> GetProposals([FromQuery] string maNamHoc = "2025-2026")
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var list = await conn.QueryAsync<dynamic>(@"
            SELECT dt.*, dv.TenDonVi, pdx.NgayDeXuat, pdx.MaCanBo AS MaCanBoDeXuat, cb.HoTen AS TenCanBoDeXuat,
                   (SELECT COUNT(DISTINCT hd.IdDeTai) FROM HuongDanDeTai hd
                    JOIN DeTai dt2 ON dt2.IdDeTai = hd.IdDeTai
                    WHERE hd.MaCanBo = pdx.MaCanBo AND hd.LoaiHuongDan = N'Chính'
                      AND dt2.MaNamHoc = @MaNamHoc AND dt2.TrangThai <> N'Dừng') AS SoDeTaiDangHDChinh
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN PhieuDeXuat pdx ON pdx.SoPhieuDX = dt.SoPhieuDX
            LEFT JOIN CanBo cb ON cb.MaCanBo = pdx.MaCanBo
            WHERE dt.MaNamHoc = @MaNamHoc
            ORDER BY dt.IdDeTai DESC",
            new { MaNamHoc = maNamHoc }
        );

        if (user.MaVaiTro == "TK")
        {
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);
            list = list.Where(x => phamVi.Contains((string)x.MaDonVi));
        }

        return Ok(list);
    }

    // 2. Cán bộ hướng dẫn nộp Phiếu đề xuất đề tài mới
    [HttpPost("proposals")]
    [Authorize(Roles = "CB,TK,QL")]
    public async Task<IActionResult> CreateProposal([FromBody] DeXuatMoiRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(req.MaNamHoc, "CHOT_DANH_MUC");
        if (locked) return StatusCode(423, new { message = lockMsg });

        string maCb = !string.IsNullOrWhiteSpace(req.MaCanBo) ? req.MaCanBo : (user.MaCanBo ?? "CB0412");
        using var conn = _db.CreateConnection();

        int nextId = await conn.ExecuteScalarAsync<int>("SELECT ISNULL(MAX(IdDeTai), 2000) + 1 FROM DeTai");
        string soPhieuDx = $"PDX-{req.MaNamHoc.Substring(2, 2)}-{nextId}";

        await conn.ExecuteAsync(@"
            INSERT INTO PhieuDeXuat (SoPhieuDX, NgayDeXuat, MaCanBo, NguoiTao, NgayTao)
            VALUES (@SoPhieuDX, CAST(SYSDATETIME() AS DATE), @MaCanBo, @NguoiTao, SYSDATETIME());",
            new { SoPhieuDX = soPhieuDx, MaCanBo = maCb, NguoiTao = user.MaTaiKhoan }
        );

        await conn.ExecuteAsync(@"
            INSERT INTO DeTai (
                IdDeTai, MaDeTai, TenDeTai, LinhVuc, MucTieu, NoiDung, SanPhamDuKien, YeuCauHocVien,
                TrangThai, PhienToanThe, MaNamHoc, MaDonVi, SoPhieuDX, MucDoMat, KetQuaXetChon, NguoiTao, NgayTao
            ) VALUES (
                @IdDeTai, NULL, @TenDeTai, @LinhVuc, @MucTieu, @NoiDung, @SanPhamDuKien, @YeuCauHocVien,
                N'Đề xuất', 0, @MaNamHoc, @MaDonVi, @SoPhieuDX, @MucDoMat, N'Chờ xét', @NguoiTao, SYSDATETIME()
            );",
            new
            {
                IdDeTai = nextId,
                req.TenDeTai,
                req.LinhVuc,
                req.MucTieu,
                req.NoiDung,
                req.SanPhamDuKien,
                req.YeuCauHocVien,
                req.MaNamHoc,
                req.MaDonVi,
                SoPhieuDX = soPhieuDx,
                req.MucDoMat,
                NguoiTao = user.MaTaiKhoan
            }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "PhieuDeXuat/DeTai", nextId.ToString(), null, req);

        // Cảnh báo sớm định mức hướng dẫn (mục 4.6.2)
        var thamSo = await _rules.LayThamSoNamHocAsync(req.MaNamHoc);
        int dangHd = await conn.ExecuteScalarAsync<int>(@"
            SELECT COUNT(DISTINCT hd.IdDeTai) FROM HuongDanDeTai hd
            JOIN DeTai d ON d.IdDeTai = hd.IdDeTai
            WHERE hd.MaCanBo = @MaCb AND hd.LoaiHuongDan = N'Chính' AND d.MaNamHoc = @Nam",
            new { MaCb = maCb, Nam = req.MaNamHoc }
        );

        string canhBao = dangHd >= thamSo.SoHDChinhToiDa
            ? $"Lưu ý: Cán bộ {maCb} hiện đã hướng dẫn chính {dangHd}/{thamSo.SoHDChinhToiDa} đề tài trong năm học."
            : $"Đã lưu phiếu đề xuất {soPhieuDx} (đang hướng dẫn chính {dangHd}/{thamSo.SoHDChinhToiDa} đề tài).";

        return Ok(new { IdDeTai = nextId, SoPhieuDX = soPhieuDx, message = canhBao });
    }

    // 3. Khoa xét chọn đề tài đưa vào Danh mục đề tài đề xuất (TK / QL)
    [HttpPost("proposals/{idDeTai:int}/select")]
    [Authorize(Roles = "TK,QL")]
    public async Task<IActionResult> SelectProposal(int idDeTai, [FromQuery] string ketQua = "Đạt")
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        if (user.MaVaiTro == "TK")
        {
            string? maDv = await conn.ExecuteScalarAsync<string?>("SELECT MaDonVi FROM DeTai WHERE IdDeTai = @Id", new { Id = idDeTai });
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);
            if (maDv == null || !phamVi.Contains(maDv))
                return StatusCode(403, new { message = "Trợ lý Khoa/Viện chỉ được xét chọn đề tài thuộc phạm vi đơn vị mình quản lý." });
        }
        await conn.ExecuteAsync(@"
            UPDATE DeTai
            SET KetQuaXetChon = @KetQua, NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
            WHERE IdDeTai = @IdDeTai",
            new { KetQua = ketQua, NguoiSua = user.MaTaiKhoan, IdDeTai = idDeTai }
        );
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UPDATE", "DeTai", idDeTai.ToString(), null, new { KetQuaXetChon = ketQua });
        return Ok(new { message = $"Đã cập nhật kết quả xét chọn đề tài #{idDeTai} -> '{ketQua}'." });
    }

    // 4. Dữ liệu phục vụ Màn hình Đăng ký đề tài (Hình 4.5): danh mục đề tài đề xuất, danh sách CBHD & tham số năm học
    [HttpGet("registration-init")]
    public async Task<IActionResult> GetRegistrationInit([FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        var thamSo = await _rules.LayThamSoNamHocAsync(maNamHoc);

        var dsDeTai = await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.LinhVuc, dt.MucTieu, dt.SanPhamDuKien,
                   dt.MaDonVi, dv.TenDonVi, pdx.MaCanBo AS MaCBDeXuat, cb.HoTen AS TenCBDeXuat
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN PhieuDeXuat pdx ON pdx.SoPhieuDX = dt.SoPhieuDX
            LEFT JOIN CanBo cb ON cb.MaCanBo = pdx.MaCanBo
            WHERE dt.MaNamHoc = @MaNamHoc
              AND (dt.TrangThai = N'Đề xuất' OR dt.TrangThai = N'Đăng ký')
              AND ISNULL(dt.KetQuaXetChon, N'Đạt') = N'Đạt'
            ORDER BY dt.IdDeTai DESC",
            new { MaNamHoc = maNamHoc }
        );

        var dsCanBo = await conn.QueryAsync<dynamic>(@"
            SELECT cb.MaCanBo, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi, cb.MaDonVi, dv.TenDonVi,
                   (SELECT COUNT(DISTINCT hd.IdDeTai) FROM HuongDanDeTai hd
                    JOIN DeTai dt2 ON dt2.IdDeTai = hd.IdDeTai
                    WHERE hd.MaCanBo = cb.MaCanBo AND hd.LoaiHuongDan = N'Chính'
                      AND dt2.MaNamHoc = @MaNamHoc AND dt2.TrangThai <> N'Dừng') AS SoDeTaiDangHDChinh
            FROM CanBo cb
            JOIN DonVi dv ON dv.MaDonVi = cb.MaDonVi
            ORDER BY cb.MaCanBo",
            new { MaNamHoc = maNamHoc }
        );

        var dsHocVienGoiY = await conn.QueryAsync<dynamic>(@"
            SELECT hv.MaHocVien, hv.HoTen, hv.HeDaoTao, lop.TenDonVi AS TenLop, ISNULL(ht.DiemTBC, 0) AS DiemTBC
            FROM HocVien hv
            JOIN DonVi lop ON lop.MaDonVi = hv.MaDonVi
            LEFT JOIN HoSoHocTap ht ON ht.MaHocVien = hv.MaHocVien AND ht.MaNamHoc = @MaNamHoc
            ORDER BY hv.MaHocVien",
            new { MaNamHoc = maNamHoc }
        );

        var dsKhoa = await conn.QueryAsync<dynamic>(
            "SELECT MaDonVi, TenDonVi FROM DonVi WHERE LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm') ORDER BY MaDonVi"
        );

        return Ok(new { ThamSo = thamSo, DeTaiDeXuat = dsDeTai, DanhSachCanBo = dsCanBo, DanhSachHocVien = dsHocVienGoiY, DanhSachKhoa = dsKhoa });
    }

    // 5. Tra cứu nhanh thông tin Học viên theo mã (tự động điền Họ tên, Lớp, Điểm TBC ở Bước 2 Hình 4.5)
    [HttpGet("student-lookup/{maHocVien}")]
    public async Task<IActionResult> LookupStudent(string maHocVien, [FromQuery] string maNamHoc = "2025-2026")
    {
        using var conn = _db.CreateConnection();
        var hv = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT hv.MaHocVien, hv.HoTen, hv.LoaiDaoTao, hv.HeDaoTao, lop.TenDonVi AS TenLop,
                   ISNULL(ht.DiemTBC, 0) AS DiemTBC, ISNULL(ht.NoMon, 0) AS NoMon, ISNULL(ht.LuuBan, 0) AS LuuBan
            FROM HocVien hv
            JOIN DonVi lop ON lop.MaDonVi = hv.MaDonVi
            LEFT JOIN HoSoHocTap ht ON ht.MaHocVien = hv.MaHocVien AND ht.MaNamHoc = @MaNamHoc
            WHERE hv.MaHocVien = @MaHocVien",
            new { MaNamHoc = maNamHoc, MaHocVien = maHocVien.Trim() }
        );
        if (hv == null) return NotFound(new { message = $"Không tìm thấy học viên mã '{maHocVien}'." });
        return Ok(hv);
    }

    // 6. Kiểm tra trực tiếp tiêu chuẩn & định mức ngay trên màn hình Đăng ký đề tài (Hình 4.5)
    [HttpPost("registrations/validate")]
    public async Task<IActionResult> ValidateRegistration([FromBody] KiemTraDangKyRequest req)
    {
        var ketQua = await _rules.KiemTraPhieuDangKyAsync(req.MaNamHoc, req.SoPhieuDK, req.IdDeTai, req.ThanhVien, req.CanBoHuongDan);
        return Ok(ketQua);
    }

    // 7. Danh sách Phiếu đăng ký đề tài (lọc theo vai trò: HV xem của mình, TD xem tiểu đoàn, TK xem khoa, QL xem toàn bộ)
    [HttpGet("registrations")]
    public async Task<IActionResult> GetRegistrations([FromQuery] string maNamHoc = "2025-2026")
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();

        var phieus = (await conn.QueryAsync<dynamic>(@"
            SELECT pdk.*, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi, dv.TenDonVi, dt.LinhVuc, dt.MucDoMat
            FROM PhieuDangKy pdk
            JOIN DeTai dt ON dt.IdDeTai = pdk.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE dt.MaNamHoc = @MaNamHoc
            ORDER BY pdk.NgayDangKy DESC, pdk.SoPhieuDK DESC",
            new { MaNamHoc = maNamHoc }
        )).ToList();

        var chiTietHv = (await conn.QueryAsync<dynamic>(@"
            SELECT ct.*, hv.HoTen, hv.HeDaoTao, v.TenLop, v.MaTieuDoan, v.TenTieuDoan
            FROM CTPhieuDangKy ct
            JOIN HocVien hv ON hv.MaHocVien = ct.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = ct.MaHocVien"
        )).ToList();

        var chiTietCb = (await conn.QueryAsync<dynamic>(@"
            SELECT hd.*, cb.HoTen, cb.CapBac, cb.HocVi
            FROM HuongDanDangKy hd
            JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo"
        )).ToList();

        var ketQua = new List<object>();
        var phamViDonVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);

        foreach (var p in phieus)
        {
            string soPhieu = p.SoPhieuDK;
            var hvs = chiTietHv.Where(x => (string)x.SoPhieuDK == soPhieu).ToList();
            var cbs = chiTietCb.Where(x => (string)x.SoPhieuDK == soPhieu).ToList();

            // Lọc phạm vi riêng tư (mục 4.3 & 4.6.10)
            if (user.MaVaiTro == "HV" && !string.IsNullOrEmpty(user.MaHocVien))
            {
                if (!hvs.Any(x => (string)x.MaHocVien == user.MaHocVien) && (string?)p.NguoiTao != user.MaTaiKhoan)
                    continue;
            }
            else if (user.MaVaiTro == "TD")
            {
                if (!hvs.Any(x => x.MaTieuDoan != null && phamViDonVi.Contains((string)x.MaTieuDoan)))
                    continue;
            }
            else if (user.MaVaiTro == "TK")
            {
                if (!phamViDonVi.Contains((string)p.MaDonVi))
                    continue;
            }

            ketQua.Add(new
            {
                Phieu = p,
                ThanhVien = hvs,
                CanBoHuongDan = cbs
            });
        }

        return Ok(ketQua);
    }

    // 8. Lưu nháp hoặc Gửi nộp Phiếu đăng ký đề tài (Hình 4.5)
    [HttpPost("registrations/save")]
    [Authorize(Roles = "HV,TK,QL")]
    public async Task<IActionResult> SaveRegistration([FromBody] LuuPhieuDangKyRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(req.MaNamHoc, "CHOT_DANH_MUC");
        if (locked) return StatusCode(423, new { message = lockMsg });

        var kiemTra = await _rules.KiemTraPhieuDangKyAsync(req.MaNamHoc, req.SoPhieuDK, req.IdDeTai, req.ThanhVien, req.CanBoHuongDan);

        // Khi nhấn Gửi nộp: bắt buộc mọi tiêu chuẩn phải Đạt (mục 4.2.1a & Hình 4.5)
        if (req.GuiNopNgay && !kiemTra.HopLe)
        {
            return BadRequest(new
            {
                message = "Phiếu đăng ký chưa đạt tiêu chuẩn hoặc vượt định mức, vui lòng chỉnh sửa trước khi gửi nộp.",
                validation = kiemTra
            });
        }

        using var conn = _db.CreateConnection();
        int idDeTai = req.IdDeTai ?? 0;

        // Nếu học viên đăng ký đề tài mở bổ sung mới
        if (req.LaDeTaiMoBoSung || idDeTai <= 0)
        {
            if (string.IsNullOrWhiteSpace(req.TenDeTaiMoi) || string.IsNullOrWhiteSpace(req.MaDonViChuTriMoi))
            {
                return BadRequest(new { message = "Đề tài mở bổ sung phải nhập đầy đủ Tên đề tài và Khoa/Viện chủ trì." });
            }
            idDeTai = await conn.ExecuteScalarAsync<int>("SELECT ISNULL(MAX(IdDeTai), 2000) + 1 FROM DeTai");
            await conn.ExecuteAsync(@"
                INSERT INTO DeTai (
                    IdDeTai, TenDeTai, LinhVuc, MucTieu, NoiDung, SanPhamDuKien,
                    TrangThai, PhienToanThe, MaNamHoc, MaDonVi, MucDoMat, KetQuaXetChon, NguoiTao, NgayTao
                ) VALUES (
                    @IdDeTai, @Ten, @LinhVuc, @MucTieu, @NoiDung, @SanPham,
                    N'Đăng ký', 0, @MaNamHoc, @MaDonVi, @MucDoMat, N'Đạt', @NguoiTao, SYSDATETIME()
                );",
                new
                {
                    IdDeTai = idDeTai,
                    Ten = req.TenDeTaiMoi,
                    LinhVuc = req.LinhVucMoi ?? "Công nghệ thông tin",
                    MucTieu = req.MucTieuMoi ?? req.TenDeTaiMoi,
                    NoiDung = req.NoiDungMoi ?? req.TenDeTaiMoi,
                    SanPham = req.SanPhamDuKienMoi ?? "Báo cáo tổng kết",
                    req.MaNamHoc,
                    MaDonVi = req.MaDonViChuTriMoi,
                    req.MucDoMat,
                    NguoiTao = user.MaTaiKhoan
                }
            );
        }

        string trangThaiMoi = req.GuiNopNgay ? "Đã nộp" : "Nháp";
        string soPhieu = string.IsNullOrWhiteSpace(req.SoPhieuDK) ? "" : req.SoPhieuDK.Trim();

        if (string.IsNullOrEmpty(soPhieu))
        {
            int countPdk = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) + 10 FROM PhieuDangKy");
            soPhieu = $"PDK-{req.MaNamHoc.Substring(2, 2)}-{countPdk:D2}";
            await conn.ExecuteAsync(@"
                INSERT INTO PhieuDangKy (SoPhieuDK, NgayDangKy, KetQuaKiemTra, IdDeTai, TrangThai, NguoiTao, NgayTao)
                VALUES (@SoPhieuDK, CAST(SYSDATETIME() AS DATE), @KetQuaKiemTra, @IdDeTai, @TrangThai, @NguoiTao, SYSDATETIME());",
                new
                {
                    SoPhieuDK = soPhieu,
                    KetQuaKiemTra = kiemTra.KetQuaChung,
                    IdDeTai = idDeTai,
                    TrangThai = trangThaiMoi,
                    NguoiTao = user.MaTaiKhoan
                }
            );
        }
        else
        {
            var existing = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT TrangThai FROM PhieuDangKy WHERE SoPhieuDK = @So",
                new { So = soPhieu }
            );
            if (existing != null && (string)existing.TrangThai != "Nháp" && (string)existing.TrangThai != "Bị trả lại")
            {
                return BadRequest(new { message = $"Phiếu {soPhieu} đang ở trạng thái '{existing.TrangThai}', không thể ghi đè." });
            }

            await conn.ExecuteAsync(@"
                UPDATE PhieuDangKy
                SET NgayDangKy = CAST(SYSDATETIME() AS DATE),
                    KetQuaKiemTra = @KetQuaKiemTra,
                    IdDeTai = @IdDeTai,
                    TrangThai = @TrangThai,
                    LyDoTraLai = NULL,
                    NguoiSua = @NguoiSua,
                    ThoiGianSua = SYSDATETIME()
                WHERE SoPhieuDK = @SoPhieuDK;",
                new
                {
                    SoPhieuDK = soPhieu,
                    KetQuaKiemTra = kiemTra.KetQuaChung,
                    IdDeTai = idDeTai,
                    TrangThai = trangThaiMoi,
                    NguoiSua = user.MaTaiKhoan
                }
            );

            await conn.ExecuteAsync("DELETE FROM CTPhieuDangKy WHERE SoPhieuDK = @So", new { So = soPhieu });
            await conn.ExecuteAsync("DELETE FROM HuongDanDangKy WHERE SoPhieuDK = @So", new { So = soPhieu });
        }

        // Ghi chi tiết học viên và cán bộ hướng dẫn
        foreach (var tv in kiemTra.ChiTietHocVien)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO CTPhieuDangKy (SoPhieuDK, MaHocVien, VaiTro, DiemTBC, NoMon, LuuBan, NguoiTao, NgayTao)
                VALUES (@SoPhieuDK, @MaHocVien, @VaiTro, @DiemTBC, @NoMon, @LuuBan, @NguoiTao, SYSDATETIME());",
                new
                {
                    SoPhieuDK = soPhieu,
                    tv.MaHocVien,
                    tv.VaiTro,
                    tv.DiemTBC,
                    tv.NoMon,
                    tv.LuuBan,
                    NguoiTao = user.MaTaiKhoan
                }
            );
        }

        foreach (var cb in req.CanBoHuongDan)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO HuongDanDangKy (SoPhieuDK, MaCanBo, LoaiHuongDan, NguoiTao, NgayTao)
                VALUES (@SoPhieuDK, @MaCanBo, @LoaiHuongDan, @NguoiTao, SYSDATETIME());",
                new { SoPhieuDK = soPhieu, cb.MaCanBo, cb.LoaiHuongDan, NguoiTao = user.MaTaiKhoan }
            );
        }

        if (req.GuiNopNgay)
        {
            await conn.ExecuteAsync("UPDATE DeTai SET TrangThai = N'Đăng ký' WHERE IdDeTai = @Id AND TrangThai = N'Đề xuất'", new { Id = idDeTai });
            await _control.GuiThongBaoAsync("TK_TD01", $"Phiếu đăng ký {soPhieu} mới nộp", $"Nhóm học viên vừa nộp phiếu {soPhieu}, đề nghị đơn vị xác nhận tiêu chuẩn rèn luyện.");
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, req.GuiNopNgay ? "SUBMIT" : "SAVE_DRAFT", "PhieuDangKy", soPhieu, null, new { TrangThai = trangThaiMoi, IdDeTai = idDeTai });

        return Ok(new
        {
            SoPhieuDK = soPhieu,
            IdDeTai = idDeTai,
            TrangThai = trangThaiMoi,
            Validation = kiemTra,
            message = req.GuiNopNgay
                ? $"Đã gửi nộp phiếu {soPhieu} thành công! Chuyển sang bước Đơn vị xác nhận."
                : $"Đã lưu bản nháp phiếu {soPhieu} lúc {DateTime.Now:HH:mm}."
        });
    }

    // 9. Học viên xóa bản nháp (nguyên tắc mục 4.3: chỉ xóa được khi trạng thái = Nháp!)
    [HttpDelete("registrations/{soPhieuDK}")]
    [Authorize(Roles = "HV,QL")]
    public async Task<IActionResult> DeleteDraftRegistration(string soPhieuDK)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var pdk = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT * FROM PhieuDangKy WHERE SoPhieuDK = @So",
            new { So = soPhieuDK }
        );
        if (pdk == null) return NotFound(new { message = "Không tìm thấy phiếu đăng ký." });

        if (user.MaVaiTro == "HV" && (string?)pdk.NguoiTao != user.MaTaiKhoan)
        {
            return StatusCode(403, new { message = "Học viên chỉ được phép xóa phiếu nháp do chính mình khởi tạo." });
        }

        if ((string)pdk.TrangThai != "Nháp")
        {
            return BadRequest(new { message = $"Không được phép xóa phiếu đã gửi nộp (trạng thái hiện tại: '{pdk.TrangThai}')." });
        }

        await conn.ExecuteAsync("DELETE FROM CTPhieuDangKy WHERE SoPhieuDK = @So", new { So = soPhieuDK });
        await conn.ExecuteAsync("DELETE FROM HuongDanDangKy WHERE SoPhieuDK = @So", new { So = soPhieuDK });
        await conn.ExecuteAsync("DELETE FROM PhieuDangKy WHERE SoPhieuDK = @So", new { So = soPhieuDK });
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "DELETE", "PhieuDangKy", soPhieuDK, pdk, null);
        return Ok(new { message = $"Đã xóa bản nháp phiếu {soPhieuDK}." });
    }

    // 10. Xác nhận phiếu đăng ký qua các cấp: Đơn vị (TD) -> Khoa (TK) hoặc Trả lại có lý do
    [HttpPost("registrations/{soPhieuDK}/review")]
    [Authorize(Roles = "TD,TK,QL")]
    public async Task<IActionResult> ReviewRegistration(string soPhieuDK, [FromBody] DuyetPhieuDangKyRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (req.HanhDong == "DON_VI_XAC_NHAN" && user.MaVaiTro != "TD" && user.MaVaiTro != "QL")
            return StatusCode(403, new { message = "Chỉ Trợ lý đơn vị quản lý học viên (TD) hoặc Ban QLKHQS (QL) mới được xác nhận cấp đơn vị." });
        if (req.HanhDong == "KHOA_NHAN" && user.MaVaiTro != "TK" && user.MaVaiTro != "QL")
            return StatusCode(403, new { message = "Chỉ Trợ lý Khoa/Viện chủ trì (TK) hoặc Ban QLKHQS (QL) mới được tiếp nhận cấp Khoa." });
        using var conn = _db.CreateConnection();
        var pdk = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM PhieuDangKy WHERE SoPhieuDK = @So", new { So = soPhieuDK });
        if (pdk == null) return NotFound(new { message = "Không tìm thấy phiếu đăng ký." });

        string trangThaiMoi = req.HanhDong switch
        {
            "DON_VI_XAC_NHAN" => "Đơn vị xác nhận",
            "KHOA_NHAN" => "Khoa nhận",
            "TRA_LAI" => "Bị trả lại",
            _ => (string)pdk.TrangThai
        };

        await conn.ExecuteAsync(@"
            UPDATE PhieuDangKy
            SET TrangThai = @TrangThai, LyDoTraLai = @LyDo, NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
            WHERE SoPhieuDK = @So",
            new { TrangThai = trangThaiMoi, LyDo = req.LyDoTraLai, NguoiSua = user.MaTaiKhoan, So = soPhieuDK }
        );

        if (pdk.NguoiTao != null)
        {
            string msg = trangThaiMoi == "Bị trả lại"
                ? $"Phiếu {soPhieuDK} bị trả lại: {req.LyDoTraLai}"
                : $"Phiếu {soPhieuDK} đã chuyển sang trạng thái '{trangThaiMoi}'.";
            await _control.GuiThongBaoAsync((string)pdk.NguoiTao, $"Cập nhật phiếu {soPhieuDK}", msg);
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "REVIEW", "PhieuDangKy", soPhieuDK, new { Cu = (string)pdk.TrangThai }, new { Moi = trangThaiMoi, req.LyDoTraLai });
        return Ok(new { message = $"Đã cập nhật phiếu {soPhieuDK} sang trạng thái '{trangThaiMoi}'." });
    }

    // 11. Gợi ý đề tài gần giống từ các năm học trước (chống trùng từ khóa - mục 4.6.2)
    [HttpGet("similar-topics")]
    public async Task<IActionResult> CheckSimilarTopics([FromQuery] string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword)) return Ok(Array.Empty<object>());

        var words = keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3)
            .Take(4)
            .ToList();
        if (words.Count == 0) words.Add(keyword.Trim());

        using var conn = _db.CreateConnection();
        var all = await conn.QueryAsync<dynamic>(@"
            SELECT IdDeTai, MaDeTai, TenDeTai, LinhVuc, MucTieu, MaNamHoc, MaDonVi, TrangThai
            FROM DeTai ORDER BY MaNamHoc DESC, IdDeTai DESC");

        var matches = all.Where(d =>
        {
            string text = $"{d.TenDeTai} {d.MucTieu}".ToLowerInvariant();
            int hit = words.Count(w => text.Contains(w.ToLowerInvariant()));
            return hit >= Math.Max(1, words.Count / 2);
        }).Take(10).ToList();

        return Ok(matches);
    }

    // 12. Ban QLKHQS lập Quyết định phê duyệt danh mục đề tài + Tự động cấp mã YY.ĐơnVị.STT (R5)
    [HttpPost("approve-decision")]
    public async Task<IActionResult> CreateApprovalDecision([FromBody] LapQDPheDuyetRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return Forbid();

        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(req.MaNamHoc, "CHOT_DANH_MUC");
        if (locked) return StatusCode(423, new { message = lockMsg });

        if (req.DanhSachSoPhieuDK == null || req.DanhSachSoPhieuDK.Count == 0)
        {
            return BadRequest(new { message = "Vui lòng chọn ít nhất 1 phiếu đăng ký để phê duyệt." });
        }

        using var conn = _db.CreateConnection();
        int existsQd = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM QDPheDuyet WHERE SoQD = @So", new { So = req.SoQD.Trim() });
        if (existsQd == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO QDPheDuyet (SoQD, NgayKy, NguoiKy, NguoiTao, NgayTao)
                VALUES (@SoQD, @NgayKy, @NguoiKy, @NguoiTao, SYSDATETIME());",
                new { SoQD = req.SoQD.Trim(), req.NgayKy, req.NguoiKy, NguoiTao = user.MaTaiKhoan }
            );
        }

        var danhSachMaCapMoi = new List<object>();

        foreach (string soPhieu in req.DanhSachSoPhieuDK)
        {
            var pdk = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                SELECT pdk.SoPhieuDK, pdk.IdDeTai, dt.MaDeTai, dt.MaDonVi, dt.MaNamHoc
                FROM PhieuDangKy pdk
                JOIN DeTai dt ON dt.IdDeTai = pdk.IdDeTai
                WHERE pdk.SoPhieuDK = @So",
                new { So = soPhieu }
            );
            if (pdk == null) continue;

            int idDeTai = (int)pdk.IdDeTai;
            string maDeTai = pdk.MaDeTai as string ?? "";
            if (string.IsNullOrWhiteSpace(maDeTai))
            {
                // Gọi quy tắc R5 cấp mã YY.ĐơnVị.STT
                maDeTai = await _rules.CapMaDeTaiMoiAsync((string)pdk.MaNamHoc, (string)pdk.MaDonVi);
            }

            await conn.ExecuteAsync(@"
                UPDATE DeTai
                SET MaDeTai = @MaDeTai,
                    SoQDPheDuyet = @SoQD,
                    TrangThai = N'Đang thực hiện',
                    NguoiSua = @NguoiSua,
                    ThoiGianSua = SYSDATETIME()
                WHERE IdDeTai = @IdDeTai;",
                new { MaDeTai = maDeTai, SoQD = req.SoQD.Trim(), NguoiSua = user.MaTaiKhoan, IdDeTai = idDeTai }
            );

            await conn.ExecuteAsync(@"
                UPDATE PhieuDangKy
                SET TrangThai = N'Đã duyệt', KetQuaKiemTra = N'Đạt', NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
                WHERE SoPhieuDK = @So;",
                new { NguoiSua = user.MaTaiKhoan, So = soPhieu }
            );

            // Chuyển thành viên & CBHD từ phiếu đăng ký sang bảng hiện hành ThanhVienDeTai, HuongDanDeTai
            await conn.ExecuteAsync("DELETE FROM ThanhVienDeTai WHERE IdDeTai = @Id", new { Id = idDeTai });
            await conn.ExecuteAsync(@"
                INSERT INTO ThanhVienDeTai (IdDeTai, MaHocVien, VaiTro, NgayBatDau, NguoiTao, NgayTao)
                SELECT @Id, MaHocVien, VaiTro, @NgayKy, @NguoiTao, SYSDATETIME()
                FROM CTPhieuDangKy WHERE SoPhieuDK = @So;",
                new { Id = idDeTai, req.NgayKy, NguoiTao = user.MaTaiKhoan, So = soPhieu }
            );

            await conn.ExecuteAsync("DELETE FROM HuongDanDeTai WHERE IdDeTai = @Id", new { Id = idDeTai });
            await conn.ExecuteAsync(@"
                INSERT INTO HuongDanDeTai (IdDeTai, MaCanBo, LoaiHuongDan, NgayBatDau, NguoiTao, NgayTao)
                SELECT @Id, MaCanBo, LoaiHuongDan, @NgayKy, @NguoiTao, SYSDATETIME()
                FROM HuongDanDangKy WHERE SoPhieuDK = @So;",
                new { Id = idDeTai, req.NgayKy, NguoiTao = user.MaTaiKhoan, So = soPhieu }
            );

            danhSachMaCapMoi.Add(new { SoPhieuDK = soPhieu, IdDeTai = idDeTai, MaDeTai = maDeTai });
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "APPROVE_TOPICS", "QDPheDuyet", req.SoQD, null, danhSachMaCapMoi);
        return Ok(new { SoQD = req.SoQD, CapMa = danhSachMaCapMoi, message = $"Đã ban hành Quyết định {req.SoQD} và cấp mã tự động cho {danhSachMaCapMoi.Count} đề tài." });
    }

    // 13. Danh sách Quyết định phê duyệt & Xuất đầy đủ các mẫu biểu M1 (Mẫu 01, BM03/Mẫu 02, QĐ phê duyệt kèm Phụ lục ngang)
    [HttpGet("proposals/export")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportProposalCatalog([FromQuery] string maNamHoc = "2025-2026", [FromQuery] string? maDonVi = null)
    {
        using var conn = _db.CreateConnection();
        string tenDonViHdr = "PHÒNG KHOA HỌC QUÂN SỰ";
        string kyHieuDv = "KHQS";
        string chucDanhKy = "TRƯỞNG PHÒNG";

        if (!string.IsNullOrWhiteSpace(maDonVi))
        {
            var dv = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT MaDonVi, TenDonVi, LoaiDonVi FROM DonVi WHERE MaDonVi = @Ma",
                new { Ma = maDonVi.Trim() }
            );
            if (dv != null)
            {
                tenDonViHdr = ((string)dv.TenDonVi).ToUpperInvariant();
                kyHieuDv = (string)dv.MaDonVi;
                chucDanhKy = (string)dv.LoaiDonVi == "Viện" ? "VIỆN TRƯỞNG" : "CHỦ NHIỆM KHOA";
            }
        }

        var list = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MucTieu, dt.NoiDung, dt.SanPhamDuKien,
                   dt.YeuCauHocVien, dt.MaDonVi, dv.TenDonVi,
                   cb.HoTen AS TenCBHD, cb.CapBac, cb.HocHam, cb.HocVi,
                   bm.TenDonVi AS TenBoMon
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN PhieuDeXuat pdx ON pdx.SoPhieuDX = dt.SoPhieuDX
            LEFT JOIN CanBo cb ON cb.MaCanBo = pdx.MaCanBo
            LEFT JOIN DonVi bm ON bm.MaDonVi = cb.MaDonVi
            WHERE dt.MaNamHoc = @MaNamHoc
              AND ISNULL(dt.KetQuaXetChon, N'Đạt') = N'Đạt'
              AND (@MaDonVi IS NULL OR dt.MaDonVi = @MaDonVi)
            ORDER BY dt.MaDonVi, dt.IdDeTai",
            new { MaNamHoc = maNamHoc, MaDonVi = string.IsNullOrWhiteSpace(maDonVi) ? null : maDonVi.Trim() }
        )).ToList();

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section landscape'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml(
            "HỌC VIỆN KỸ THUẬT QUÂN SỰ",
            tenDonViHdr,
            $"12/THĐX-{kyHieuDv}",
            DateTime.Today));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "TỔNG HỢP ĐỀ XUẤT",
            $"Đề tài nghiên cứu khoa học của học viên, sinh viên năm học {maNamHoc}",
            withDividerLine: false));

        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:4%;'>TT</th>
                    <th style='width:19%;'>Tên đề tài</th>
                    <th style='width:30%;'>Mục tiêu, nội dung nghiên cứu, sản phẩm dự kiến</th>
                    <th style='width:12%;'>Cán bộ HD</th>
                    <th style='width:10%;'>Quân hàm, học hàm, học vị</th>
                    <th style='width:9%;'>Bộ môn</th>
                    <th style='width:6%;'>Khoa</th>
                    <th style='width:10%;'>Yêu cầu đối với học viên (sinh viên) thực hiện</th>
                </tr>
            </thead>
            <tbody>");

        int stt = 1;
        foreach (var item in list)
        {
            string qhHhHv = string.Join(", ", new[] { (string?)item.CapBac, (string?)item.HocHam, (string?)item.HocVi }
                .Where(s => !string.IsNullOrWhiteSpace(s)));
            sb.AppendLine($@"<tr>
                <td class='ta-c'>{stt++}</td>
                <td class='ta-j'>{DocumentExportHelper.H(item.TenDeTai)}</td>
                <td class='ta-j'>
                    <div><b>1. Mục tiêu:</b> {DocumentExportHelper.H(item.MucTieu)}</div>
                    <div><b>2. Nội dung nghiên cứu:</b> {DocumentExportHelper.H(item.NoiDung)}</div>
                    <div><b>3. Sản phẩm dự kiến:</b> {DocumentExportHelper.H(item.SanPhamDuKien)}</div>
                </td>
                <td>{DocumentExportHelper.H(item.TenCBHD)}</td>
                <td class='ta-c'>{DocumentExportHelper.H(qhHhHv)}</td>
                <td>{DocumentExportHelper.H(item.TenBoMon)}</td>
                <td class='ta-c'>{DocumentExportHelper.H(item.MaDonVi)}</td>
                <td class='ta-j'>{DocumentExportHelper.H(item.YeuCauHocVien ?? "Nắm vững kiến thức cơ sở ngành, chăm chỉ NCKH")}</td>
            </tr>");
        }

        sb.AppendLine("</tbody></table>");
        sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
            new[] { "Phòng KHQS (P6);", $"Lưu: {kyHieuDv}." },
            DocumentExportHelper.H(chucDanhKy)));
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Danh mục đề tài đề xuất năm học {maNamHoc}",
            $"Mau01-Danh-muc-de-xuat-{kyHieuDv}-{maNamHoc}",
            sb.ToString(),
            defaultLandscape: true,
            landscapeMargins: "2.5cm 1.5cm 2cm 3cm");
        return Content(html, "text/html; charset=utf-8");
    }

    // Xuất Phiếu đăng ký đề tài chuẩn BM03.KHQS.04 / Mẫu 02
    [HttpGet("registrations/{soPhieuDK}/export")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportRegistrationForm(string soPhieuDK)
    {
        soPhieuDK = Uri.UnescapeDataString(soPhieuDK);
        using var conn = _db.CreateConnection();
        var pdk = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT pdk.*, dt.TenDeTai, dt.MucTieu, dt.NoiDung, dt.SanPhamDuKien, dt.MaNamHoc, dt.MaDonVi
            FROM PhieuDangKy pdk
            JOIN DeTai dt ON dt.IdDeTai = pdk.IdDeTai
            WHERE pdk.SoPhieuDK = @So",
            new { So = soPhieuDK }
        );
        if (pdk == null) return NotFound("Không tìm thấy phiếu đăng ký.");

        var cbs = (await conn.QueryAsync<dynamic>(@"
            SELECT hd.LoaiHuongDan, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi,
                   bm.TenDonVi AS TenBoMon, dt_dv.MaDonVi AS MaKhoa
            FROM HuongDanDangKy hd
            JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo
            LEFT JOIN DonVi bm ON bm.MaDonVi = cb.MaDonVi
            LEFT JOIN DonVi dt_dv ON dt_dv.MaDonVi = CASE WHEN bm.LoaiDonVi = N'Bộ môn' THEN bm.MaDonViCha ELSE bm.MaDonVi END
            WHERE hd.SoPhieuDK = @So
            ORDER BY CASE WHEN hd.LoaiHuongDan = N'Chính' THEN 0 ELSE 1 END, cb.MaCanBo",
            new { So = soPhieuDK }
        )).ToList();

        var hvs = (await conn.QueryAsync<dynamic>(@"
            SELECT ct.VaiTro, ct.DiemTBC, hv.HoTen, v.TenLop, v.TenDaiDoi, v.TenTieuDoan
            FROM CTPhieuDangKy ct
            JOIN HocVien hv ON hv.MaHocVien = ct.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = ct.MaHocVien
            WHERE ct.SoPhieuDK = @So
            ORDER BY CASE WHEN ct.VaiTro = N'Chủ trì' THEN 0 ELSE 1 END, ct.MaHocVien",
            new { So = soPhieuDK }
        )).ToList();

        string tieuDoanHdr = hvs.FirstOrDefault()?.TenTieuDoan?.ToString()?.ToUpperInvariant() ?? "TIỂU ĐOÀN (HỆ)";
        string maNamHoc = (string)pdk.MaNamHoc;

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildTwoColumnFormHeaderHtml(
            "HỌC VIỆN KỸ THUẬT QUÂN SỰ",
            tieuDoanHdr,
            $"<div>PHIẾU ĐĂNG KÝ</div><div>ĐỀ TÀI NCKH CỦA HỌC VIÊN (SINH VIÊN)</div><div>NĂM HỌC {DocumentExportHelper.H(maNamHoc)}</div>",
            rightFontPt: 14));

        sb.AppendLine("<div class='doc-section-heading'>I. THÔNG TIN ĐỀ TÀI</div>");
        sb.AppendLine($"<p class='doc-p no-indent'><b>1. Tên đề tài:</b> {DocumentExportHelper.H(pdk.TenDeTai)}</p>");
        sb.AppendLine($"<p class='doc-p no-indent'><b>2. Mục tiêu:</b> {DocumentExportHelper.H(pdk.MucTieu)}</p>");
        sb.AppendLine($"<p class='doc-p no-indent'><b>3. Nội dung nghiên cứu:</b> {DocumentExportHelper.H(pdk.NoiDung)}</p>");
        sb.AppendLine($"<p class='doc-p no-indent'><b>4. Sản phẩm dự kiến:</b> {DocumentExportHelper.H(pdk.SanPhamDuKien)}</p>");

        sb.AppendLine("<div class='doc-section-heading'>II. THÔNG TIN CÁN BỘ HƯỚNG DẪN</div>");
        sb.AppendLine(@"<table class='grid fs-13'>
            <thead>
                <tr>
                    <th style='width:6%;'>TT</th>
                    <th style='width:28%;'>Họ và tên</th>
                    <th style='width:14%;'>Cấp bậc</th>
                    <th style='width:18%;'>Quân hàm,<br/>H.hàm, H.vị</th>
                    <th style='width:20%;'>Bộ môn</th>
                    <th style='width:14%;'>Khoa (Viện, TT)</th>
                </tr>
            </thead>
            <tbody>");

        int cbRows = Math.Max(2, cbs.Count);
        for (int i = 0; i < cbRows; i++)
        {
            if (i < cbs.Count)
            {
                var c = cbs[i];
                string hdTag = (string)c.LoaiHuongDan == "Chính" ? "HD1" : $"HD{i + 1}";
                string hhHv = string.Join(".", new[] { (string?)c.HocHam, (string?)c.HocVi }.Where(s => !string.IsNullOrWhiteSpace(s)));
                sb.AppendLine($@"<tr>
                    <td class='ta-c'>{i + 1}</td>
                    <td>{DocumentExportHelper.H($"{c.HoTen} – {hdTag}")}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(c.CapBac)}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(hhHv)}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(c.TenBoMon)}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(c.MaKhoa ?? pdk.MaDonVi)}</td>
                </tr>");
            }
            else
            {
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td></tr>");
            }
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<div class='doc-section-heading'>III. THÔNG TIN HỌC VIÊN (SINH VIÊN) THỰC HIỆN</div>");
        sb.AppendLine(@"<table class='grid fs-13'>
            <thead>
                <tr>
                    <th style='width:6%;'>TT</th>
                    <th style='width:31%;'>Họ và tên</th>
                    <th style='width:17%;'>Lớp</th>
                    <th style='width:16%;'>Đại đội</th>
                    <th style='width:18%;'>Tiểu đoàn</th>
                    <th style='width:12%;'>Điểm<br/>TBC</th>
                </tr>
            </thead>
            <tbody>");

        int hvRows = Math.Max(5, hvs.Count);
        for (int i = 0; i < hvRows; i++)
        {
            if (i < hvs.Count)
            {
                var h = hvs[i];
                string suffix = (string)h.VaiTro == "Chủ trì" ? " - CT" : "";
                sb.AppendLine($@"<tr>
                    <td class='ta-c'>{i + 1}</td>
                    <td>{DocumentExportHelper.H($"{h.HoTen}{suffix}")}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(h.TenLop)}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(h.TenDaiDoi)}</td>
                    <td class='ta-c'>{DocumentExportHelper.H(h.TenTieuDoan)}</td>
                    <td class='ta-c'>{DocumentExportHelper.FormatVnNumber((decimal)h.DiemTBC, 2)}</td>
                </tr>");
            }
            else
            {
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td><td>&nbsp;</td></tr>");
            }
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine(@"<table class='sig-table' style='margin-top:14pt;'>
            <tr>
                <td style='width:25%;text-align:center;' class='fs-12 fw-b'>CÁN BỘ HƯỚNG DẪN<div class='sig-space'></div></td>
                <td style='width:25%;text-align:center;' class='fs-12 fw-b'>CHỈ HUY KHOA (VIỆN, TT)<div class='sig-space'></div></td>
                <td style='width:25%;text-align:center;' class='fs-12 fw-b'>CHỈ HUY ĐƠN VỊ<div class='sig-space'></div></td>
                <td style='width:25%;text-align:center;' class='fs-12 fw-b'>HỌC VIÊN (SINH VIÊN)<div class='sig-space'></div></td>
            </tr>
        </table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Phiếu đăng ký đề tài {soPhieuDK}",
            $"BM03-Phieu-dang-ky-{soPhieuDK}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "2.5cm 1.5cm 2cm 2.23cm");
        return Content(html, "text/html; charset=utf-8");
    }

    [HttpGet("decisions")]
    public async Task<IActionResult> GetApprovalDecisions()
    {
        using var conn = _db.CreateConnection();
        var list = await conn.QueryAsync<dynamic>(@"
            SELECT qd.*, (SELECT COUNT(1) FROM DeTai dt WHERE dt.SoQDPheDuyet = qd.SoQD) AS SoDeTaiPheDuyet
            FROM QDPheDuyet qd ORDER BY qd.NgayKy DESC");
        return Ok(list);
    }

    // Xuất Quyết định phê duyệt danh mục đề tài (Mặt dọc + Phụ lục ngang khớp 100% mẫu 5587/QĐ-HV)
    [HttpGet("decisions/{*soQD}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportApprovalDecision(string soQD)
    {
        soQD = Uri.UnescapeDataString(soQD);
        using var conn = _db.CreateConnection();
        var qd = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM QDPheDuyet WHERE SoQD = @So", new { So = soQD });
        if (qd == null) return NotFound("Không tìm thấy quyết định.");

        var topics = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MucTieu, dt.NoiDung, dt.SanPhamDuKien,
                   dt.MaNamHoc, dt.MaDonVi, dv.TenDonVi
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE dt.SoQDPheDuyet = @So
            ORDER BY dt.MaDonVi, dt.MaDeTai",
            new { So = soQD }
        )).ToList();

        var members = (await conn.QueryAsync<dynamic>(@"
            SELECT tv.IdDeTai, tv.VaiTro, hv.HoTen, v.TenLop, v.TenDaiDoi, v.TenTieuDoan,
                   ISNULL(hs.DiemTBC, 0) AS DiemTBC
            FROM ThanhVienDeTai tv
            JOIN DeTai dt ON dt.IdDeTai = tv.IdDeTai
            JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
            LEFT JOIN HoSoHocTap hs ON hs.MaHocVien = tv.MaHocVien AND hs.MaNamHoc = dt.MaNamHoc
            WHERE dt.SoQDPheDuyet = @So
            ORDER BY CASE WHEN tv.VaiTro = N'Chủ trì' THEN 0 ELSE 1 END, tv.MaHocVien",
            new { So = soQD }
        )).ToList();

        var advisors = (await conn.QueryAsync<dynamic>(@"
            SELECT hd.IdDeTai, hd.LoaiHuongDan, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi
            FROM HuongDanDeTai hd
            JOIN DeTai dt ON dt.IdDeTai = hd.IdDeTai
            JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo
            WHERE dt.SoQDPheDuyet = @So
            ORDER BY CASE WHEN hd.LoaiHuongDan = N'Chính' THEN 0 ELSE 1 END, cb.MaCanBo",
            new { So = soQD }
        )).ToList();

        DateTime ngayKy = (DateTime)qd.NgayKy;
        string maNamHoc = topics.FirstOrDefault()?.MaNamHoc?.ToString() ?? "2025-2026";
        var byUnit = topics.GroupBy(t => new { MaDonVi = (string)t.MaDonVi, TenDonVi = (string)t.TenDonVi }).ToList();

        var sb = new StringBuilder();

        // Phân đoạn 1: Quyết định hành chính (A4 dọc)
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("BỘ QUỐC PHÒNG", "HỌC VIỆN KỸ THUẬT QUÂN SỰ", soQD, ngayKy));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "QUYẾT ĐỊNH",
            $"Về việc phê duyệt Danh mục đề tài NCKH của học viên thực hiện trong năm học {maNamHoc}"));
        sb.AppendLine("<div class='doc-authority-center'>GIÁM ĐỐC HỌC VIỆN KỸ THUẬT QUÂN SỰ</div>");
        sb.AppendLine("<p class='doc-p italic'>Căn cứ Quyết định số 4640/QĐ-BQP ngày 26/12/2023 của Bộ trưởng Bộ Quốc phòng quy định chức năng, nhiệm vụ, quyền hạn và mối quan hệ công tác của Học viện Kỹ thuật quân sự;</p>");
        sb.AppendLine("<p class='doc-p italic'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về hoạt động nghiên cứu khoa học của học viên, sinh viên trong Học viện Kỹ thuật quân sự;</p>");
        sb.AppendLine("<p class='doc-p italic'>Theo đề nghị của đồng chí Trưởng phòng Khoa học quân sự.</p>");
        sb.AppendLine("<div class='doc-authority-center'>QUYẾT ĐỊNH:</div>");

        sb.AppendLine($"<p class='doc-p'><b>Điều 1.</b> Phê duyệt Danh mục gồm <b>{topics.Count:D2}</b> đề tài nghiên cứu khoa học của học viên, sinh viên thực hiện trong năm học {DocumentExportHelper.H(maNamHoc)}, cụ thể như sau:</p>");
        int unitIdx = 1;
        foreach (var grp in byUnit)
        {
            sb.AppendLine($"<p class='doc-p'>{unitIdx++}. {DocumentExportHelper.H(grp.Key.TenDonVi)}: <b>{grp.Count():D2}</b> đề tài;</p>");
        }
        sb.AppendLine("<p class='doc-p center italic'>(Chi tiết tại Phụ lục kèm theo)</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 2.</b> Trách nhiệm của cá nhân, đơn vị liên quan: Các Khoa, Viện, Trung tâm chủ trì hướng dẫn, các đơn vị quản lý học viên và các cán bộ hướng dẫn có trách nhiệm đôn đốc, tạo điều kiện để học viên thực hiện đề tài đúng tiến độ, bảo đảm chất lượng khoa học và quy định bảo mật.</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 3.</b> Quyết định này có hiệu lực thi hành kể từ ngày ký. Trưởng phòng Khoa học quân sự, Thủ trưởng các cơ quan, đơn vị liên quan và các cá nhân có tên tại Điều 1 chịu trách nhiệm thi hành Quyết định này./.</p>");

        sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
            new[]
            {
                "Như Điều 3;",
                "Ban Giám đốc Học viện (để b/c);",
                "Các khoa, viện, trung tâm;",
                "Các đơn vị quản lý học viên;",
                "Lưu: VT, P6."
            },
            "KT. GIÁM ĐỐC<br/>PHÓ GIÁM ĐỐC",
            (string)qd.NguoiKy));
        sb.AppendLine("</section>");

        // Phân đoạn 2: Phụ lục danh mục đề tài (A4 ngang)
        sb.AppendLine("<section class='doc-section landscape'>");
        sb.AppendLine("<div class='doc-title-block'>");
        sb.AppendLine("<div class='doc-title-main'>Phụ lục</div>");
        sb.AppendLine($"<div class='doc-title-sub'>DANH MỤC ĐỀ TÀI NCKH CỦA HỌC VIÊN THỰC HIỆN TRONG NĂM HỌC {DocumentExportHelper.H(maNamHoc)}</div>");
        sb.AppendLine($"<div class='fs-13 fs-i' style='margin-top:2pt;'>(Kèm theo Quyết định số {DocumentExportHelper.H(soQD)} ngày {ngayKy:dd/MM/yyyy} của Học viện KTQS)</div>");
        sb.AppendLine("</div>");

        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:5%;'>TT</th>
                    <th style='width:22%;'>Tên đề tài</th>
                    <th style='width:35%;'>Thông tin đề tài (mục tiêu, nội dung, sản phẩm dự kiến)</th>
                    <th style='width:28%;'>Học viên thực hiện (đơn vị, điểm TBC), cán bộ hướng dẫn</th>
                    <th style='width:10%;'>Ghi chú<br/>(mã đề tài)</th>
                </tr>
            </thead>
            <tbody>");

        int stt = 1;
        int romanIdx = 1;
        foreach (var grp in byUnit)
        {
            sb.AppendLine($"<tr class='sum-row'><td colspan='5' class='ta-l'>{DocumentExportHelper.ToRoman(romanIdx++)}. {DocumentExportHelper.H(grp.Key.TenDonVi.ToUpperInvariant())}</td></tr>");
            foreach (var t in grp)
            {
                int idDt = (int)t.IdDeTai;
                var hvs = members.Where(m => (int)m.IdDeTai == idDt).ToList();
                var cbs = advisors.Where(c => (int)c.IdDeTai == idDt).ToList();

                var hvHtml = new StringBuilder("<div><b>Học viên thực hiện:</b></div>");
                foreach (var hv in hvs)
                {
                    string ct = (string)hv.VaiTro == "Chủ trì" ? " - CT" : "";
                    string donViHv = string.Join("/", new[] { (string?)hv.TenLop, (string?)hv.TenDaiDoi, (string?)hv.TenTieuDoan }.Where(x => !string.IsNullOrWhiteSpace(x)));
                    string tbc = (decimal)hv.DiemTBC > 0 ? $", TBC: {DocumentExportHelper.FormatVnNumber((decimal)hv.DiemTBC, 2)}" : "";
                    hvHtml.AppendLine($"<div>- {DocumentExportHelper.H(hv.HoTen)}{ct} ({DocumentExportHelper.H(donViHv)}{tbc})</div>");
                }
                hvHtml.AppendLine("<div style='margin-top:3pt;'><b>Cán bộ hướng dẫn:</b></div>");
                foreach (var cb in cbs)
                {
                    string hhHv = string.Join(".", new[] { (string?)cb.HocHam, (string?)cb.HocVi }.Where(x => !string.IsNullOrWhiteSpace(x)));
                    string prefix = string.IsNullOrWhiteSpace(hhHv) ? "" : $"{hhHv} ";
                    hvHtml.AppendLine($"<div>- {DocumentExportHelper.H(prefix + (string)cb.HoTen)} ({DocumentExportHelper.H(grp.Key.MaDonVi)})</div>");
                }

                sb.AppendLine($@"<tr>
                    <td class='ta-c'>{stt++}</td>
                    <td class='ta-j'>{DocumentExportHelper.H(t.TenDeTai)}</td>
                    <td class='ta-j'>
                        <div><b>Mục tiêu:</b> {DocumentExportHelper.H(t.MucTieu)}</div>
                        <div><b>Nội dung nghiên cứu:</b> {DocumentExportHelper.H(t.NoiDung)}</div>
                        <div><b>Sản phẩm dự kiến:</b> {DocumentExportHelper.H(t.SanPhamDuKien)}</div>
                    </td>
                    <td class='ta-l'>{hvHtml}</td>
                    <td class='ta-c fw-b'>{DocumentExportHelper.H(t.MaDeTai)}</td>
                </tr>");
            }
        }
        sb.AppendLine("</tbody></table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Quyết định phê duyệt {soQD}",
            $"QD-Phe-duyet-{soQD.Replace('/', '-')}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "2.5cm 1.5cm 2cm 3cm",
            landscapeMargins: "2.5cm 1.5cm 2cm 2.5cm");
        return Content(html, "text/html; charset=utf-8");
    }
}
