using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

public class TaoDeXuatKhenRequest
{
    public string MaNamHoc { get; set; } = "2025-2026";
    public string MaDonViDeXuat { get; set; } = "";
    public string LoaiDoiTuong { get; set; } = "Đề tài"; // Đề tài / Cán bộ / Tập thể
    public string MaDoiTuong { get; set; } = "";
    public string HinhThucDeXuat { get; set; } = "Giấy khen"; // Bằng khen / Giấy khen
    public bool DeNghiPhienToanThe { get; set; }
}

public record CapNhatKyLuatRequest(string MaNamHoc, string MaHocVien, bool ViPhamKyLuat);
public record GiaiTrinhChenhLechRequest(string LyDoChenhLech);

public class LapQDKhenThuongRequest
{
    public string SoQD { get; set; } = "";
    public DateTime NgayKy { get; set; } = DateTime.Today;
    public string NguoiKy { get; set; } = "Thiếu tướng Phan Văn Hùng";
    public string MaNamHoc { get; set; } = "2025-2026";
    public List<int> DanhSachMaDeXuatDuocChon { get; set; } = new();
}

[ApiController]
[Route("api/m4")]
[Authorize]
public class M4_KhenThuongController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly RuleEngineService _rules;
    private readonly ControlServices _control;

    public M4_KhenThuongController(DbHelper db, RuleEngineService rules, ControlServices control)
    {
        _db = db;
        _rules = rules;
        _control = control;
    }

    // 1. Bảng đối chiếu DSS Khen thưởng (so sánh đề xuất của Khoa/Đơn vị với kết quả rà soát tự động R9 của máy - mục 4.6.2)
    [HttpGet("dss-review")]
    [Authorize(Roles = "TK,TD,QL,LD")]
    public async Task<IActionResult> GetRewardDssComparison([FromQuery] string maNamHoc = "2025-2026")
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        var bangSoSanh = await _rules.RaSoatDeXuatKhenThuongAsync(maNamHoc);

        using var conn = _db.CreateConnection();
        var deTaiDuTieuChuan = await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.MaDonVi, dt.PhienToanThe, bb.DiemTrungBinh, bb.XepLoai,
                   (SELECT COUNT(1) FROM ThanhVienDeTai tv
                    JOIN HoSoHocTap hs ON hs.MaHocVien = tv.MaHocVien AND hs.MaNamHoc = dt.MaNamHoc
                    WHERE tv.IdDeTai = dt.IdDeTai AND (hs.ViPhamKyLuat = 1 OR hs.NoMon = 1)) AS SoHVViPham
            FROM DeTai dt
            JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            WHERE dt.MaNamHoc = @MaNamHoc
            ORDER BY bb.DiemTrungBinh DESC",
            new { MaNamHoc = maNamHoc }
        );

        var raoSoatKyLuatHv = (await conn.QueryAsync<dynamic>(@"
            SELECT DISTINCT hv.MaHocVien, hv.HoTen, v.MaLop, v.TenLop, v.MaTieuDoan, v.TenTieuDoan,
                   hs.DiemTBC, hs.NoMon, hs.ViPhamKyLuat, dt.MaDeTai, dt.MaDonVi
            FROM ThanhVienDeTai tv
            JOIN DeTai dt ON dt.IdDeTai = tv.IdDeTai
            JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien
            JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = hv.MaHocVien
            LEFT JOIN HoSoHocTap hs ON hs.MaHocVien = hv.MaHocVien AND hs.MaNamHoc = dt.MaNamHoc
            WHERE dt.MaNamHoc = @MaNamHoc",
            new { MaNamHoc = maNamHoc }
        )).ToList();

        if (user.MaVaiTro == "TK" || user.MaVaiTro == "TD")
        {
            var phamVi = await _control.LayDanhSachDonViPhamViAsync(user.MaDonVi);
            bangSoSanh = bangSoSanh.Where(x => phamVi.Contains(x.MaDonViDeXuat)).ToList();
            raoSoatKyLuatHv = raoSoatKyLuatHv.Where(x =>
                phamVi.Contains((string)x.MaDonVi) ||
                (x.MaTieuDoan != null && phamVi.Contains((string)x.MaTieuDoan)) ||
                phamVi.Contains((string)x.MaLop)
            ).ToList();
        }

        var quyetDinhs = await conn.QueryAsync<dynamic>(@"
            SELECT qd.*,
                   (SELECT COUNT(1) FROM KhenDeTai k WHERE k.SoQD = qd.SoQD) AS SoDeTai,
                   (SELECT COUNT(1) FROM KhenCanBo k WHERE k.SoQD = qd.SoQD) AS SoCanBo,
                   (SELECT COUNT(1) FROM KhenTapThe k WHERE k.SoQD = qd.SoQD) AS SoTapThe
            FROM QDKhenThuong qd ORDER BY qd.NgayKy DESC");

        return Ok(new
        {
            BangSoSanhDSS = bangSoSanh,
            DeTaiDaNghiemThu = deTaiDuTieuChuan,
            DanhSachKyLuatHocVien = raoSoatKyLuatHv,
            QuyetDinhKhenThuong = quyetDinhs
        });
    }

    // 2. Khoa / Đơn vị gửi Đề xuất khen thưởng mới
    [HttpPost("proposals")]
    [Authorize(Roles = "TK,TD,QL")]
    public async Task<IActionResult> CreateRewardProposal([FromBody] TaoDeXuatKhenRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(req.MaNamHoc, "CHOT_KHEN_THUONG");
        if (locked) return StatusCode(423, new { message = lockMsg });

        using var conn = _db.CreateConnection();
        int id = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO DeXuatKhenThuong (
                MaNamHoc, MaDonViDeXuat, LoaiDoiTuong, MaDoiTuong, HinhThucDeXuat,
                DeNghiPhienToanThe, KetQuaRaSoatKyLuat, NguoiTao, NgayTao
            ) OUTPUT INSERTED.MaDeXuat VALUES (
                @MaNamHoc, @MaDonVi, @LoaiDoiTuong, @MaDoiTuong, @HinhThucDeXuat,
                @DeNghiPhienToanThe, N'Đạt', @NguoiTao, SYSDATETIME()
            );",
            new
            {
                req.MaNamHoc,
                MaDonVi = string.IsNullOrWhiteSpace(req.MaDonViDeXuat) ? user.MaDonVi : req.MaDonViDeXuat,
                req.LoaiDoiTuong,
                req.MaDoiTuong,
                req.HinhThucDeXuat,
                req.DeNghiPhienToanThe,
                NguoiTao = user.MaTaiKhoan
            }
        );

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "INSERT", "DeXuatKhenThuong", id.ToString(), null, req);
        return Ok(new { MaDeXuat = id, message = "Đã ghi nhận đề xuất khen thưởng để đối chiếu tự động." });
    }

    // 3. Đơn vị quản lý học viên (TD) cập nhật kết quả rà soát kỷ luật
    [HttpPost("discipline-check")]
    [Authorize(Roles = "TD,QL")]
    public async Task<IActionResult> UpdateStudentDiscipline([FromBody] CapNhatKyLuatRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE HoSoHocTap
            SET ViPhamKyLuat = @ViPham, NgayCapNhat = CAST(SYSDATETIME() AS DATE)
            WHERE MaNamHoc = @MaNamHoc AND MaHocVien = @MaHocVien",
            new { ViPham = req.ViPhamKyLuat, req.MaNamHoc, req.MaHocVien }
        );
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "UPDATE_DISCIPLINE", "HoSoHocTap", $"{req.MaNamHoc}:{req.MaHocVien}", null, req);
        return Ok(new { message = $"Đã cập nhật trạng thái kỷ luật học viên {req.MaHocVien}." });
    }

    // 4. Ghi lý do giải trình khi đề xuất chênh lệch với kết quả máy rà soát (mục 4.2.3)
    [HttpPost("proposals/{maDeXuat:int}/explain")]
    [Authorize(Roles = "QL")]
    public async Task<IActionResult> ExplainDiscrepancy(int maDeXuat, [FromBody] GiaiTrinhChenhLechRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE DeXuatKhenThuong
            SET LyDoChenhLech = @LyDo, NguoiSua = @NguoiSua, ThoiGianSua = SYSDATETIME()
            WHERE MaDeXuat = @Id",
            new { LyDo = req.LyDoChenhLech, NguoiSua = user.MaTaiKhoan, Id = maDeXuat }
        );
        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "EXPLAIN_REWARD_DIFF", "DeXuatKhenThuong", maDeXuat.ToString(), null, req);
        return Ok(new { message = "Đã lưu giải trình chênh lệch trình Hội đồng tư vấn xem xét." });
    }

    // 5. Ban QLKHQS lập Quyết định khen thưởng NCKH năm học
    [HttpPost("decisions")]
    public async Task<IActionResult> CreateRewardDecision([FromBody] LapQDKhenThuongRequest req)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        if (user.MaVaiTro != "QL") return Forbid();

        var (locked, lockMsg) = await _control.KiemTraMocChotAsync(req.MaNamHoc, "CHOT_KHEN_THUONG");
        if (locked) return StatusCode(423, new { message = lockMsg });

        var dss = await _rules.RaSoatDeXuatKhenThuongAsync(req.MaNamHoc);
        var chonMap = dss.Where(x => req.DanhSachMaDeXuatDuocChon.Contains(x.MaDeXuat)).ToList();

        // Nếu chọn đối tượng bị máy kết luận "Loại" mà chưa ghi LyDoChenhLech -> chặn theo mục 4.2.3!
        foreach (var dong in chonMap)
        {
            if (dong.KetQuaMayRaSoat == "Loại" && string.IsNullOrWhiteSpace(dong.LyDoChenhLech))
            {
                return BadRequest(new { message = $"Đối tượng '{dong.TenDoiTuong}' hiện chưa đạt điều kiện tự động ({dong.LyDoMayKetLuan}). Vui lòng nhập rõ Lý do giải trình trình Hội đồng tư vấn xem xét trước khi đưa vào quyết định." });
            }
        }

        using var conn = _db.CreateConnection();
        int exists = await conn.ExecuteScalarAsync<int>("SELECT COUNT(1) FROM QDKhenThuong WHERE SoQD = @So", new { So = req.SoQD.Trim() });
        if (exists == 0)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO QDKhenThuong (SoQD, NgayKy, NguoiKy, MaNamHoc, NguoiTao, NgayTao)
                VALUES (@SoQD, @NgayKy, @NguoiKy, @MaNamHoc, @NguoiTao, SYSDATETIME());",
                new { SoQD = req.SoQD.Trim(), req.NgayKy, req.NguoiKy, req.MaNamHoc, NguoiTao = user.MaTaiKhoan }
            );
        }

        foreach (var d in chonMap)
        {
            string hinhThucChot = d.KetQuaMayRaSoat == "Loại" ? d.HinhThucKhoaDeXuat : d.KetQuaMayRaSoat;
            if (d.LoaiDoiTuong == "Đề tài" && int.TryParse(d.MaDoiTuong, out int idDt))
            {
                await conn.ExecuteAsync(@"
                    IF NOT EXISTS (SELECT 1 FROM KhenDeTai WHERE SoQD = @So AND IdDeTai = @Id)
                    INSERT INTO KhenDeTai (SoQD, IdDeTai, HinhThuc, NguoiTao, NgayTao) VALUES (@So, @Id, @Ht, @User, SYSDATETIME());",
                    new { So = req.SoQD.Trim(), Id = idDt, Ht = hinhThucChot, User = user.MaTaiKhoan }
                );
            }
            else if (d.LoaiDoiTuong == "Cán bộ")
            {
                await conn.ExecuteAsync(@"
                    IF NOT EXISTS (SELECT 1 FROM KhenCanBo WHERE SoQD = @So AND MaCanBo = @Ma)
                    INSERT INTO KhenCanBo (SoQD, MaCanBo, HinhThuc, NguoiTao, NgayTao) VALUES (@So, @Ma, @Ht, @User, SYSDATETIME());",
                    new { So = req.SoQD.Trim(), Ma = d.MaDoiTuong, Ht = hinhThucChot, User = user.MaTaiKhoan }
                );
            }
            else if (d.LoaiDoiTuong == "Tập thể")
            {
                await conn.ExecuteAsync(@"
                    IF NOT EXISTS (SELECT 1 FROM KhenTapThe WHERE SoQD = @So AND MaDonVi = @Ma)
                    INSERT INTO KhenTapThe (SoQD, MaDonVi, HinhThuc, NguoiTao, NgayTao) VALUES (@So, @Ma, @Ht, @User, SYSDATETIME());",
                    new { So = req.SoQD.Trim(), Ma = d.MaDoiTuong, Ht = hinhThucChot, User = user.MaTaiKhoan }
                );
            }
        }

        await _control.GhiNhatKyAsync(user.MaTaiKhoan, "CREATE_REWARD_DECISION", "QDKhenThuong", req.SoQD, null, chonMap);
        return Ok(new { message = $"Đã lập Quyết định khen thưởng {req.SoQD} cho {chonMap.Count} cá nhân, đề tài và tập thể." });
    }

    // 6. Xuất Quyết định khen thưởng NCKH năm học chuẩn mẫu 2919/QĐ-HV (kèm Phụ lục I, II, III và mức thưởng từ MucThuong)
    [HttpGet("decisions/{*soQD}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportRewardDecision(string soQD)
    {
        soQD = Uri.UnescapeDataString(soQD);
        using var conn = _db.CreateConnection();
        var qd = await conn.QueryFirstOrDefaultAsync<dynamic>("SELECT * FROM QDKhenThuong WHERE SoQD = @So", new { So = soQD });
        if (qd == null) return NotFound("Không tìm thấy quyết định khen thưởng.");

        string maNamHoc = (string)qd.MaNamHoc;
        DateTime ngayKy = (DateTime)qd.NgayKy;

        var mucThuongs = (await conn.QueryAsync<dynamic>(
            "SELECT LoaiDoiTuong, HinhThuc, MucTien FROM MucThuong WHERE MaNamHoc = @Nam",
            new { Nam = maNamHoc }
        )).ToDictionary(x => $"{x.LoaiDoiTuong}_{x.HinhThuc}", x => (decimal)x.MucTien);

        var khenDeTais = (await conn.QueryAsync<dynamic>(@"
            SELECT k.HinhThuc, dt.MaDeTai, dt.TenDeTai, dv.TenDonVi,
                   (SELECT STRING_AGG(hv.HoTen + CASE WHEN tv.VaiTro = N'Chủ trì' THEN N' - CT' ELSE N'' END, N', ')
                    FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai) AS NhomHV,
                   (SELECT TOP 1 v.TenTieuDoan FROM ThanhVienDeTai tv JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai AND tv.VaiTro = N'Chủ trì') AS DonViHV
            FROM KhenDeTai k
            JOIN DeTai dt ON dt.IdDeTai = k.IdDeTai
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            WHERE k.SoQD = @So
            ORDER BY k.HinhThuc, dt.MaDeTai",
            new { So = soQD }
        )).ToList();

        var khenTapThes = (await conn.QueryAsync<dynamic>(@"
            SELECT k.HinhThuc, dv.MaDonVi, dv.TenDonVi, dv.LoaiDonVi
            FROM KhenTapThe k
            JOIN DonVi dv ON dv.MaDonVi = k.MaDonVi
            WHERE k.SoQD = @So
            ORDER BY k.HinhThuc, dv.MaDonVi",
            new { So = soQD }
        )).ToList();

        var khenCanBos = (await conn.QueryAsync<dynamic>(@"
            SELECT k.HinhThuc, cb.MaCanBo, cb.HoTen, cb.CapBac, cb.HocHam, cb.HocVi, dv.TenDonVi
            FROM KhenCanBo k
            JOIN CanBo cb ON cb.MaCanBo = k.MaCanBo
            JOIN DonVi dv ON dv.MaDonVi = cb.MaDonVi
            WHERE k.SoQD = @So
            ORDER BY k.HinhThuc, cb.MaCanBo",
            new { So = soQD }
        )).ToList();

        decimal tienDtBk = mucThuongs.GetValueOrDefault("Đề tài_Bằng khen", 1500000);
        decimal tienDtGk = mucThuongs.GetValueOrDefault("Đề tài_Giấy khen", 1000000);
        int soDtBk = khenDeTais.Count(x => (string)x.HinhThuc == "Bằng khen");
        int soDtGk = khenDeTais.Count(x => (string)x.HinhThuc == "Giấy khen");

        var sb = new StringBuilder();
        sb.AppendLine("<section class='doc-section portrait'>");
        sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("BỘ QUỐC PHÒNG", "HỌC VIỆN KỸ THUẬT QUÂN SỰ", soQD, ngayKy));
        sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
            "QUYẾT ĐỊNH",
            "Khen thưởng các nhóm học viên, sinh viên, tập thể, cá nhân",
            $"có thành tích tiêu biểu trong hoạt động NCKH năm học {maNamHoc}"));
        sb.AppendLine("<div class='doc-authority-center'>GIÁM ĐỐC HỌC VIỆN KỸ THUẬT QUÂN SỰ</div>");
        sb.AppendLine("<p class='doc-p italic'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về hoạt động nghiên cứu khoa học của học viên, sinh viên;</p>");
        sb.AppendLine("<p class='doc-p italic'>Theo đề nghị của Hội đồng Thi đua – Khen thưởng và đồng chí Trưởng phòng Khoa học quân sự.</p>");
        sb.AppendLine("<div class='doc-authority-center'>QUYẾT ĐỊNH:</div>");

        sb.AppendLine($"<p class='doc-p'><b>Điều 1.</b> Khen thưởng các nhóm học viên, sinh viên, tập thể, cá nhân có thành tích tiêu biểu trong hoạt động NCKH năm học {DocumentExportHelper.H(maNamHoc)} như sau:</p>");
        sb.AppendLine($"<p class='doc-p'>1. Tặng Bằng khen và thưởng <b>{DocumentExportHelper.FormatMoney(tienDtBk)}</b> đồng/nhóm cho <b>{soDtBk:D2}</b> nhóm học viên, sinh viên;</p>");
        sb.AppendLine($"<p class='doc-p'>2. Tặng Giấy khen và thưởng <b>{DocumentExportHelper.FormatMoney(tienDtGk)}</b> đồng/nhóm cho <b>{soDtGk:D2}</b> nhóm học viên, sinh viên;</p>");
        sb.AppendLine("<p class='doc-p center italic'>(Chi tiết tại Phụ lục I)</p>");
        sb.AppendLine($"<p class='doc-p'>3. Khen thưởng tập thể có thành tích xuất sắc trong tổ chức NCKH: <b>{khenTapThes.Count:D2}</b> tập thể <i>(Phụ lục II)</i>;</p>");
        sb.AppendLine($"<p class='doc-p'>4. Khen thưởng cá nhân cán bộ hướng dẫn tiêu biểu: <b>{khenCanBos.Count:D2}</b> đồng chí <i>(Phụ lục III)</i>.</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 2.</b> Tiền thưởng được trích từ quỹ khen thưởng hoạt động KH&amp;CN của Học viện theo định mức hiện hành.</p>");
        sb.AppendLine("<p class='doc-p'><b>Điều 3.</b> Quyết định này có hiệu lực thi hành kể từ ngày ký. Trưởng phòng Khoa học quân sự, Trưởng phòng Tài chính, Thủ trưởng các đơn vị và các tập thể, cá nhân có tên tại Điều 1 chịu trách nhiệm thi hành Quyết định này./.</p>");

        sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
            new[]
            {
                "Như Điều 3;",
                "Các khoa, viện, trung tâm;",
                "Các đơn vị quản lý học viên;",
                "Lưu: VT, P6."
            },
            "GIÁM ĐỐC",
            (string)qd.NguoiKy));
        sb.AppendLine("</section>");

        sb.AppendLine("<section class='doc-section landscape'>");
        sb.AppendLine("<div class='doc-title-block'>");
        sb.AppendLine("<div class='doc-title-main'>Phụ lục I</div>");
        sb.AppendLine("<div class='doc-title-sub'>DANH SÁCH KHEN THƯỞNG CÁC NHÓM HỌC VIÊN, SINH VIÊN, TẬP THỂ VÀ CÁ NHÂN</div>");
        sb.AppendLine($"<div class='fs-13 fs-i'>(Kèm theo Quyết định số {DocumentExportHelper.H(soQD)} ngày {ngayKy:dd/MM/yyyy} của Học viện KTQS)</div>");
        sb.AppendLine("</div>");

        sb.AppendLine("<div class='doc-section-heading'>I. CÁC NHÓM HỌC VIÊN, SINH VIÊN ĐƯỢC KHEN THƯỞNG</div>");
        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:5%;'>TT</th>
                    <th style='width:28%;'>Nhóm học viên, sinh viên</th>
                    <th style='width:17%;'>Đơn vị</th>
                    <th style='width:30%;'>Tên đề tài</th>
                    <th style='width:10%;'>Hình thức</th>
                    <th style='width:10%;'>Mức thưởng (đ)</th>
                </tr>
            </thead>
            <tbody>");
        int stt = 1;
        foreach (var dt in khenDeTais)
        {
            decimal muc = mucThuongs.GetValueOrDefault($"Đề tài_{dt.HinhThuc}", 1000000);
            sb.AppendLine($@"<tr>
                <td class='ta-c'>{stt++}</td>
                <td>{DocumentExportHelper.H(dt.NhomHV)}</td>
                <td class='ta-c'>{DocumentExportHelper.H(dt.DonViHV ?? dt.TenDonVi)}</td>
                <td class='ta-j'>[{DocumentExportHelper.H(dt.MaDeTai)}] {DocumentExportHelper.H(dt.TenDeTai)}</td>
                <td class='ta-c'>{DocumentExportHelper.H(dt.HinhThuc)}</td>
                <td class='ta-r'>{DocumentExportHelper.FormatMoney(muc)}</td>
            </tr>");
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<div class='doc-section-heading'>II. TẬP THỂ &amp; CÁ NHÂN CÁN BỘ HƯỚNG DẪN ĐƯỢC KHEN THƯỞNG</div>");
        sb.AppendLine(@"<table class='grid'>
            <thead>
                <tr>
                    <th style='width:6%;'>TT</th>
                    <th style='width:16%;'>Phân loại</th>
                    <th style='width:36%;'>Tên tập thể / Cá nhân</th>
                    <th style='width:22%;'>Đơn vị</th>
                    <th style='width:10%;'>Hình thức</th>
                    <th style='width:10%;'>Mức thưởng (đ)</th>
                </tr>
            </thead>
            <tbody>");
        int stt2 = 1;
        foreach (var tt in khenTapThes)
        {
            decimal muc = mucThuongs.GetValueOrDefault($"Tập thể_{tt.HinhThuc}", 1500000);
            sb.AppendLine($"<tr><td class='ta-c'>{stt2++}</td><td class='ta-c'>Tập thể</td><td>{DocumentExportHelper.H(tt.TenDonVi)}</td><td class='ta-c'>{DocumentExportHelper.H(tt.MaDonVi)}</td><td class='ta-c'>{DocumentExportHelper.H(tt.HinhThuc)}</td><td class='ta-r'>{DocumentExportHelper.FormatMoney(muc)}</td></tr>");
        }
        foreach (var cb in khenCanBos)
        {
            decimal muc = mucThuongs.GetValueOrDefault($"Cán bộ_{cb.HinhThuc}", 800000);
            string fullCb = string.Join(" ", new[] { (string?)cb.CapBac, (string?)cb.HocHam, (string?)cb.HocVi, (string)cb.HoTen }.Where(x => !string.IsNullOrWhiteSpace(x)));
            sb.AppendLine($"<tr><td class='ta-c'>{stt2++}</td><td class='ta-c'>Cán bộ HD</td><td>{DocumentExportHelper.H(fullCb)}</td><td>{DocumentExportHelper.H(cb.TenDonVi)}</td><td class='ta-c'>{DocumentExportHelper.H(cb.HinhThuc)}</td><td class='ta-r'>{DocumentExportHelper.FormatMoney(muc)}</td></tr>");
        }
        sb.AppendLine("</tbody></table>");
        sb.AppendLine("</section>");

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            $"Quyết định khen thưởng {soQD}",
            $"QD-Khen-thuong-{soQD.Replace('/', '-')}",
            sb.ToString(),
            defaultLandscape: false);
        return Content(html, "text/html; charset=utf-8");
    }
}
