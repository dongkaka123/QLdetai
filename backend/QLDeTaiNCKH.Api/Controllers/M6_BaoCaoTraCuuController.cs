using System.Net;
using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Api.Controllers;

[ApiController]
[Route("api/m6")]
[Authorize]
public class M6_BaoCaoTraCuuController : ControllerBase
{
    private readonly DbHelper _db;
    private readonly RuleEngineService _rules;
    private readonly ControlServices _control;

    public M6_BaoCaoTraCuuController(DbHelper db, RuleEngineService rules, ControlServices control)
    {
        _db = db;
        _rules = rules;
        _control = control;
    }

    // 1. Tổng hợp cả 3 Báo cáo thống kê chính thức từ một CSDL duy nhất (bám sát câu lệnh SELECT mục 3.3)
    [HttpGet("reports-summary")]
    public async Task<IActionResult> GetAllThreeReports([FromQuery] string maNamHoc = "2025-2026", [FromQuery] int dot = 1)
    {
        var thamSo = await _rules.LayThamSoNamHocAsync(maNamHoc);
        int nguongTienDo = dot == 1 ? thamSo.NguongTienDo1 : thamSo.NguongTienDo2;

        using var conn = _db.CreateConnection();

        // Báo cáo 1: Kết quả đăng ký, thẩm định (theo Khoa/Viện và theo Tiểu đoàn)
        var bc1TheoKhoa = await conn.QueryAsync<dynamic>(@"
            SELECT dv.MaDonVi, dv.TenDonVi AS KhoaVien,
                   COUNT(DISTINCT pdk.SoPhieuDK) AS SoPhieuDangKy,
                   COUNT(ct.MaHocVien) AS TongLuotHocVien,
                   COUNT(DISTINCT CASE WHEN pdk.KetQuaKiemTra = N'Đạt' THEN pdk.SoPhieuDK END) AS SoDeTaiDuDieuKien,
                   COUNT(DISTINCT CASE WHEN pdk.KetQuaKiemTra <> N'Đạt' THEN pdk.SoPhieuDK END) AS SoTruongHopKhongDat
            FROM DonVi dv
            LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc
            LEFT JOIN PhieuDangKy pdk ON pdk.IdDeTai = dt.IdDeTai AND pdk.TrangThai <> N'Nháp'
            LEFT JOIN CTPhieuDangKy ct ON ct.SoPhieuDK = pdk.SoPhieuDK
            WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
            GROUP BY dv.MaDonVi, dv.TenDonVi
            ORDER BY dv.MaDonVi",
            new { MaNamHoc = maNamHoc }
        );

        var bc1TheoTieuDoan = await conn.QueryAsync<dynamic>(@"
            SELECT td.MaDonVi, td.TenDonVi AS TieuDoan,
                   COUNT(DISTINCT ct.MaHocVien) AS SoHocVienThamGia,
                   ISNULL(qs.QuanSo, 0) AS QuanSoDonVi
            FROM DonVi td
            LEFT JOIN VW_HocVien_PhanCapDonVi v ON v.MaTieuDoan = td.MaDonVi
            LEFT JOIN CTPhieuDangKy ct ON ct.MaHocVien = v.MaHocVien
            LEFT JOIN PhieuDangKy pdk ON pdk.SoPhieuDK = ct.SoPhieuDK AND pdk.TrangThai <> N'Nháp'
            LEFT JOIN DeTai dt ON dt.IdDeTai = pdk.IdDeTai AND dt.MaNamHoc = @MaNamHoc
            LEFT JOIN QuanSoDonVi qs ON qs.MaDonVi = td.MaDonVi AND qs.MaNamHoc = @MaNamHoc
            WHERE td.LoaiDonVi IN (N'Tiểu đoàn', N'Hệ')
            GROUP BY td.MaDonVi, td.TenDonVi, qs.QuanSo
            ORDER BY td.MaDonVi",
            new { MaNamHoc = maNamHoc }
        );

        // Báo cáo 2: Kết quả kiểm tra tiến độ đề tài
        var bc2TienDo = await conn.QueryAsync<dynamic>(@"
            SELECT dv.MaDonVi, dv.TenDonVi AS KhoaVien,
                   COUNT(DISTINCT dt.IdDeTai) AS TongDeTaiPheDuyet,
                   COUNT(DISTINCT ptd.IdDeTai) AS SoDaNop,
                   COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong >= @Nguong THEN ptd.IdDeTai END) AS SoDatNguong,
                   COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong < @Nguong THEN ptd.IdDeTai END) AS SoDuoiNguong,
                   COUNT(DISTINCT ctdc.IdDeTai) AS SoDeTaiDieuChinh
            FROM DonVi dv
            LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
            LEFT JOIN PhieuTienDo ptd ON ptd.IdDeTai = dt.IdDeTai AND ptd.Dot = @Dot
            LEFT JOIN CTDieuChinh ctdc ON ctdc.IdDeTai = dt.IdDeTai
            WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
            GROUP BY dv.MaDonVi, dv.TenDonVi
            ORDER BY dv.MaDonVi",
            new { MaNamHoc = maNamHoc, Dot = dot, Nguong = nguongTienDo }
        );

        // Báo cáo 3: Tổng kết kết quả NCKH năm học
        var bc3NamHoc = await conn.QueryAsync<dynamic>(@"
            SELECT dv.MaDonVi, dv.TenDonVi AS KhoaVien,
                   COUNT(DISTINCT dt.IdDeTai) AS TongDeTaiThucHien,
                   COUNT(DISTINCT CASE WHEN bb.TrangThai = N'Đã chốt' THEN bb.IdDeTai END) AS SoNghiemThu,
                   COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Xuất sắc' THEN bb.IdDeTai END) AS XuatSac,
                   COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Giỏi' THEN bb.IdDeTai END) AS Gioi,
                   COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Khá' THEN bb.IdDeTai END) AS Kha,
                   COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Đạt' THEN bb.IdDeTai END) AS Dat,
                   COUNT(DISTINCT bc.IdDeTai) AS SoDeTaiCoSanPham,
                   COUNT(DISTINCT kdt.IdDeTai) AS SoDeTaiKhenThuong,
                   COUNT(DISTINCT dc.IdDeTai) AS SoDeTaiDeCu,
                   COUNT(DISTINCT kq.IdDeTai) AS SoDeTaiDatGiai
            FROM DonVi dv
            LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
            LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            LEFT JOIN BaoCaoTongKet bc ON bc.IdDeTai = dt.IdDeTai
            LEFT JOIN KhenDeTai kdt ON kdt.IdDeTai = dt.IdDeTai
            LEFT JOIN CTDeCu dc ON dc.IdDeTai = dt.IdDeTai
            LEFT JOIN CTKetQuaGiai kq ON kq.IdDeTai = dt.IdDeTai
            WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
            GROUP BY dv.MaDonVi, dv.TenDonVi
            ORDER BY dv.MaDonVi",
            new { MaNamHoc = maNamHoc }
        );

        return Ok(new
        {
            MaNamHoc = maNamHoc,
            Dot = dot,
            NguongTienDo = nguongTienDo,
            BaoCao1_TheoKhoa = bc1TheoKhoa,
            BaoCao1_TheoTieuDoan = bc1TheoTieuDoan,
            BaoCao2_TienDo = bc2TienDo,
            BaoCao3_TongKetNamHoc = bc3NamHoc
        });
    }

    // 2. Xuất 3 Báo cáo thống kê chính thức của Phòng KHQS trình Thủ trưởng Học viện (khớp 100% mẫu 902/BC-KHQS, 1582 & 277/BC-KHQS, 480/BC-KHQS)
    [HttpGet("export/{loaiBaoCao}")]
    [AllowAnonymous]
    public async Task<IActionResult> ExportOfficialReport(
        string loaiBaoCao,
        [FromQuery] string maNamHoc = "2025-2026",
        [FromQuery] int dot = 1,
        [FromQuery] string? maTaiKhoan = "TK_QL01")
    {
        var thamSo = await _rules.LayThamSoNamHocAsync(maNamHoc);
        int nguong = dot == 1 ? thamSo.NguongTienDo1 : thamSo.NguongTienDo2;

        using var conn = _db.CreateConnection();
        var sb = new StringBuilder();
        string browserTitle;
        string soHieuBc;

        if (loaiBaoCao == "tiendo")
        {
            soHieuBc = dot == 1 ? "1582/BC-KHQS" : "277/BC-KHQS";
            browserTitle = $"Báo cáo kết quả kiểm tra tiến độ lần {dot} năm học {maNamHoc}";

            var rows = (await conn.QueryAsync<dynamic>(@"
                SELECT dv.MaDonVi, dv.TenDonVi,
                       COUNT(DISTINCT dt.IdDeTai) AS SoDeTai,
                       COUNT(DISTINCT ptd.IdDeTai) AS DaNop,
                       COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong >= @Nguong THEN ptd.IdDeTai END) AS DatNguong,
                       COUNT(DISTINCT CASE WHEN ptd.PhanTramKhoiLuong < @Nguong THEN ptd.IdDeTai END) AS DuoiNguong,
                       COUNT(DISTINCT CASE WHEN (ptd.DeNghiDieuChinh IS NOT NULL AND LTRIM(RTRIM(ptd.DeNghiDieuChinh)) <> '') OR ctdc.IdDeTai IS NOT NULL THEN dt.IdDeTai END) AS DieuChinh,
                       COUNT(DISTINCT CASE WHEN v.MaTieuDoan = 'TD1' AND ptd.PhanTramKhoiLuong < @Nguong THEN dt.IdDeTai END) AS TD1_Duoi,
                       COUNT(DISTINCT CASE WHEN v.MaTieuDoan = 'TD1' AND ptd.PhanTramKhoiLuong >= @Nguong THEN dt.IdDeTai END) AS TD1_Dat,
                       COUNT(DISTINCT CASE WHEN v.MaTieuDoan = 'TD2' AND ptd.PhanTramKhoiLuong < @Nguong THEN dt.IdDeTai END) AS TD2_Duoi,
                       COUNT(DISTINCT CASE WHEN v.MaTieuDoan = 'TD2' AND ptd.PhanTramKhoiLuong >= @Nguong THEN dt.IdDeTai END) AS TD2_Dat,
                       COUNT(DISTINCT CASE WHEN v.MaTieuDoan = 'HE4' AND ptd.PhanTramKhoiLuong < @Nguong THEN dt.IdDeTai END) AS HE4_Duoi,
                       COUNT(DISTINCT CASE WHEN v.MaTieuDoan = 'HE4' AND ptd.PhanTramKhoiLuong >= @Nguong THEN dt.IdDeTai END) AS HE4_Dat
                FROM DonVi dv
                LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
                LEFT JOIN PhieuTienDo ptd ON ptd.IdDeTai = dt.IdDeTai AND ptd.Dot = @Dot
                LEFT JOIN CTDieuChinh ctdc ON ctdc.IdDeTai = dt.IdDeTai
                LEFT JOIN ThanhVienDeTai tv ON tv.IdDeTai = dt.IdDeTai AND tv.VaiTro = N'Chủ trì'
                LEFT JOIN VW_HocVien_PhanCapDonVi v ON v.MaHocVien = tv.MaHocVien
                WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
                GROUP BY dv.MaDonVi, dv.TenDonVi
                ORDER BY dv.MaDonVi",
                new { MaNamHoc = maNamHoc, Dot = dot, Nguong = nguong }
            )).ToList();

            var dcCounts = (await conn.QueryAsync<dynamic>(@"
                SELECT ct.LoaiDieuChinh, COUNT(1) AS SoLuong
                FROM CTDieuChinh ct JOIN DeTai dt ON dt.IdDeTai = ct.IdDeTai
                WHERE dt.MaNamHoc = @MaNamHoc
                GROUP BY ct.LoaiDieuChinh",
                new { MaNamHoc = maNamHoc }
            )).ToList();

            int tongDt = rows.Sum(x => (int)x.SoDeTai);
            int tongNop = rows.Sum(x => (int)x.DaNop);
            int tongDat = rows.Sum(x => (int)x.DatNguong);
            int tongDuoi = rows.Sum(x => (int)x.DuoiNguong);
            int tongDc = rows.Sum(x => (int)x.DieuChinh);
            int soDung = dcCounts.Where(x => (string)x.LoaiDieuChinh == "Dừng").Sum(x => (int)x.SoLuong);

            // Phân đoạn 1: Báo cáo thuyết minh (A4 dọc, lề trái 3.5cm chuẩn 1582/BC-KHQS)
            sb.AppendLine("<section class='doc-section portrait'>");
            sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("HỌC VIỆN KỸ THUẬT QUÂN SỰ", "PHÒNG KHOA HỌC QUÂN SỰ", soHieuBc, DateTime.Today));
            sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
                "BÁO CÁO",
                $"Kết quả kiểm tra tiến độ (lần {dot}) các đề tài NCKH",
                $"của học viên thực hiện trong năm học {maNamHoc}"));

            sb.AppendLine("<p class='doc-p'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về hoạt động nghiên cứu khoa học của học viên, sinh viên trong Học viện Kỹ thuật quân sự;</p>");
            sb.AppendLine($"<p class='doc-p'>Thực hiện kế hoạch năm học {DocumentExportHelper.H(maNamHoc)}, Phòng Khoa học quân sự đã phối hợp với các Khoa, Viện, Trung tâm và các đơn vị quản lý học viên tổ chức kiểm tra tiến độ (lần {dot}) các đề tài NCKH của học viên. Kết quả kiểm tra cụ thể như sau:</p>");
            sb.AppendLine($"<p class='doc-p'><b>1. Tổng số đề tài được phê duyệt triển khai thực hiện:</b> <b>{tongDt:D2}</b> đề tài. Số đề tài đã nộp báo cáo tiến độ lần {dot}: <b>{tongNop:D2}</b> đề tài, trong đó:</p>");
            sb.AppendLine($"<p class='doc-p'>- Số đề tài đạt tiến độ từ {nguong}% trở lên: <b>{tongDat:D2}</b> đề tài;</p>");
            sb.AppendLine($"<p class='doc-p'>- Số đề tài đạt tiến độ dưới {nguong}%: <b>{tongDuoi:D2}</b> đề tài.</p>");
            sb.AppendLine("<p class='doc-p center italic'>(Chi tiết tại Phụ lục I)</p>");
            sb.AppendLine($"<p class='doc-p'><b>2. Tình hình đề nghị dừng và điều chỉnh đề tài:</b> Có <b>{soDung:D2}</b> đề tài đề nghị dừng thực hiện và <b>{tongDc:D2}</b> đề tài có nội dung đề nghị điều chỉnh hoặc đã ban hành quyết định điều chỉnh theo quy định.</p>");
            sb.AppendLine("<p class='doc-p'><b>3. Kiến nghị, đề xuất của Phòng KHQS:</b> Đề nghị các cơ quan, đơn vị quản lý học viên và các Khoa, Viện, Trung tâm đôn đốc sát sao các đề tài dưới ngưỡng tiến độ, bảo đảm hoàn thành đúng kế hoạch năm học./.</p>");

            sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
                new[]
                {
                    "Thủ trưởng Học viện (để b/c);",
                    "Các khoa, viện, trung tâm;",
                    "Các đơn vị quản lý học viên;",
                    "Lưu: P6."
                },
                "KT. TRƯỞNG PHÒNG<br/>PHÓ TRƯỞNG PHÒNG"));
            sb.AppendLine("</section>");

            // Phân đoạn 2: Phụ lục I thống kê chi tiết (A4 ngang)
            sb.AppendLine("<section class='doc-section landscape'>");
            sb.AppendLine("<div class='doc-title-block'>");
            sb.AppendLine("<div class='doc-title-main'>Phụ lục I</div>");
            sb.AppendLine($"<div class='doc-title-sub'>THỐNG KÊ TÌNH HÌNH THỰC HIỆN CÁC ĐỀ TÀI NCKH CỦA HỌC VIÊN NĂM HỌC {DocumentExportHelper.H(maNamHoc)}</div>");
            sb.AppendLine($"<div class='fs-13 fs-i'>(Kèm theo Báo cáo số {DocumentExportHelper.H(soHieuBc)} ngày {DateTime.Today:dd/MM/yyyy} của Phòng KHQS)</div>");
            sb.AppendLine("</div>");

            sb.AppendLine($@"<table class='grid fs-13'>
                <thead>
                    <tr>
                        <th rowspan='2' style='width:20%;'>Đơn vị</th>
                        <th rowspan='2' style='width:9%;'>Đề tài<br/>theo QĐPD</th>
                        <th rowspan='2' style='width:9%;'>Tổng/Nộp BC</th>
                        <th rowspan='2' style='width:9%;'>Đạt ngưỡng<br/>(&ge;{nguong}%)</th>
                        <th rowspan='2' style='width:9%;'>Dưới ngưỡng<br/>(&lt;{nguong}%)</th>
                        <th colspan='2' style='width:12%;'>d1</th>
                        <th colspan='2' style='width:12%;'>d2</th>
                        <th colspan='2' style='width:12%;'>Hệ 4</th>
                        <th rowspan='2' style='width:8%;'>Đề nghị<br/>điều chỉnh</th>
                    </tr>
                    <tr>
                        <th style='white-space:nowrap;'>&lt;{nguong}%</th>
                        <th style='white-space:nowrap;'>&ge;{nguong}%</th>
                        <th style='white-space:nowrap;'>&lt;{nguong}%</th>
                        <th style='white-space:nowrap;'>&ge;{nguong}%</th>
                        <th style='white-space:nowrap;'>&lt;{nguong}%</th>
                        <th style='white-space:nowrap;'>&ge;{nguong}%</th>
                    </tr>
                </thead>
                <tbody>");

            foreach (var r in rows)
            {
                sb.AppendLine($@"<tr>
                    <td>{DocumentExportHelper.H($"{r.MaDonVi} – {r.TenDonVi}")}</td>
                    <td class='ta-c'>{r.SoDeTai}</td>
                    <td class='ta-c'>{r.SoDeTai}/{r.DaNop}</td>
                    <td class='ta-c'>{r.DatNguong}</td>
                    <td class='ta-c'>{r.DuoiNguong}</td>
                    <td class='ta-c'>{r.TD1_Duoi}</td>
                    <td class='ta-c'>{r.TD1_Dat}</td>
                    <td class='ta-c'>{r.TD2_Duoi}</td>
                    <td class='ta-c'>{r.TD2_Dat}</td>
                    <td class='ta-c'>{r.HE4_Duoi}</td>
                    <td class='ta-c'>{r.HE4_Dat}</td>
                    <td class='ta-c'>{r.DieuChinh}</td>
                </tr>");
            }
            sb.AppendLine($@"<tr class='sum-row'>
                <td class='ta-c'>Cộng</td>
                <td class='ta-c'>{tongDt}</td>
                <td class='ta-c'>{tongDt}/{tongNop}</td>
                <td class='ta-c'>{tongDat}</td>
                <td class='ta-c'>{tongDuoi}</td>
                <td class='ta-c'>{rows.Sum(x => (int)x.TD1_Duoi)}</td>
                <td class='ta-c'>{rows.Sum(x => (int)x.TD1_Dat)}</td>
                <td class='ta-c'>{rows.Sum(x => (int)x.TD2_Duoi)}</td>
                <td class='ta-c'>{rows.Sum(x => (int)x.TD2_Dat)}</td>
                <td class='ta-c'>{rows.Sum(x => (int)x.HE4_Duoi)}</td>
                <td class='ta-c'>{rows.Sum(x => (int)x.HE4_Dat)}</td>
                <td class='ta-c'>{tongDc}</td>
            </tr>");
            sb.AppendLine("</tbody></table>");
            sb.AppendLine("</section>");
        }
        else if (loaiBaoCao == "dangky")
        {
            soHieuBc = "902/BC-KHQS";
            browserTitle = $"Báo cáo kết quả đăng ký, thẩm định đề tài NCKH năm học {maNamHoc}";

            var rows = (await conn.QueryAsync<dynamic>(@"
                SELECT dv.MaDonVi, dv.TenDonVi,
                       COUNT(DISTINCT pdk.SoPhieuDK) AS SoPhieu,
                       COUNT(ct.MaHocVien) AS LuotHV,
                       COUNT(DISTINCT CASE WHEN pdk.KetQuaKiemTra = N'Đạt' THEN pdk.SoPhieuDK END) AS SoDat,
                       COUNT(DISTINCT CASE WHEN pdk.KetQuaKiemTra <> N'Đạt' THEN pdk.SoPhieuDK END) AS SoKhongDat
                FROM DonVi dv
                LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc
                LEFT JOIN PhieuDangKy pdk ON pdk.IdDeTai = dt.IdDeTai AND pdk.TrangThai <> N'Nháp'
                LEFT JOIN CTPhieuDangKy ct ON ct.SoPhieuDK = pdk.SoPhieuDK
                WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
                GROUP BY dv.MaDonVi, dv.TenDonVi
                ORDER BY dv.MaDonVi",
                new { MaNamHoc = maNamHoc }
            )).ToList();

            var tdRows = (await conn.QueryAsync<dynamic>(@"
                SELECT td.MaDonVi, td.TenDonVi,
                       COUNT(DISTINCT ct.MaHocVien) AS SoHVThamGia,
                       ISNULL(qs.QuanSo, 0) AS QuanSo
                FROM DonVi td
                LEFT JOIN VW_HocVien_PhanCapDonVi v ON v.MaTieuDoan = td.MaDonVi
                LEFT JOIN CTPhieuDangKy ct ON ct.MaHocVien = v.MaHocVien
                LEFT JOIN PhieuDangKy pdk ON pdk.SoPhieuDK = ct.SoPhieuDK AND pdk.TrangThai <> N'Nháp'
                LEFT JOIN DeTai dt ON dt.IdDeTai = pdk.IdDeTai AND dt.MaNamHoc = @MaNamHoc
                LEFT JOIN QuanSoDonVi qs ON qs.MaDonVi = td.MaDonVi AND qs.MaNamHoc = @MaNamHoc
                WHERE td.LoaiDonVi IN (N'Tiểu đoàn', N'Hệ')
                GROUP BY td.MaDonVi, td.TenDonVi, qs.QuanSo
                ORDER BY td.MaDonVi",
                new { MaNamHoc = maNamHoc }
            )).ToList();

            int tongPhieu = rows.Sum(x => (int)x.SoPhieu);
            int tongLuot = rows.Sum(x => (int)x.LuotHV);
            int tongDat = rows.Sum(x => (int)x.SoDat);
            int tongKhongDat = rows.Sum(x => (int)x.SoKhongDat);

            sb.AppendLine("<section class='doc-section portrait'>");
            sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("HỌC VIỆN KỸ THUẬT QUÂN SỰ", "PHÒNG KHOA HỌC QUÂN SỰ", soHieuBc, DateTime.Today));
            sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
                "BÁO CÁO",
                "Tổng hợp kết quả đăng ký, thẩm định đề tài NCKH của học viên",
                $"Năm học {maNamHoc}"));

            sb.AppendLine("<p class='doc-p'>Căn cứ Quy định số 3217/QyĐ-HV ngày 21/6/2024 của Học viện Kỹ thuật quân sự về hoạt động nghiên cứu khoa học của học viên, sinh viên;</p>");
            sb.AppendLine($"<p class='doc-p'><b>1. Kết quả đăng ký đề tài NCKH của học viên:</b> Toàn Học viện tiếp nhận <b>{tongPhieu:D2}</b> phiếu đăng ký đề tài với <b>{tongLuot:D2}</b> lượt học viên, sinh viên tham gia tại các Khoa, Viện, Trung tâm.</p>");
            sb.AppendLine($"<p class='doc-p'><b>2. Kết quả thẩm định tiêu chuẩn và định mức hướng dẫn:</b> Qua rà soát điều kiện học tập, rèn luyện của học viên và định mức hướng dẫn của cán bộ, có <b>{tongDat:D2}</b> đề tài đủ điều kiện trình phê duyệt và <b>{tongKhongDat:D2}</b> trường hợp không đạt tiêu chuẩn.</p>");
            sb.AppendLine("<p class='doc-p center italic'>(Chi tiết tại Phụ lục I)</p>");
            sb.AppendLine("<p class='doc-p'><b>3. Kiến nghị, đề xuất:</b> Kính trình Thủ trưởng Học viện xem xét, ký Quyết định phê duyệt danh mục các đề tài đủ điều kiện triển khai thực hiện trong năm học./.</p>");

            sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
                new[]
                {
                    "Thủ trưởng Học viện (để b/c);",
                    "Các khoa, viện, trung tâm;",
                    "Các đơn vị quản lý học viên;",
                    "Lưu: P6."
                },
                "TRƯỞNG PHÒNG"));
            sb.AppendLine("</section>");

            sb.AppendLine("<section class='doc-section landscape'>");
            sb.AppendLine("<div class='doc-title-block'>");
            sb.AppendLine("<div class='doc-title-main'>Phụ lục I</div>");
            sb.AppendLine($"<div class='doc-title-sub'>THỐNG KÊ KẾT QUẢ ĐĂNG KÝ, THẨM ĐỊNH ĐỀ TÀI NCKH NĂM HỌC {DocumentExportHelper.H(maNamHoc)}</div>");
            sb.AppendLine($"<div class='fs-13 fs-i'>(Kèm theo Báo cáo số {DocumentExportHelper.H(soHieuBc)} ngày {DateTime.Today:dd/MM/yyyy} của Phòng KHQS)</div>");
            sb.AppendLine("</div>");

            sb.AppendLine("<div class='doc-section-heading'>I. THỐNG KÊ THEO KHOA, VIỆN CHỦ TRÌ</div>");
            sb.AppendLine(@"<table class='grid fs-13'>
                <thead>
                    <tr>
                        <th style='width:8%;'>TT</th>
                        <th style='width:40%;'>Khoa, Viện</th>
                        <th style='width:13%;'>Số phiếu ĐK</th>
                        <th style='width:13%;'>Tổng lượt HV</th>
                        <th style='width:13%;'>Đủ điều kiện</th>
                        <th style='width:13%;'>Không đạt</th>
                    </tr>
                </thead>
                <tbody>");
            int stt = 1;
            foreach (var r in rows)
            {
                sb.AppendLine($"<tr><td class='ta-c'>{stt++}</td><td>{DocumentExportHelper.H($"{r.MaDonVi} – {r.TenDonVi}")}</td><td class='ta-c'>{r.SoPhieu}</td><td class='ta-c'>{r.LuotHV}</td><td class='ta-c'>{r.SoDat}</td><td class='ta-c'>{r.SoKhongDat}</td></tr>");
            }
            sb.AppendLine($"<tr class='sum-row'><td class='ta-c'>&nbsp;</td><td>Cộng toàn Học viện</td><td class='ta-c'>{tongPhieu}</td><td class='ta-c'>{tongLuot}</td><td class='ta-c'>{tongDat}</td><td class='ta-c'>{tongKhongDat}</td></tr>");
            sb.AppendLine("</tbody></table>");

            sb.AppendLine("<div class='doc-section-heading'>II. THỐNG KÊ THEO ĐƠN VỊ QUẢN LÝ HỌC VIÊN (TIỂU ĐOÀN, HỆ)</div>");
            sb.AppendLine(@"<table class='grid fs-13'>
                <thead>
                    <tr>
                        <th style='width:8%;'>TT</th>
                        <th style='width:44%;'>Đơn vị quản lý học viên</th>
                        <th style='width:16%;'>Số HV tham gia</th>
                        <th style='width:16%;'>Quân số đơn vị</th>
                        <th style='width:16%;'>Tỷ lệ tham gia (%)</th>
                    </tr>
                </thead>
                <tbody>");
            int sttTd = 1;
            foreach (var t in tdRows)
            {
                decimal tyle = (int)t.QuanSo > 0 ? Math.Round((decimal)(int)t.SoHVThamGia * 100m / (int)t.QuanSo, 1) : 0m;
                sb.AppendLine($"<tr><td class='ta-c'>{sttTd++}</td><td>{DocumentExportHelper.H($"{t.MaDonVi} – {t.TenDonVi}")}</td><td class='ta-c'>{t.SoHVThamGia}</td><td class='ta-c'>{t.QuanSo}</td><td class='ta-c'>{DocumentExportHelper.FormatVnNumber(tyle, 1)}%</td></tr>");
            }
            sb.AppendLine("</tbody></table>");
            sb.AppendLine("</section>");
        }
        else
        {
            soHieuBc = "480/BC-KHQS";
            browserTitle = $"Báo cáo tổng kết hoạt động NCKH năm học {maNamHoc}";

            var rows = (await conn.QueryAsync<dynamic>(@"
                SELECT dv.MaDonVi, dv.TenDonVi,
                       COUNT(DISTINCT dt.IdDeTai) AS TongDT,
                       COUNT(DISTINCT CASE WHEN bb.TrangThai = N'Đã chốt' THEN bb.IdDeTai END) AS SoNT,
                       COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Xuất sắc' THEN bb.IdDeTai END) AS XS,
                       COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Giỏi' THEN bb.IdDeTai END) AS Gioi,
                       COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Khá' THEN bb.IdDeTai END) AS Kha,
                       COUNT(DISTINCT CASE WHEN bb.XepLoai = N'Đạt' THEN bb.IdDeTai END) AS Dat,
                       COUNT(DISTINCT CASE WHEN sp.LoaiSanPham LIKE N'%Bài báo%' THEN dt.IdDeTai END) AS CongBo,
                       COUNT(DISTINCT CASE WHEN sp.LoaiSanPham NOT LIKE N'%Bài báo%' AND sp.STT IS NOT NULL THEN dt.IdDeTai END) AS SanPham,
                       COUNT(DISTINCT kdt.IdDeTai) AS Khen,
                       COUNT(DISTINCT dc.IdDeTai) AS DeCu,
                       COUNT(DISTINCT kq.IdDeTai) AS DatGiai
                FROM DonVi dv
                LEFT JOIN DeTai dt ON dt.MaDonVi = dv.MaDonVi AND dt.MaNamHoc = @MaNamHoc AND dt.SoQDPheDuyet IS NOT NULL
                LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
                LEFT JOIN BaoCaoTongKet bc ON bc.IdDeTai = dt.IdDeTai
                LEFT JOIN SanPham sp ON sp.SoBaoCao = bc.SoBaoCao
                LEFT JOIN KhenDeTai kdt ON kdt.IdDeTai = dt.IdDeTai
                LEFT JOIN CTDeCu dc ON dc.IdDeTai = dt.IdDeTai
                LEFT JOIN CTKetQuaGiai kq ON kq.IdDeTai = dt.IdDeTai
                WHERE dv.LoaiDonVi IN (N'Khoa', N'Viện', N'Trung tâm')
                GROUP BY dv.MaDonVi, dv.TenDonVi
                ORDER BY dv.MaDonVi",
                new { MaNamHoc = maNamHoc }
            )).ToList();

            int tongDt = rows.Sum(x => (int)x.TongDT);
            int tongNt = rows.Sum(x => (int)x.SoNT);
            int tongXs = rows.Sum(x => (int)x.XS);
            int tongGioi = rows.Sum(x => (int)x.Gioi);
            int tongKha = rows.Sum(x => (int)x.Kha);
            int tongDat = rows.Sum(x => (int)x.Dat);
            int tongCb = rows.Sum(x => (int)x.CongBo);
            int tongSp = rows.Sum(x => (int)x.SanPham);
            int tongKhen = rows.Sum(x => (int)x.Khen);
            int tongDeCu = rows.Sum(x => (int)x.DeCu);
            int tongDatGiai = rows.Sum(x => (int)x.DatGiai);

            sb.AppendLine("<section class='doc-section portrait'>");
            sb.AppendLine(DocumentExportHelper.BuildNationalHeaderHtml("HỌC VIỆN KỸ THUẬT QUÂN SỰ", "PHÒNG KHOA HỌC QUÂN SỰ", soHieuBc, DateTime.Today));
            sb.AppendLine(DocumentExportHelper.BuildTitleBlockHtml(
                "BÁO CÁO",
                "Kết quả nghiệm thu và đề nghị khen thưởng đề tài, tập thể, cá nhân",
                $"trong hoạt động NCKH của học viên, sinh viên năm học {maNamHoc}"));

            sb.AppendLine($"<p class='doc-p'><b>1. Kết quả triển khai, nghiệm thu, đánh giá đề tài:</b></p>");
            sb.AppendLine($"<p class='doc-p'>- Tổng số đề tài nghiệm thu: <b>{tongNt}/{tongDt}</b> đề tài; Xuất sắc: <b>{tongXs}</b>; Giỏi: <b>{tongGioi}</b>; Khá: <b>{tongKha}</b>; Đạt: <b>{tongDat}</b>.</p>");
            sb.AppendLine($"<p class='doc-p'>- Số đề tài có công bố khoa học: <b>{tongCb}</b> đề tài; số đề tài có sản phẩm phần mềm, hữu hình: <b>{tongSp}</b> đề tài. <i>(Chi tiết tại Phụ lục I)</i></p>");
            sb.AppendLine($"<p class='doc-p'><b>2. Xét đề nghị khen thưởng đối với các đề tài:</b> Các Khoa, Viện và đơn vị quản lý học viên đã phối hợp rà soát tiêu chuẩn học tập, rèn luyện và khen thưởng <b>{tongKhen}</b> đề tài tiêu biểu.</p>");
            sb.AppendLine("<p class='doc-p'><b>3. Xét đề nghị khen thưởng đối với cán bộ hướng dẫn và tập thể:</b> Thực hiện đối chiếu chặt chẽ tỷ lệ tham gia NCKH của đơn vị và thành tích hướng dẫn theo Quy định số 3217/QyĐ-HV.</p>");
            sb.AppendLine($"<p class='doc-p'><b>4. Đề tài đề cử, đạt giải thưởng ngoài Học viện:</b> Đề cử <b>{tongDeCu}</b> đề tài xuất sắc tham dự giải thưởng KH&amp;CN các cấp; đạt giải: <b>{tongDatGiai}</b> đề tài./.</p>");

            sb.AppendLine(DocumentExportHelper.BuildRecipientAndSignatureHtml(
                new[]
                {
                    "Thủ trưởng Học viện (để b/c);",
                    "Các khoa, viện, trung tâm;",
                    "Các đơn vị quản lý học viên;",
                    "Lưu: P6."
                },
                "TRƯỞNG PHÒNG"));
            sb.AppendLine("</section>");

            sb.AppendLine("<section class='doc-section landscape'>");
            sb.AppendLine("<div class='doc-title-block'>");
            sb.AppendLine("<div class='doc-title-main'>Phụ lục I</div>");
            sb.AppendLine("<div class='doc-title-sub'>KẾT QUẢ NGHIỆM THU ĐỀ TÀI THEO KHOA, VIỆN</div>");
            sb.AppendLine($"<div class='fs-13 fs-i'>(Kèm theo Báo cáo số {DocumentExportHelper.H(soHieuBc)} ngày {DateTime.Today:dd/MM/yyyy} của Phòng KHQS)</div>");
            sb.AppendLine("</div>");

            sb.AppendLine(@"<table class='grid fs-13'>
                <thead>
                    <tr>
                        <th style='width:6%;'>TT</th>
                        <th style='width:30%;'>Đơn vị</th>
                        <th style='width:10%;'>Số đề tài</th>
                        <th style='width:9%;'>Xuất sắc</th>
                        <th style='width:9%;'>Giỏi</th>
                        <th style='width:9%;'>Khá</th>
                        <th style='width:9%;'>Đạt</th>
                        <th style='width:9%;'>Công bố</th>
                        <th style='width:9%;'>Sản phẩm</th>
                    </tr>
                </thead>
                <tbody>");
            int stt = 1;
            foreach (var r in rows)
            {
                sb.AppendLine($@"<tr>
                    <td class='ta-c'>{stt++}</td>
                    <td>{DocumentExportHelper.H($"{r.MaDonVi} – {r.TenDonVi}")}</td>
                    <td class='ta-c'>{r.TongDT}</td>
                    <td class='ta-c'>{r.XS}</td>
                    <td class='ta-c'>{r.Gioi}</td>
                    <td class='ta-c'>{r.Kha}</td>
                    <td class='ta-c'>{r.Dat}</td>
                    <td class='ta-c'>{r.CongBo}</td>
                    <td class='ta-c'>{r.SanPham}</td>
                </tr>");
            }
            sb.AppendLine($@"<tr class='sum-row'>
                <td class='ta-c'>&nbsp;</td>
                <td class='ta-c'>Tổng</td>
                <td class='ta-c'>{tongDt}</td>
                <td class='ta-c'>{tongXs}</td>
                <td class='ta-c'>{tongGioi}</td>
                <td class='ta-c'>{tongKha}</td>
                <td class='ta-c'>{tongDat}</td>
                <td class='ta-c'>{tongCb}</td>
                <td class='ta-c'>{tongSp}</td>
            </tr>");
            sb.AppendLine("</tbody></table>");
            sb.AppendLine("</section>");
        }

        // Ghi vết kết xuất báo cáo vào NhatKy
        await _control.GhiNhatKyAsync(maTaiKhoan, "EXPORT_REPORT", "BaoCaoThongKe", $"{loaiBaoCao}:{maNamHoc}", null, new { loaiBaoCao, maNamHoc, dot });

        string html = DocumentExportHelper.WrapSectionsAsHtmlDocument(
            browserTitle,
            $"BC-{loaiBaoCao}-{maNamHoc}",
            sb.ToString(),
            defaultLandscape: false,
            portraitMargins: "2.5cm 1.5cm 2cm 3.5cm",
            landscapeMargins: "2.5cm 1.5cm 2cm 2.5cm");

        return Content(html, "text/html; charset=utf-8");
    }

    // 3. Tra cứu đề tài đa tiêu chí (tuân thủ quyền riêng tư mục 4.6.10: không lộ kỷ luật cá nhân, ẩn nội dung đề tài Mật với người không có quyền)
    [HttpGet("search-topics")]
    public async Task<IActionResult> SearchTopics(
        [FromQuery] string? maNamHoc = null,
        [FromQuery] string? maDonVi = null,
        [FromQuery] string? tuKhoa = null)
    {
        var user = PasswordAndJwtHelper.GetCurrentUser(User);
        using var conn = _db.CreateConnection();

        var list = (await conn.QueryAsync<dynamic>(@"
            SELECT dt.IdDeTai, dt.MaDeTai, dt.TenDeTai, dt.LinhVuc, dt.MucTieu, dt.TrangThai,
                   dt.MaNamHoc, dt.MaDonVi, dv.TenDonVi, dt.MucDoMat, bb.DiemTrungBinh, bb.XepLoai,
                   (SELECT STRING_AGG(hv.HoTen, N', ') FROM ThanhVienDeTai tv JOIN HocVien hv ON hv.MaHocVien = tv.MaHocVien WHERE tv.IdDeTai = dt.IdDeTai) AS NhomHocVien,
                   (SELECT STRING_AGG(cb.HoTen, N', ') FROM HuongDanDeTai hd JOIN CanBo cb ON cb.MaCanBo = hd.MaCanBo WHERE hd.IdDeTai = dt.IdDeTai) AS CanBoHuongDan
            FROM DeTai dt
            JOIN DonVi dv ON dv.MaDonVi = dt.MaDonVi
            LEFT JOIN BienBanNghiemThu bb ON bb.IdDeTai = dt.IdDeTai
            ORDER BY dt.MaNamHoc DESC, dt.IdDeTai DESC")).ToList();

        if (!string.IsNullOrWhiteSpace(maNamHoc))
            list = list.Where(x => (string)x.MaNamHoc == maNamHoc).ToList();

        if (!string.IsNullOrWhiteSpace(maDonVi))
            list = list.Where(x => (string)x.MaDonVi == maDonVi).ToList();

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            string kw = tuKhoa.Trim().ToLowerInvariant();
            list = list.Where(x =>
                ($"{x.MaDeTai} {x.TenDeTai} {x.LinhVuc} {x.NhomHocVien} {x.CanBoHuongDan}").ToLowerInvariant().Contains(kw)
            ).ToList();
        }

        // Che mục tiêu chi tiết nếu đề tài ở mức Mật và người dùng không có thẩm quyền
        var output = new List<object>();
        foreach (var item in list)
        {
            bool canSee = await _control.CoQuyenXemToanVanDeTaiAsync(user, (int)item.IdDeTai);
            output.Add(new
            {
                item.IdDeTai,
                item.MaDeTai,
                item.TenDeTai,
                item.LinhVuc,
                MucTieu = canSee ? (string)item.MucTieu : "[Nội dung hạn chế theo mức độ mật của đề tài]",
                item.TrangThai,
                item.MaNamHoc,
                item.MaDonVi,
                item.TenDonVi,
                item.MucDoMat,
                item.DiemTrungBinh,
                item.XepLoai,
                item.NhomHocVien,
                item.CanBoHuongDan,
                CoQuyenXemToanVan = canSee
            });
        }

        return Ok(output);
    }
}
