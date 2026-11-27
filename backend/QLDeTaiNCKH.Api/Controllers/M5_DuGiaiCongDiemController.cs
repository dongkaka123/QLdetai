using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public class LapVBDeCuRequest
{
    public string SoVB { get; set; } = "";
    public DateTime NgayKy { get; set; } = DateTime.Today;
    public string NguoiKy { get; set; } = "Thiếu tướng Phan Văn Hùng";
    public string MaGiai { get; set; } = "TTST";
    public List<int> DanhSachIdDeTai { get; set; } = new();
}

public record DongKetQuaGiaiInput(int IdDeTai, string MaGiai, string MucGiai);

public class LuuKetQuaGiaiRequest
{
    public string SoVB { get; set; } = "";
    public DateTime NgayBanHanh { get; set; } = DateTime.Today;
    public List<DongKetQuaGiaiInput> ChiTiet { get; set; } = new();
}

public class NopDonCongDiemRequest
{
    public string MaHocVien { get; set; } = "";
    public string HocPhan { get; set; } = "";
    public string SoVBKetQua { get; set; } = "";
    public int IdDeTai { get; set; }
}

public class LapQDCongDiemRequest
{
    public string SoQD { get; set; } = "";
    public DateTime NgayKy { get; set; } = DateTime.Today;
    public string MaDonVi { get; set; } = "V4";
    public List<string> DanhSachSoDon { get; set; } = new();
}

[ApiController]
[Route("api/m5")]
[Authorize]
public class M5_DuGiaiCongDiemController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly RuleEngineService _rules;
    private readonly ControlServices _control;

    public M5_DuGiaiCongDiemController(DbHelper db, RuleEngineService rules, ControlServices control)
    {
        _db = db;
        _rules = rules;
        _control = control;
    }

    // 1. Lấy dữ liệu tổng hợp Dự giải & Cộng điểm học phần
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview()
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();

        var deTaiXuatSac = await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MaNamHoc, dt.MaDonVi, bb.DiemTrungBinh, bb.XepLoai
            FROM DeTai dt
            JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            WHERE bb.XepLoai = N'Xuất sắc'
            ORDER BY dt.MaNamHoc DESC, bb.DiemTrungBinh DESC");

        var giaiThuongs = await conn.QueryAsync<dynamic>("SELECT * FROM GiaiThuong");
        var mucGiais = await conn.QueryAsync<dynamic>("SELECT * FROM MucGiai ORDER BY MaGiai, DiemCong DESC");

        var vanBanDeCus = await conn.QueryAsync<dynamic>(@"
            SELECT vb.*, gt.TenGiai,
                   (SELECT STRING_AGG(CAST(dt.MaDeTai AS NVARCHAR(30)), N', ') FROM CTDeCu ct JOIN DeTai dt ON dt.IdDeTai = ct.IdDeTai WHERE ct.SoVB = vb.SoVB) AS DanhSachDeTai
            FROM VanBanDeCu vb
            JOIN GiaiThuong gt ON gt.MaGiai = vb.MaGiai
            ORDER BY vb.NgayKy DESC");

        var ketQuaGiais = await conn.QueryAsync<dynamic>(@"
            SELECT ct.SoVB, kq.NgayBanHanh, ct.IdDeTai, dt.MaDeTai, dt.TenDeTai,
                   ct.MaGiai, gt.TenGiai, ct.MucGiai, mg.DiemCong
            FROM CTKetQuaGiai ct
            JOIN KetQuaGiai kq ON kq.SoVB = ct.SoVB
            JOIN DeTai dt ON dt.IdDeTai = ct.IdDeTai
            JOIN GiaiThuong gt ON gt.MaGiai = ct.MaGiai
            JOIN MucGiai mg ON mg.MaGiai = ct.MaGiai AND mg.MucGiai = ct.MucGiai
            ORDER BY kq.NgayBanHanh DESC");

        var donCongDiems = (await conn.QueryAsync<dynamic>(@"
            SELECT d.*, hv.HoTen, v.TenLop, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi AS MaKhoaDeTai,
                   ct.MaGiai, ct.MucGiai, qd.NgayKy AS NgayKyQD, qd.NgayXacNhan
            FROM DonCongDiem d
            JOIN HocVien hv ON hv.MaHocVien = d.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = d.MaHocVien
            JOIN DeTai dt ON dt.IdDeTai = d.IdDeTai
            JOIN CTKetQuaGiai ct ON ct.SoVB = d.SoVBKetQua AND ct.IdDeTai = d.IdDeTai
            LEFT JOIN QDCongDiem qd ON qd.SoQD = d.SoQDCongDiem
            ORDER BY d.NgayNop DESC")).ToList();

        if (user.MaVaiTro == "HV" && !string.IsNullOrEmpty(user.MaHocVien))
        {
            donCongDiems = donCongDiems.Where(x => (string)x.MaHocVien == user.MaHocVien).ToList();
        }
        else if (user.MaVaiTro == "TK")
        {
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);
            donCongDiems = donCongDiems.Where(x => phamVi.Contains((string)x.MaKhoaDeTai)).ToList();
        }
        else if (user.MaVaiTro == "DT")
        {
            // Phòng Đào tạo chỉ xem các đơn đã có Quyết định cộng điểm được Phòng KHQS xác nhận (mục 4.3)
            donCongDiems = donCongDiems.Where(x => x.SoQDCongDiem != null && x.NgayXacNhan != null).ToList();
        }

        var qdCongDiems = await conn.QueryAsync<dynamic>(@"
            SELECT qd.*, dv.TenDonVi,
                   (SELECT COUNT(1) FROM DonCongDiem d WHERE d.SoQDCongDiem = qd.SoQD) AS SoDon
            FROM QDCongDiem qd
            JOIN DonVi dv ON dv.MaDonVi = qd.MaDonVi
            ORDER BY qd.NgayKy DESC");

        return Ok(new
        {
            DeTaiXuatSac = deTaiXuatSac,
            GiaiThuongs = giaiThuongs,
            MucGiais = mucGiais,
            VanBanDeCus = vanBanDeCus,
            KetQuaGiais = ketQuaGiais,
            DonCongDiems = donCongDiems,
            QDCongDiems = qdCongDiems
        });
    }

    // 2. Lập Văn bản đề cử đề tài dự giải (QL)
    [HttpPost("nominations")]
    [Authorize(Roles = "QL")]
    public async Task<IActionResult> CreateNomination([FromBody] LapVBDeCuRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM VanBanDeCu WHERE SoVB = @So", new { So = req.SoVB.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO VanBanDeCu (SoVB, NgayKy, NguoiKy, MaGiai, NguoiTao, NgayTao)
                VALUES (@SoVB, @NgayKy, @NguoiKy, @MaGiai, @NguoiTao, SYSDATETIME());",
                new { SoVB = req.SoVB.Trim(), req.NgayKy, req.NguoiKy, req.MaGiai, NguoiTao = user.MaTaiKhoan }
            );
        }

        foreach (int idDt in req.DanhSachIdDeTai)
        {
            await conn.ExecuteAsync(@"
                IF NOT EXISTS (SELECT 1 FROM CTDeCu WHERE SoVB = @So AND IdDeTai = @Id)
                INSERT INTO CTDeCu (SoVB, IdDeTai, NguoiTao, NgayTao) VALUES (@So, @Id, @User, SYSDATETIME());",
                new { So = req.SoVB.Trim(), Id = idDt, User = user.MaTaiKhoan }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "VanBanDeCu", req.SoVB, null, req);
        return Ok(new { message = $"Đã lập văn bản đề cử {req.SoVB} cho {req.DanhSachIdDeTai.Count} đề tài." });
    }

    // 3. Lưu Kết quả xét giải từ cơ quan ngoài Học viện (QL)
    [HttpPost("award-results")]
    [Authorize(Roles = "QL")]
    public async Task<IActionResult> SaveAwardResults([FromBody] LuuKetQuaGiaiRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM KetQuaGiai WHERE SoVB = @So", new { So = req.SoVB.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO KetQuaGiai (SoVB, NgayBanHanh, NguoiTao, NgayTao)
                VALUES (@SoVB, @NgayBanHanh, @NguoiTao, SYSDATETIME());",
                new { SoVB = req.SoVB.Trim(), req.NgayBanHanh, NguoiTao = user.MaTaiKhoan }
            );
        }

        foreach (var item in req.ChiTiet)
        {
            await conn.ExecuteAsync(@"
                IF NOT EXISTS (SELECT 1 FROM CTKetQuaGiai WHERE SoVB = @So AND IdDeTai = @Id)
                INSERT INTO CTKetQuaGiai (SoVB, IdDeTai, MaGiai, MucGiai, NguoiTao, NgayTao)
                VALUES (@So, @Id, @MaGiai, @MucGiai, @User, SYSDATETIME());",
                new { So = req.SoVB.Trim(), Id = item.IdDeTai, item.MaGiai, item.MucGiai, User = user.MaTaiKhoan }
            );
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "KetQuaGiai", req.SoVB, null, req);
        return Ok(new { message = $"Đã lưu kết quả xét giải {req.SoVB} ({req.ChiTiet.Count} đề tài đạt giải)." });
    }

    // 4. Học viên nộp Đơn đề nghị cộng điểm học phần (tự động kiểm tra R10 ngay khi nộp)
    [HttpPost("bonus-requests")]
    [Authorize(Roles = "HV,QL")]
    public async Task<IActionResult> SubmitBonusRequest([FromBody] NopDonCongDiemRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        string maHv = user.MaVaiTro == "HV"
            ? (user.MaHocVien ?? "")
            : (!string.IsNullOrWhiteSpace(req.MaHocVien) ? req.MaHocVien : (user.MaHocVien ?? ""));

        var (duCanCu, diemDuocHuong, _, thongBaoR10) = await _rules.TinhDiemCongHocPhanAsync(maHv, req.SoVBKetQua, req.IdDeTai);
        if (!duCanCu)
        {
            return BadRequest(new { message = thongBaoR10 });
        }

        using var conn = _db.CreateConnection();
        int cnt = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) + 10 FROM DonCongDiem");
        string soDon = $"DCD-25-{cnt:D2}";

        await conn.ExecuteAsync(@"
            INSERT INTO DonCongDiem (
                SoDon, NgayNop, HocPhan, KetQuaKiemTra, MaHocVien,
                SoVBKetQua, IdDeTai, SoQDCongDiem, DiemCong, NguoiTao, NgayTao
            ) VALUES (
                @SoDon, CAST(SYSDATETIME() AS DATE), @HocPhan, N'Đủ căn cứ', @MaHocVien,
                @SoVBKetQua, @IdDeTai, NULL, @DiemCong, @NguoiTao, SYSDATETIME()
            );",
            new
            {
                SoDon = soDon,
                req.HocPhan,
                MaHocVien = maHv,
                req.SoVBKetQua,
                req.IdDeTai,
                DiemCong = diemDuocHuong,
                NguoiTao = user.MaTaiKhoan
            }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "DonCongDiem", soDon, null, new { maHv, req.HocPhan, diemDuocHuong });
        return Ok(new { SoDon = soDon, DiemCongDuKien = diemDuocHuong, message = $"Đã nộp đơn {soDon}. {thongBaoR10}" });
    }

    // 5. Khoa lập Quyết định cộng điểm học phần theo lô (áp dụng trần R10 <= 10.0 điểm)
    [HttpPost("bonus-decisions")]
    [Authorize(Roles = "TK,QL")]
    public async Task<IActionResult> CreateBonusDecision([FromBody] LapQDCongDiemRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (req.DanhSachSoDon.Count == 0) return BadRequest(new { message = "Chọn ít nhất 1 đơn đề nghị cộng điểm." });

        using var conn = _db.CreateConnection();
        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM QDCongDiem WHERE SoQD = @So", new { So = req.SoQD.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO QDCongDiem (SoQD, NgayKy, NgayXacNhan, MaDonVi, NguoiTao, NgayTao)
                VALUES (@SoQD, @NgayKy, NULL, @MaDonVi, @NguoiTao, SYSDATETIME());",
                new { SoQD = req.SoQD.Trim(), req.NgayKy, req.MaDonVi, NguoiTao = user.MaTaiKhoan }
            );
        }

        int soDonDaDuyet = 0;
        foreach (string soDon in req.DanhSachSoDon)
        {
            var don = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM DonCongDiem WHERE SoDon = @So", new { So = soDon });
            if (don == null) continue;

            var (duCanCu, diemCong, _, _) = await _rules.TinhDiemCongHocPhanAsync((string)don.MaHocVien, (string)don.SoVBKetQua, (int)don.IdDeTai, soDon);
            if (!duCanCu) continue;

            await conn.ExecuteAsync(@"
                UPDATE DonCongDiem
                SET SoQDCongDiem = @SoQD, DiemCong = @DiemCong, NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
                WHERE SoDon = @SoDon",
                new { SoQD = req.SoQD.Trim(), DiemCong = diemCong, NguoiSua = user.MaTaiKhoan, SoDon = soDon }
            );
            soDonDaDuyet++;
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "QDCongDiem", req.SoQD, null, new { SoDonDuyet = soDonDaDuyet });
        return Ok(new { message = $"Khoa đã lập Quyết định cộng điểm {req.SoQD} cho {soDonDaDuyet} đơn (chờ Ban QLKHQS xác nhận)." });
    }

    // 6. Ban QLKHQS xác nhận Quyết định cộng điểm để gửi sang Phòng Đào tạo (tiến trình 1.19)
    [HttpPost("bonus-decisions/{*soQD}")]
    public async Task<IActionResult> ConfirmBonusDecision(string soQD)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return Forbid();

        soQD = Uri.UnescapeDataString(soQD);
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE QDCongDiem
            SET NgayXacNhan = CAST(SYSDATETIME() AS DATE), NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
            WHERE SoQD = @SoQD",
            new { NguoiSua = user.MaTaiKhoan, SoQD = soQD }
        );

        await _control.GuiThongBaoAsync("TK_DT01", $"Quyết định cộng điểm {soQD} đã xác nhận", $"Ban QLKHQS đã xác nhận Quyết định cộng điểm {soQD}, chuyển Phòng Đào tạo thực hiện.");
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "CONFIRM_BONUS_QD", "QDCongDiem", soQD, null, new { NgayXacNhan = DateTime.Today });
        return Ok(new { message = $"Ban QLKHQS đã xác nhận Quyết định cộng điểm {soQD} và chuyển thông tin tới Phòng Đào tạo." });
    }

    // 7. Xuất Văn bản đề cử đề tài tham dự giải thưởng ngoài Học viện
    [HttpGet("nominations/{*soVB}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportNominationDocument(string soVB)
    {
        soVB = Uri.UnescapeDataString(soVB);
        using var conn = _db.CreateConnection();
        var vb = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT vb.*, gt.TenGiai, gt.CoQuanXet
            FROM VanBanDeCu vb
            JOIN GiaiThuong gt ON gt.MaGiai = vb.MaGiai
            WHERE vb.SoVB = @So",
            new { So = soVB }
        );
        if (vb == null) return NotFound("Không tìm thấy văn bản đề cử dự giải.");

        var topics = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.MaDeTai, dt.TenDeTai, dv.TenDonVi,
                   (SELECT STRING_AGG(hv.HoTen + CASE WHEN tv.VaiTro = N'Chủ trì' THEN N' - CT' ELSE N'' END, N', ')
                    FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai) AS NhomHV,
                   (SELECT STRING_AGG(ISNULL(cb.HocVi + N' ', N'') + cb.HoTen, N', ')
                    FROM HuongDanDeTai hd JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo WHERE hd.IdDeTai = dt.IdDeTai) AS NhomCB
            FROM CTDeCu ct
            JOIN DeTai dt ON dt.IdDeTai = ct.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE ct.SoVB = @So
            ORDER BY dt.MaDeTai",
            new { So = soVB }
        )).ToList();

        DateTime ngayKy = (DateTime)vb.NgayKy;
        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("BỘ QUỐC PHÒNG", "HỌC VIỆN KỸ THUẬT QUÂN SỰ", soVB, ngayKy));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "VĂN BẢN ĐỀ CỬ DỰ GIẢI",
            $"Về việc cử công trình đề tài NCKH tham dự {vb.TenGiai}",
            withDividerLine: true));
        sb.AppendLine($"<p class='doc-p center fw-b'>Kính gửi: {DocumentExportHelper.H(vb.CoQuanXet)}</p>");
        sb.AppendLine($"<p class='doc-p'>Thực hiện Kế hoạch xét tặng {DocumentExportHelper.H(vb.TenGiai)}, trên cơ sở kết quả nghiệm thu và tuyển chọn các công trình nghiên cứu khoa học xuất sắc tiêu biểu của học viên, sinh viên, Học viện Kỹ thuật quân sự trân trọng đề cử <b>{topics.Count:D2}</b> đề tài tham dự giải thưởng như sau:</p>");

        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:6%;'>TT</th>
                    <th style='width:14%;'>Mã đề tài</th>
                    <th style='width:34%;'>Tên công trình đề tài</th>
                    <th style='width:24%;'>Nhóm học viên thực hiện</th>
                    <th style='width:22%;'>Cán bộ hướng dẫn &amp; Đơn vị</th>
                </tr>
            </thead>
            <tbody>");
        int stt = 1;
        foreach (var t in topics)
        {
            sb.AppendLine($@"<tr>
                <td class='ta-c'>{stt++}</td>
                <td class='ta-c fw-b'>{DocumentExportHelper.H(t.MaDeTai)}</td>
                <td class='ta-j'>{DocumentExportHelper.H(t.TenDeTai)}</td>
                <td>{DocumentExportHelper.H(t.NhomHV)}</td>
                <td>{DocumentExportHelper.H(t.NhomCB)} ({DocumentExportHelper.H(t.TenDonVi)})</td>
            </tr>");
        }
        sb.AppendLine("</tbody></table>");
        sb.AppendLine("<p class='doc-p'>Hồ sơ toàn văn các công trình đề tài được gửi kèm theo văn bản này. Học viện Kỹ thuật quân sự trân trọng đề nghị Ban Tổ chức xem xét, xét tặng giải thưởng theo quy định./.</p>");
        sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
            new[]
            {
                "Như trên;",
                "Ban Giám đốc Học viện (để b/c);",
                "Các khoa, viện có đề tài dự giải;",
                "Lưu: VT, P6."
            },
            "KT. GIÁM ĐỐC<br/>PHÓ GIÁM ĐỐC",
            (string)vb.NguoiKy));
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Văn bản đề cử dự giải {soVB}",
            $"VB-De-cu-{soVB.Replace('/', '-')}",
            sb.ToString(),
            defaultLandscape: false);
        return Content(html, "text/html; charset=utf-8");
    }

    // 8. Xuất Quyết định cộng điểm học phần của Khoa có xác nhận của Phòng KHQS gửi Phòng Đào tạo
    [HttpGet("bonus-decisions/export/{*soQD}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportBonusDecision(string soQD)
    {
        soQD = Uri.UnescapeDataString(soQD);
        using var conn = _db.CreateConnection();
        var qd = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
            SELECT qd.*, dv.TenDonVi, dv.LoaiDonVi
            FROM QDCongDiem qd
            JOIN DonVi dv ON dv.MaDonVi = qd.MaDonVi
            WHERE qd.SoQD = @So",
            new { So = soQD }
        );
        if (qd == null) return NotFound("Không tìm thấy quyết định cộng điểm.");

        var dons = (await conn.QueryAsync<dynamic>(@"
            SELECT d.SoDon, d.HocPhan, d.DiemCong, d.MaHocVien, hv.HoTen, v.TenLop,
                   dt.MaDeTai, dt.TenDeTai, ct.MucGiai, gt.TenGiai
            FROM DonCongDiem d
            JOIN HocVien hv ON hv.MaHocVien = d.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = d.MaHocVien
            JOIN DeTai dt ON dt.IdDeTai = d.IdDeTai
            JOIN CTKetQuaGiai ct ON ct.SoVB = d.SoVBKetQua AND ct.IdDeTai = d.IdDeTai
            JOIN GiaiThuong gt ON gt.MaGiai = ct.MaGiai
            WHERE d.SoQDCongDiem = @So
            ORDER BY d.SoDon",
            new { So = soQD }
        )).ToList();

        DateTime ngayKy = (DateTime)qd.NgayKy;
        string tenDonViUpper = ((string)qd.TenDonVi).ToUpperInvariant();
        string chucDanhKhoa = (string)qd.LoaiDonVi == "Viện" ? "VIỆN TRƯỞNG" : "CHỦ NHIỆM KHOA";
        string xacNhanKhqs = qd.NgayXacNhan != null
            ? $"Đã xác nhận ngày {((DateTime)qd.NgayXacNhan):dd/MM/yyyy}"
            : "(Chờ Phòng KHQS ký xác nhận)";

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("HỌC VIỆN KỸ THUẬT QUÂN SỰ", tenDonViUpper, soQD, ngayKy));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "QUYẾT ĐỊNH",
            "Về việc cộng điểm học phần cho học viên, sinh viên đạt giải thưởng KH&CN",
            withDividerLine: true));

        sb.AppendLine("<p class='doc-p italic'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về chế độ ưu tiên, cộng điểm học phần đối với học viên, sinh viên đạt giải thưởng nghiên cứu khoa học;</p>");
        sb.AppendLine($"<p class='doc-p'><b>Điều 1.</b> Công nhận cộng điểm kết thúc học phần cho <b>{dons.Count:D2}</b> học viên, sinh viên đạt giải thưởng KH&amp;CN theo danh sách dưới đây:</p>");

        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:6%;'>TT</th>
                    <th style='width:13%;'>Mã HV</th>
                    <th style='width:21%;'>Họ và tên</th>
                    <th style='width:13%;'>Lớp</th>
                    <th style='width:22%;'>Căn cứ giải đạt được</th>
                    <th style='width:15%;'>Học phần cộng điểm</th>
                    <th style='width:10%;'>Điểm cộng</th>
                </tr>
            </thead>
            <tbody>");
        int stt = 1;
        foreach (var d in dons)
        {
            sb.AppendLine($@"<tr>
                <td class='ta-c'>{stt++}</td>
                <td class='ta-c'>{DocumentExportHelper.H(d.MaHocVien)}</td>
                <td>{DocumentExportHelper.H(d.HoTen)}</td>
                <td class='ta-c'>{DocumentExportHelper.H(d.TenLop)}</td>
                <td>Giải {DocumentExportHelper.H(d.MucGiai)} – {DocumentExportHelper.H(d.TenGiai)} ({DocumentExportHelper.H(d.MaDeTai)})</td>
                <td>{DocumentExportHelper.H(d.HocPhan)}</td>
                <td class='ta-c fw-b'>+{DocumentExportHelper.FormatVnNumber((decimal)(d.DiemCong ?? 0m), 1)}</td>
            </tr>");
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<p class='doc-p'><b>Điều 2.</b> Quyết định này gửi Phòng Khoa học quân sự xác nhận và chuyển Phòng Đào tạo cập nhật điểm học phần theo đúng quy chế đào tạo hiện hành./.</p>");
        sb.AppendLine($@"<table class='sig-table' style='margin-top:12pt;'>
            <tr>
                <td style='width:50%;text-align:center;'>
                    <div class='sig-authority'>XÁC NHẬN CỦA PHÒNG KHQS</div>
                    <div class='sig-space'></div>
                    <div class='fs-13 fs-i'>{DocumentExportHelper.H(xacNhanKhqs)}</div>
                </td>
                <td style='width:50%;text-align:center;'>
                    <div class='sig-authority'>{DocumentExportHelper.H(chucDanhKhoa)}</div>
                    <div class='sig-space'></div>
                    <div class='sig-placeholder'>(Ký, ghi rõ cấp bậc, họ tên)</div>
                </td>
            </tr>
        </table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Quyết định cộng điểm {soQD}",
            $"QD-Cong-diem-{soQD.Replace('/', '-')}",
            sb.ToString(),
            defaultLandscape: false);
        return Content(html, "text/html; charset=utf-8");
    }
}
