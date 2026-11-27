using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public class NopPhieuTienDoRequest
{
    public int IdDeTai { get; set; }
    public int Dot { get; set; } = 1;
    public string NoiDungDaLam { get; set; } = "";
    public string KeHoachTiep { get; set; } = "";
    public int PhanTramKhoiLuong { get; set; }
    public string? DeNghiDieuChinh { get; set; }
    public string? LoaiDieuChinhDeNghi { get; set; }
}

public record XacNhanTienDoCBHDRequest(int PhanTramKhoiLuong, string NhanXetCBHD);

public class DongDieuChinhInput
{
    public int IdDeTai { get; set; }
    public string LoaiDieuChinh { get; set; } = "";
    public string? NoiDungCu { get; set; }
    public string NoiDungMoi { get; set; } = "";
}

public class LapQDDieuChinhRequest
{
    public string SoQD { get; set; } = "";
    public DateTime NgayKy { get; set; } = DateTime.Today;
    public string NguoiKy { get; set; } = "Thiếu tướng Phan Văn Hùng";
    public string MaNamHoc { get; set; } = "2025-2026";
    public int DotApDung { get; set; } = 1;
    public List<DongDieuChinhInput> ChiTiet { get; set; } = new();
}

[ApiController]
[Route("api/m2")]
[Authorize]
public class M2_TienDoController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly RuleEngineService _rules;
    private readonly ControlServices _control;

    public M2_TienDoController(DbHelper db, RuleEngineService rules, ControlServices control)
    {
        _db = db;
        _rules = rules;
        _control = control;
    }

    // 1. Bảng theo dõi & báo cáo tiến độ tổng hợp (khớp 100% Hình 4.6: tổng hợp theo Khoa/Viện hoặc lọc theo Tiểu đoàn)
    [HttpGet("summary")]
    public async Task<IActionResult> GetProgressSummary(
        [FromQuery] string maNamHoc = "2025-2026",
        [FromQuery] int dot = 1,
        [FromQuery] string cheDoXem = "khoa")
    {
        var thamSo = await _rules.LayThamSoNamHocAsync(maNamHoc);
        int nguong = dot == 1 ? thamSo.NguongTienDo1 : thamSo.NguongTienDo2;

        using var conn = _db.CreateConnection();
        IEnumerable<dynamic> rows;

        if (cheDoXem == "tieudoan")
        {
            rows = await conn.QueryAsync<dynamic>(@"
                SELECT td.MaDonVi, td.TenDonVi AS TenDonViHienThi,
                       COUNT(DISTINCT dt.IdDeTai) AS SoDeTai,
                       COUNT(DISTINCT ptd.IdDeTai) AS DaNop,
                       COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong >= @Nguong THEN ptd.IdDeTai END) AS DatNguong,
                       COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong < @Nguong THEN ptd.IdDeTai END) AS DuoiNguong,
                       COUNT(DISTINCT CASE WHEN (ptd.DeNghiDieuChinh IS NOT NULL AND LTRIM(RTRIM(ptd.DeNghiDieuChinh)) <> '') OR ctdc.IdDeTai IS NOT NULL THEN dt.IdDeTai END) AS DeNghiDieuChinh
                FROM DonVi td
                LEFT JOIN VW_HocVien_PhanCapDonVi v ON v.MaTieuDoan = td.MaDonVi
                LEFT JOIN ThanhVienDeTai tv ON tv.MaHocVien = v.MaHocVien AND tv.VaiTro = N'Chủ trì'
                LEFT JOIN DeTai dt ON dt.IdDeTai = tv.IdDeTai AND dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
                LEFT JOIN PhieuTienDo ptd ON ptd.IdDeTai = dt.IdDeTai AND ptd.Dot = @Dot
                LEFT JOIN CTDieuChinh ctdc ON ctdc.IdDeTai = dt.IdDeTai
                WHERE td.LoaiDonVi IN (N'Tiểu đoàn', N'Hệ')
                GROUP BY td.MaDonVi, td.TenDonVi
                ORDER BY td.MaDonVi",
                new { MaNamHoc = maNamHoc, Dot = dot, Nguong = nguong }
            );
        }
        else
        {
            rows = await conn.QueryAsync<dynamic>(@"
                SELECT dv.MaDonVi, (dv.MaDonVi + N' – ' + dv.TenDonVi) AS TenDonViHienThi,
                       COUNT(DISTINCT dt.IdDeTai) AS SoDeTai,
                       COUNT(DISTINCT ptd.IdDeTai) AS DaNop,
                       COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong >= @Nguong THEN ptd.IdDeTai END) AS DatNguong,
                       COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong < @Nguong THEN ptd.IdDeTai END) AS DuoiNguong,
                       COUNT(DISTINCT CASE WHEN (ptd.DeNghiDieuChinh IS NOT NULL AND LTRIM(RTRIM(ptd.DeNghiDieuChinh)) <> '') OR ctdc.IdDeTai IS NOT NULL THEN dt.IdDeTai END) AS DeNghiDieuChinh
                FROM DonVi dv
                LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
                LEFT JOIN PhieuTienDo ptd ON ptd.IdDeTai = dt.IdDeTai AND ptd.Dot = @Dot
                LEFT JOIN CTDieuChinh ctdc ON ctdc.IdDeTai = dt.IdDeTai
                WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
                GROUP BY dv.MaDonVi, dv.TenDonVi
                ORDER BY dv.MaDonVi",
                new { MaNamHoc = maNamHoc, Dot = dot, Nguong = nguong }
            );
        }

        var list = rows.ToList();

        // Dòng "Cộng toàn Học viện" tính trực tiếp từ CSDL (nguyên tắc mục 4.4.1 & Hình 4.6)
        var congToanHocVien = new
        {
            SoDeTai = list.Sum(x => (int)x.SoDeTai),
            DaNop = list.Sum(x => (int)x.DaNop),
            DatNguong = list.Sum(x => (int)x.DatNguong),
            DuoiNguong = list.Sum(x => (int)x.DuoiNguong),
            DeNghiDieuChinh = list.Sum(x => (int)x.DeNghiDieuChinh)
        };

        return Ok(new
        {
            MaNamHoc = maNamHoc,
            Dot = dot,
            NguongPhanTram = nguong,
            HanNopGoiY = dot == 1 ? $"15/12/{maNamHoc.Substring(0, 4)}" : $"15/03/{maNamHoc.Substring(5, 4)}",
            DanhSachDonVi = list,
            CongToanHocVien = congToanHocVien
        });
    }

    // 2. Drill-down danh sách đề tài chi tiết khi bấm vào bất kỳ con số nào trên Bảng theo dõi tiến độ (Hình 4.6)
    [HttpGet("drilldown")]
    public async Task<IActionResult> GetProgressDrilldown(
        [FromQuery] string maNamHoc = "2025-2026",
        [FromQuery] int dot = 1,
        [FromQuery] string? maDonVi = null,
        [FromQuery] string loaiLoc = "all") // all | danop | dat | duoinguong | dieuchinh | chuanop
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        var thamSo = await _rules.LayThamSoNamHocAsync(maNamHoc);
        int nguong = dot == 1 ? thamSo.NguongTienDo1 : thamSo.NguongTienDo2;

        using var conn = _db.CreateConnection();
        var all = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi, dv.TenDonVi, dt.TrangThai,
                   ptd.SoPhieuTD, ptd.NgayNop, ptd.NoiDungDaLam, ptd.KeHoachTiep,
                   ptd.PhanTramKhoiLuong, ptd.NhanXetCBHD, ptd.DeNghiDieuChinh, ptd.KetQuaKiemTra,
                   ISNULL(ptd.DaXacNhanCBHD, 0) AS DaXacNhanCBHD, ptd.NgayXacNhanCBHD,
                   (SELECT TOP 1 hv.HoTen FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai AND tv.VaiTro = N'Chủ trì') AS ChuTri,
                   (SELECT TOP 1 cb.HoTen FROM HuongDanDeTai hd JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo WHERE hd.IdDeTai = dt.IdDeTai AND hd.LoaiHuongDan = N'Chính') AS CBHDChinh,
                   (SELECT TOP 1 hd.MaCanBo FROM HuongDanDeTai hd WHERE hd.IdDeTai = dt.IdDeTai AND hd.LoaiHuongDan = N'Chính') AS MaCBHDChinh,
                   (SELECT TOP 1 ctdc.LoaiDieuChinh FROM CTDieuChinh ctdc WHERE ctdc.IdDeTai = dt.IdDeTai) AS DaDieuChinh
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN PhieuTienDo ptd ON ptd.IdDeTai = dt.IdDeTai AND ptd.Dot = @Dot
            WHERE dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
            ORDER BY dt.MaDonVi, dt.MaDeTai",
            new { MaNamHoc = maNamHoc, Dot = dot }
        )).ToList();

        // Lọc theo quyền hạn & phạm vi đơn vị của từng vai trò (mục 4.3)
        if (user.MaVaiTro == "HV" && !string.IsNullOrEmpty(user.MaHocVien))
        {
            var myTopics = (await conn.QueryAsync<int>(
                "SELECT IdDeTai FROM ThanhVienDeTai WHERE MaHocVien = @Hv",
                new { Hv = user.MaHocVien }
            )).ToHashSet();
            all = all.Where(x => myTopics.Contains((int)x.IdDeTai)).ToList();
        }
        else if (user.MaVaiTro == "CB" && !string.IsNullOrEmpty(user.MaCanBo))
        {
            var advTopics = (await conn.QueryAsync<int>(
                "SELECT IdDeTai FROM HuongDanDeTai WHERE MaCanBo = @Cb",
                new { Cb = user.MaCanBo }
            )).ToHashSet();
            all = all.Where(x => advTopics.Contains((int)x.IdDeTai)).ToList();
        }
        else if (user.MaVaiTro == "TK")
        {
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);
            all = all.Where(x => phamVi.Contains((string)x.MaDonVi)).ToList();
        }
        else if (user.MaVaiTro == "TD")
        {
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);
            var tdTopics = (await conn.QueryAsync<int>(@"
                SELECT DISTINCT tv.IdDeTai FROM ThanhVienDeTai tv
                JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
                WHERE v.MaTieuDoan IN @PhamVi OR v.MaLop IN @PhamVi",
                new { PhamVi = phamVi }
            )).ToHashSet();
            all = all.Where(x => tdTopics.Contains((int)x.IdDeTai)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(maDonVi))
        {
            all = all.Where(x => (string)x.MaDonVi == maDonVi).ToList();
        }

        all = loaiLoc switch
        {
            "danop" => all.Where(x => x.SoPhieuTD != null).ToList(),
            "chuanop" => all.Where(x => x.SoPhieuTD == null).ToList(),
            "dat" => all.Where(x => x.PhanTramKhoiLuong != null && (int)x.PhanTramKhoiLuong >= nguong).ToList(),
            "duoinguong" => all.Where(x => x.PhanTramKhoiLuong != null && (int)x.PhanTramKhoiLuong < nguong).ToList(),
            "dieuchinh" => all.Where(x => !string.IsNullOrWhiteSpace(x.DeNghiDieuChinh as string) || x.DaDieuChinh != null).ToList(),
            _ => all
        };

        return Ok(new { Nguong = nguong, DanhSach = all });
    }

    // 3. Học viên nộp Phiếu báo cáo tiến độ đợt 1 / đợt 2
    [HttpPost("progress")]
    [Authorize(Roles = "HV,QL")]
    public async Task<IActionResult> SubmitProgress([FromBody] NopPhieuTienDoRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var dt = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM DeTai WHERE IdDeTai = @Id", new { Id = req.IdDeTai });
        if (dt == null) return NotFound(new { message = "Không tìm thấy đề tài." });

        if (user.MaVaiTro == "HV")
        {
            int isMember = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM ThanhVienDeTai WHERE IdDeTai = @Id AND MaHocVien = @Hv",
                new { Id = req.IdDeTai, Hv = user.MaHocVien ?? "" }
            );
            if (isMember == 0)
                return StatusCode(403, new { message = "Học viên chỉ được nộp báo cáo tiến độ cho đề tài mình tham gia." });
        }

        string maNamHoc = (string)dt.MaNamHoc;
        string moc = req.Dot == 1 ? "CHOT_TIEN_DO_1" : "CHOT_TIEN_DO_2";
        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(maNamHoc, moc);
        if (locked) return StatusCode(423, new { message = lockMsg });

        var (ketQuaNguong, hopLeDc, thongBaoR6) = await _rules.KiemTraTienDoAsync(maNamHoc, req.Dot, req.PhanTramKhoiLuong, req.LoaiDieuChinhDeNghi);
        if (!hopLeDc) return BadRequest(new { message = thongBaoR6 });

        var existing = await conn.QueryFirstOrDefaultAsync<dynamic>(
            "SELECT SoPhieuTD FROM PhieuTienDo WHERE IdDeTai = @Id AND Dot = @Dot",
            new { Id = req.IdDeTai, req.Dot }
        );

        string soPhieu;
        if (existing == null)
        {
            soPhieu = $"PTD-{maNamHoc.Substring(2, 2)}-D{req.Dot}-{req.IdDeTai}";
            await conn.ExecuteAsync(@"
                INSERT INTO PhieuTienDo (
                    SoPhieuTD, Dot, NgayNop, NoiDungDaLam, KeHoachTiep, PhanTramKhoiLuong,
                    DeNghiDieuChinh, KetQuaKiemTra, IdDeTai, DaXacNhanCBHD, NguoiTao, NgayTao
                ) VALUES (
                    @SoPhieuTD, @Dot, CAST(SYSDATETIME() AS DATE), @NoiDungDaLam, @KeHoachTiep, @PhanTramKhoiLuong,
                    @DeNghiDieuChinh, @KetQuaKiemTra, @IdDeTai, 0, @NguoiTao, SYSDATETIME()
                );",
                new
                {
                    SoPhieuTD = soPhieu,
                    req.Dot,
                    req.NoiDungDaLam,
                    req.KeHoachTiep,
                    req.PhanTramKhoiLuong,
                    req.DeNghiDieuChinh,
                    KetQuaKiemTra = ketQuaNguong,
                    req.IdDeTai,
                    NguoiTao = user.MaTaiKhoan
                }
            );
        }
        else
        {
            soPhieu = (string)existing.SoPhieuTD;
            await conn.ExecuteAsync(@"
                UPDATE PhieuTienDo
                SET NgayNop = CAST(SYSDATETIME() AS DATE),
                    NoiDungDaLam = @NoiDungDaLam,
                    KeHoachTiep = @KeHoachTiep,
                    PhanTramKhoiLuong = @PhanTramKhoiLuong,
                    DeNghiDieuChinh = @DeNghiDieuChinh,
                    KetQuaKiemTra = @KetQuaKiemTra,
                    DaXacNhanCBHD = 0,
                    NguoiSua = @NguoiSua,
                    ThoiGianSua = SYSDATETIME()
                WHERE SoPhieuTD = @SoPhieuTD;",
                new
                {
                    SoPhieuTD = soPhieu,
                    req.NoiDungDaLam,
                    req.KeHoachTiep,
                    req.PhanTramKhoiLuong,
                    req.DeNghiDieuChinh,
                    KetQuaKiemTra = ketQuaNguong,
                    NguoiSua = user.MaTaiKhoan
                }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "SUBMIT_PROGRESS", "PhieuTienDo", soPhieu, null, req);
        return Ok(new { SoPhieuTD = soPhieu, KetQuaKiemTra = ketQuaNguong, message = $"Đã lưu phiếu tiến độ {soPhieu}. {thongBaoR6}" });
    }

    // 4. Cán bộ hướng dẫn xác nhận trực tuyến % khối lượng & nhận xét bằng tài khoản cá nhân (mục 4.1.1 & 4.2.1a)
    [HttpPost("progress/{soPhieuTD}/confirm-cbhd")]
    [Authorize(Roles = "CB,QL")]
    public async Task<IActionResult> ConfirmProgressByAdvisor(string soPhieuTD, [FromBody] XacNhanTienDoCBHDRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        var ptd = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT ptd.*, dt.MaNamHoc FROM PhieuTienDo ptd
            JOIN DeTai dt ON dt.IdDeTai = ptd.IdDeTai
            WHERE ptd.SoPhieuTD = @So",
            new { So = soPhieuTD }
        );
        if (ptd == null) return NotFound(new { message = "Không tìm thấy phiếu tiến độ." });

        if (user.MaVaiTro == "CB")
        {
            int isAdvisor = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM HuongDanDeTai WHERE IdDeTai = @Id AND MaCanBo = @Cb",
                new { Id = (int)ptd.IdDeTai, Cb = user.MaCanBo ?? "" }
            );
            if (isAdvisor == 0)
                return StatusCode(403, new { message = "Cán bộ chỉ được xác nhận tiến độ cho đề tài do mình trực tiếp hướng dẫn." });
        }

        var (ketQuaNguong, _, thongBao) = await _rules.KiemTraTienDoAsync((string)ptd.MaNamHoc, (int)ptd.Dot, req.PhanTramKhoiLuong, null);

        await conn.ExecuteAsync(@"
            UPDATE PhieuTienDo
            SET PhanTramKhoiLuong = @PhanTram,
                NhanXetCBHD = @NhanXet,
                KetQuaKiemTra = @KetQua,
                DaXacNhanCBHD = 1,
                NgayXacNhanCBHD = SYSDATETIME(),
                NguoiSua = @NguoiSua,
                ThoiGianSua = SYSDATETIME()
            WHERE SoPhieuTD = @So",
            new { PhanTram = req.PhanTramKhoiLuong, NhanXet = req.NhanXetCBHD, KetQua = ketQuaNguong, NguoiSua = user.MaTaiKhoan, So = soPhieuTD }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "CONFIRM_PROGRESS_CBHD", "PhieuTienDo", soPhieuTD, null, new { req.PhanTramKhoiLuong, req.NhanXetCBHD });
        return Ok(new { message = $"Đã xác nhận phiếu tiến độ {soPhieuTD}. {thongBao}" });
    }

    // 5. Danh sách & Lập Quyết định điều chỉnh đề tài (kiểm tra chặt loại điều chỉnh theo đợt R6)
    [HttpGet("adjustments")]
    public async Task<IActionResult> GetAdjustments()
    {
        using var conn = _db.CreateConnection();
        var qds = await conn.QueryAsync<dynamic>("SELECT * FROM QDDieuChinh ORDER BY NgayKy DESC");
        var details = await conn.QueryAsync<dynamic>(@"
            SELECT ct.*, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi
            FROM CTDieuChinh ct JOIN DeTai dt ON dt.IdDeTai = ct.IdDeTai");
        return Ok(new { QuyetDinh = qds, ChiTiet = details });
    }

    [HttpPost("adjustments")]
    public async Task<IActionResult> CreateAdjustmentDecision([FromBody] LapQDDieuChinhRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return Forbid();

        foreach (var item in req.ChiTiet)
        {
            var (_, hopLe, msg) = await _rules.KiemTraTienDoAsync(req.MaNamHoc, req.DotApDung, 50, item.LoaiDieuChinh);
            if (!hopLe) return BadRequest(new { message = msg });
        }

        using var conn = _db.CreateConnection();
        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM QDDieuChinh WHERE SoQD = @So", new { So = req.SoQD.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO QDDieuChinh (SoQD, NgayKy, NguoiKy, NguoiTao, NgayTao)
                VALUES (@SoQD, @NgayKy, @NguoiKy, @NguoiTao, SYSDATETIME());",
                new { SoQD = req.SoQD.Trim(), req.NgayKy, req.NguoiKy, NguoiTao = user.MaTaiKhoan }
            );
        }

        foreach (var item in req.ChiTiet)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO CTDieuChinh (SoQD, IdDeTai, LoaiDieuChinh, NoiDungCu, NoiDungMoi, NguoiTao, NgayTao)
                VALUES (@SoQD, @IdDeTai, @LoaiDieuChinh, @NoiDungCu, @NoiDungMoi, @NguoiTao, SYSDATETIME());",
                new { SoQD = req.SoQD.Trim(), item.IdDeTai, item.LoaiDieuChinh, item.NoiDungCu, item.NoiDungMoi, NguoiTao = user.MaTaiKhoan }
            );

            // Nếu loại điều chỉnh là Dừng -> cập nhật trạng thái đề tài sang 'Dừng' (Từ điển dữ liệu mục 3.5)
            if (item.LoaiDieuChinh == "Dừng")
            {
                await conn.ExecuteAsync(
                    "UPDATE DeTai SET TrangThai = N'Dừng', NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME() WHERE IdDeTai = @Id",
                    new { NguoiSua = user.MaTaiKhoan, Id = item.IdDeTai }
                );
            }
            else if (item.LoaiDieuChinh == "Đổi tên, nội dung" && !string.IsNullOrWhiteSpace(item.NoiDungMoi))
            {
                await conn.ExecuteAsync(
                    "UPDATE DeTai SET TenDeTai = @TenMoi, NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME() WHERE IdDeTai = @Id",
                    new { TenMoi = item.NoiDungMoi, NguoiSua = user.MaTaiKhoan, Id = item.IdDeTai }
                );
            }
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "QDDieuChinh", req.SoQD, null, req);
        return Ok(new { message = $"Đã lưu Quyết định điều chỉnh {req.SoQD} ({req.ChiTiet.Count} nội dung)." });
    }

    // 6. Xuất Phiếu báo cáo tiến độ chuẩn BM08.KHQS.04
    [HttpGet("progress/{soPhieuTD}/export")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportProgressForm(string soPhieuTD)
    {
        soPhieuTD = Uri.UnescapeDataString(soPhieuTD);
        using var conn = _db.CreateConnection();
        var ptd = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT ptd.*, dt.MaDeTai, dt.TenDeTai, dt.MaNamHoc, dt.MaDonVi, dv.TenDonVi
            FROM PhieuTienDo ptd
            JOIN DeTai dt ON dt.IdDeTai = ptd.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE ptd.SoPhieuTD = @So",
            new { So = soPhieuTD }
        );
        if (ptd == null) return NotFound("Không tìm thấy phiếu báo cáo tiến độ.");

        int idDeTai = (int)ptd.IdDeTai;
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

        var chuTri = hvs.FirstOrDefault(x => (string)x.VaiTro == "Chủ trì") ?? hvs.FirstOrDefault();
        var thamGias = hvs.Where(x => x != chuTri).ToList();
        string tieuDoanHdr = chuTri?.TenTieuDoan?.ToString()?.ToUpperInvariant() ?? "TIỂU ĐOÀN 1";
        DateTime ngayNop = (DateTime)ptd.NgayNop;

        var cbLines = string.Join("<br/>", cbs.Select(c =>
        {
            string title = string.Join(" ", new[] { (string?)c.CapBac, (string?)c.HocHam, (string?)c.HocVi }.Where(x => !string.IsNullOrWhiteSpace(x)));
            return DocumentExportHelper.H($"{(string.IsNullOrWhiteSpace(title) ? "" : title + " ")}{c.HoTen} ({c.TenDonViCB ?? ptd.MaDonVi})");
        }));

        int thamGiaRows = Math.Max(3, thamGias.Count);
        int totalBodyRows = 3 + thamGiaRows; // A header + Chủ trì + B header + thamGiaRows

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildTwoColumnFormHeaderHtml(
            "HỌC VIỆN KỸ THUẬT QUÂN SỰ",
            tieuDoanHdr,
            $"<div>PHIẾU BÁO CÁO TIẾN ĐỘ LẦN {ptd.Dot}</div><div>ĐỀ TÀI NCKH CỦA HỌC VIÊN</div><div>NĂM HỌC {DocumentExportHelper.H(ptd.MaNamHoc)}</div>",
            rightFontPt: 14));

        sb.AppendLine($"<p class='doc-p no-indent'><b>1. Tên đề tài:</b> {DocumentExportHelper.H(ptd.TenDeTai)}</p>");
        sb.AppendLine($"<p class='doc-p no-indent'><b>Mã đề tài:</b> {DocumentExportHelper.H(ptd.MaDeTai)}</p>");
        sb.AppendLine("<p class='doc-p no-indent'><b>2. Danh sách học viên thực hiện và cán bộ hướng dẫn:</b></p>");

        sb.AppendLine(@"<table class='grid fs-13'>
            <thead>
                <tr>
                    <th style='width:7%;'>TT</th>
                    <th style='width:31%;'>Họ và tên</th>
                    <th style='width:27%;'>Đơn vị</th>
                    <th style='width:35%;'>Cán bộ hướng dẫn<br/><span style='font-weight:normal;font-style:italic;'>(Học hàm, học vị, Họ tên, đơn vị)</span></th>
                </tr>
            </thead>
            <tbody>");

        string chuTriUnit = chuTri != null
            ? string.Join(", ", new[] { (string?)chuTri.TenLop, (string?)chuTri.TenDaiDoi, (string?)chuTri.TenTieuDoan }.Where(x => !string.IsNullOrWhiteSpace(x)))
            : "";

        sb.AppendLine($@"<tr>
            <td class='ta-c fw-b'>A</td>
            <td class='fw-b'>Chủ trì đề tài</td>
            <td>&nbsp;</td>
            <td rowspan='{totalBodyRows}' style='vertical-align:middle;'>{cbLines}</td>
        </tr>");
        sb.AppendLine($@"<tr>
            <td class='ta-c'>1</td>
            <td>{DocumentExportHelper.H(chuTri?.HoTen)}</td>
            <td>{DocumentExportHelper.H(chuTriUnit)}</td>
        </tr>");
        sb.AppendLine("<tr><td class='ta-c fw-b'>B</td><td class='fw-b'>Tham gia đề tài</td><td>&nbsp;</td></tr>");

        for (int i = 0; i < thamGiaRows; i++)
        {
            if (i < thamGias.Count)
            {
                var tv = thamGias[i];
                string unit = string.Join(", ", new[] { (string?)tv.TenLop, (string?)tv.TenDaiDoi, (string?)tv.TenTieuDoan }.Where(x => !string.IsNullOrWhiteSpace(x)));
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>{DocumentExportHelper.H(tv.HoTen)}</td><td>{DocumentExportHelper.H(unit)}</td></tr>");
            }
            else
            {
                sb.AppendLine($"<tr><td class='ta-c'>{i + 1}</td><td>&nbsp;</td><td>&nbsp;</td></tr>");
            }
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine($"<p class='doc-p no-indent'><b>3. Khoa chủ quản:</b> {DocumentExportHelper.H(ptd.TenDonVi)}</p>");
        sb.AppendLine("<p class='doc-p no-indent'><b>4. Nội dung báo cáo tiến độ thực hiện đề tài:</b></p>");
        sb.AppendLine("<p class='doc-p no-indent'><b>4.1. Phần tự báo cáo của học viên:</b></p>");
        sb.AppendLine("<p class='doc-p no-indent'><b>4.1.1. Những nội dung đã thực hiện, sản phẩm hoàn thành:</b></p>");
        sb.AppendLine($"<p class='doc-p'>- {DocumentExportHelper.H(ptd.NoiDungDaLam)}</p>");
        sb.AppendLine("<p class='doc-p no-indent'><b>4.1.2. Kế hoạch thực hiện tiếp theo:</b></p>");
        sb.AppendLine($"<p class='doc-p'>- {DocumentExportHelper.H(ptd.KeHoachTiep)}</p>");
        if (!string.IsNullOrWhiteSpace(ptd.DeNghiDieuChinh as string))
        {
            sb.AppendLine($"<p class='doc-p'>- Đề nghị điều chỉnh: {DocumentExportHelper.H(ptd.DeNghiDieuChinh)}</p>");
        }
        sb.AppendLine("<p class='doc-p no-indent'><b>4.2. Nhận xét, đánh giá của cán bộ hướng dẫn:</b></p>");
        sb.AppendLine($"<p class='doc-p no-indent'>4.2.1. Đánh giá % khối lượng công việc đã hoàn thành: <b>{ptd.PhanTramKhoiLuong}%</b> ({DocumentExportHelper.H(ptd.KetQuaKiemTra)}).</p>");
        sb.AppendLine($"<p class='doc-p no-indent'>4.2.2. Khả năng hoàn thành của đề tài: {DocumentExportHelper.H(ptd.NhanXetCBHD ?? "Đảm bảo kế hoạch thực hiện đề tài.")}</p>");

        sb.AppendLine($"<div class='ta-r fs-14 fs-i' style='margin-top:10pt;'>{DocumentExportHelper.FormatDateLine(ngayNop, includeLocation: false)}</div>");
        sb.AppendLine($@"<table class='sig-table' style='margin-top:4pt;'>
            <tr>
                <td style='width:50%;text-align:center;'>
                    <div class='sig-authority'>XÁC NHẬN CỦA CÁN BỘ HƯỚNG DẪN</div>
                    <div class='sig-space'></div>
                    <div class='sig-name'>{DocumentExportHelper.H(cbs.FirstOrDefault()?.HoTen ?? "")}</div>
                </td>
                <td style='width:50%;text-align:center;'>
                    <div class='sig-authority'>HỌC VIÊN CHỦ TRÌ</div>
                    <div class='sig-space'></div>
                    <div class='sig-name'>{DocumentExportHelper.H(chuTri?.HoTen ?? "")}</div>
                </td>
            </tr>
        </table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Phiếu báo cáo tiến độ {soPhieuTD}",
            $"BM08-Phieu-tien-do-{soPhieuTD}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "2cm 1.5cm 2cm 2.5cm");
        return Content(html, "text/html; charset=utf-8");
    }

    // 7. Xuất Quyết định điều chỉnh đề tài chuẩn mẫu 77/QĐ-HV (Mặt dọc + Phụ lục ngang)
    [HttpGet("adjustments/export/{*soQD}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportAdjustmentDecision(string soQD)
    {
        soQD = Uri.UnescapeDataString(soQD);
        using var conn = _db.CreateConnection();
        var qd = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM QDDieuChinh WHERE SoQD = @So", new { So = soQD });
        if (qd == null) return NotFound("Không tìm thấy quyết định điều chỉnh.");

        var details = (await conn.QueryAsync<dynamic>(@"
            SELECT ct.*, dt.MaDeTai, dt.TenDeTai, dt.MaNamHoc, dt.MaDonVi, dv.TenDonVi,
                   (SELECT STRING_AGG(hv.HoTen, N', ') FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai) AS NhomHV,
                   (SELECT STRING_AGG(cb.HoTen, N', ') FROM HuongDanDeTai hd JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo WHERE hd.IdDeTai = dt.IdDeTai) AS NhomCB
            FROM CTDieuChinh ct
            JOIN DeTai dt ON dt.IdDeTai = ct.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE ct.SoQD = @So
            ORDER BY dt.MaDonVi, dt.MaDeTai",
            new { So = soQD }
        )).ToList();

        DateTime ngayKy = (DateTime)qd.NgayKy;
        string maNamHoc = details.FirstOrDefault()?.MaNamHoc?.ToString() ?? "2025-2026";
        int soDung = details.Count(x => (string)x.LoaiDieuChinh == "Dừng");
        int soDoiTen = details.Count(x => ((string)x.LoaiDieuChinh).Contains("tên") || ((string)x.LoaiDieuChinh).Contains("chính tả"));
        int soDoiTvCb = details.Count(x => ((string)x.LoaiDieuChinh).Contains("thành viên") || ((string)x.LoaiDieuChinh).Contains("CBHD"));
        int soBoSung = details.Count(x => ((string)x.LoaiDieuChinh).Contains("bổ sung"));

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("BỘ QUỐC PHÒNG", "HỌC VIỆN KỸ THUẬT QUÂN SỰ", soQD, ngayKy));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "QUYẾT ĐỊNH",
            "Dừng thực hiện, điều chỉnh và mở bổ sung",
            $"đề tài NCKH của học viên năm học {maNamHoc}"));
        sb.AppendLine("<div class='doc-authority-center'>GIÁM ĐỐC HỌC VIỆN KỸ THUẬT QUÂN SỰ</div>");
        sb.AppendLine("<p class='doc-p italic'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về hoạt động nghiên cứu khoa học của học viên, sinh viên;</p>");
        sb.AppendLine("<p class='doc-p italic'>Xét kết quả kiểm tra tiến độ thực hiện đề tài NCKH và đề nghị của đồng chí Trưởng phòng Khoa học quân sự.</p>");
        sb.AppendLine("<div class='doc-authority-center'>QUYẾT ĐỊNH:</div>");

        sb.AppendLine($"<p class='doc-p'><b>Điều 1.</b> Dừng thực hiện, điều chỉnh và mở bổ sung đề tài NCKH của học viên năm học {DocumentExportHelper.H(maNamHoc)}, cụ thể như sau:</p>");
        sb.AppendLine($"<p class='doc-p'>1. Dừng thực hiện đề tài: <b>{soDung:D2}</b> đề tài;</p>");
        sb.AppendLine($"<p class='doc-p'>2. Điều chỉnh tên, mục tiêu, nội dung nghiên cứu: <b>{soDoiTen:D2}</b> đề tài;</p>");
        sb.AppendLine($"<p class='doc-p'>3. Điều chỉnh, bổ sung cán bộ hướng dẫn, thành viên thực hiện: <b>{soDoiTvCb:D2}</b> đề tài;</p>");
        sb.AppendLine($"<p class='doc-p'>4. Mở bổ sung: <b>{soBoSung:D2}</b> đề tài.</p>");
        sb.AppendLine("<p class='doc-p center italic'>(Chi tiết tại Phụ lục kèm theo)</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 2.</b> Phòng Khoa học quân sự phối hợp với các Khoa, Viện, Trung tâm và đơn vị quản lý học viên cập nhật hồ sơ, tổ chức theo dõi và nghiệm thu theo nội dung đã điều chỉnh.</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 3.</b> Quyết định này có hiệu lực thi hành kể từ ngày ký. Trưởng phòng Khoa học quân sự và Thủ trưởng các đơn vị liên quan chịu trách nhiệm thi hành Quyết định này./.</p>");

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

        sb.AppendLine("<section class='doc-section landscape'>");
        sb.AppendLine("<div class='doc-title-block'>");
        sb.AppendLine("<div class='doc-title-main'>Phụ lục</div>");
        sb.AppendLine("<div class='doc-title-sub'>DANH MỤC ĐỀ TÀI NCKH DỪNG NGHIÊN CỨU, ĐIỀU CHỈNH VÀ MỞ BỔ SUNG</div>");
        sb.AppendLine($"<div class='fs-13 fs-i'>(Kèm theo Quyết định số {DocumentExportHelper.H(soQD)} ngày {ngayKy:dd/MM/yyyy} của Học viện KTQS)</div>");
        sb.AppendLine("</div>");

        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:5%;'>TT</th>
                    <th style='width:10%;'>Mã đề tài</th>
                    <th style='width:23%;'>Tên đề tài</th>
                    <th style='width:14%;'>Nội dung điều chỉnh</th>
                    <th style='width:16%;'>Nội dung cũ</th>
                    <th style='width:18%;'>Nội dung mới</th>
                    <th style='width:14%;'>Học viên thực hiện, cán bộ hướng dẫn</th>
                </tr>
            </thead>
            <tbody>");

        int stt = 1;
        foreach (var d in details)
        {
            sb.AppendLine($@"<tr>
                <td class='ta-c'>{stt++}</td>
                <td class='ta-c fw-b'>{DocumentExportHelper.H(d.MaDeTai)}</td>
                <td class='ta-j'>{DocumentExportHelper.H(d.TenDeTai)}</td>
                <td class='ta-c'>{DocumentExportHelper.H(d.LoaiDieuChinh)}</td>
                <td class='ta-j'>{DocumentExportHelper.H(d.NoiDungCu)}</td>
                <td class='ta-j'>{DocumentExportHelper.H(d.NoiDungMoi)}</td>
                <td>HV: {DocumentExportHelper.H(d.NhomHV)}<br/>CBHD: {DocumentExportHelper.H(d.NhomCB)} ({DocumentExportHelper.H(d.MaDonVi)})</td>
            </tr>");
        }
        sb.AppendLine("</tbody></table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Quyết định điều chỉnh {soQD}",
            $"QD-Dieu-chinh-{soQD.Replace('/', '-')}",
            sb.ToString(),
            defaultLandscape: false);
        return Content(html, "text/html; charset=utf-8");
    }
}
