using System.Globalization;
using System.Net;
using System.Text;

namespace QLDeTaiNCKH.Api.Shared;

/// <summary>
/// Bộ dựng văn bản &amp; mẫu biểu hành chính chuẩn Nghị định 30/2020/NĐ-CP và Bộ mẫu biểu KHQS (BMxx.KHQS.04).
/// Đảm bảo khớp 100% phông chữ Times New Roman, cỡ chữ (11pt–18pt), lề trang A4 dọc/ngang, bảng nền trắng viền đen 1px và bố cục chữ ký.
/// </summary>
public static class DocumentExportHelper
{
    public static string H(object? value)
    {
        var s = value?.ToString();
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }

    public static string FormatVnNumber(decimal value, int decimals = 2)
    {
        var vi = CultureInfo.GetCultureInfo("vi-VN");
        return value.ToString($"N{decimals}", vi);
    }

    public static string FormatMoney(decimal value)
    {
        var vi = CultureInfo.GetCultureInfo("vi-VN");
        return value.ToString("#,##0", vi);
    }

    public static string FormatDateLine(DateTime date, string location = "Hà Nội", bool includeLocation = true)
    {
        string prefix = includeLocation ? $"{H(location)}, ngày " : "Ngày ";
        return $"{prefix}{date:dd} tháng {date:MM} năm {date:yyyy}";
    }

    public static string ToRoman(int number) => number switch
    {
        1 => "I",
        2 => "II",
        3 => "III",
        4 => "IV",
        5 => "V",
        6 => "VI",
        7 => "VII",
        8 => "VIII",
        9 => "IX",
        10 => "X",
        11 => "XI",
        12 => "XII",
        _ => number.ToString()
    };

    /// <summary>
    /// Mẫu Quốc hiệu &amp; Tiêu ngữ 2 cột chuẩn Nghị định 30/2020/NĐ-CP (dùng cho Quyết định cấp Học viện, Báo cáo, Văn bản cấp Phòng/Khoa/Tiểu ban).
    /// </summary>
    public static string BuildNationalHeaderHtml(
        string agencyUpper,
        string agencyMainBold,
        string? soHieu,
        DateTime ngayKy,
        bool showNumberLine = true,
        string location = "Hà Nội")
    {
        string soLine = showNumberLine
            ? $"<div class='hdr-meta'>Số: {H(string.IsNullOrWhiteSpace(soHieu) ? "....../......" : soHieu)}</div>"
            : "<div class='hdr-meta'>&nbsp;</div>";

        return $@"<table class='hdr-table'>
            <tr>
                <td style='width:44%;padding:0 2px 0 0;'>
                    <div class='hdr-upper'>{H(agencyUpper)}</div>
                    <div class='hdr-agency'>{H(agencyMainBold)}</div>
                    <div class='agency-line'></div>
                    {soLine}
                </td>
                <td style='width:56%;padding:0;'>
                    <div class='hdr-motto-upper'>CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM</div>
                    <div class='hdr-motto-sub'><span class='motto-underline'>Độc lập - Tự do - Hạnh phúc</span></div>
                    <div class='hdr-date'>{FormatDateLine(ngayKy, location, true)}</div>
                </td>
            </tr>
        </table>";
    }

    /// <summary>
    /// Mẫu đầu trang 2 cột ngang KHÔNG Quốc hiệu (dùng cho BM03/Mẫu 02 Phiếu đăng ký, BM08 Phiếu báo cáo tiến độ, BM16b Tóm tắt báo cáo).
    /// </summary>
    public static string BuildTwoColumnFormHeaderHtml(
        string leftLine1,
        string leftLine2Bold,
        string rightTitleLinesHtml,
        int rightFontPt = 14)
    {
        return $@"<table class='hdr-table'>
            <tr>
                <td style='width:45%;padding:0 4px 0 0;'>
                    <div class='hdr-upper'>{H(leftLine1)}</div>
                    <div class='hdr-agency'>{H(leftLine2Bold)}</div>
                    <div class='agency-line'></div>
                </td>
                <td style='width:55%;font-size:{rightFontPt}pt;font-weight:bold;line-height:1.35;padding:0;'>
                    {rightTitleLinesHtml}
                </td>
            </tr>
        </table>";
    }

    /// <summary>
    /// Khối tiêu đề chính văn bản (14pt in đậm, căn giữa, có đường kẻ ngang ngắn phía dưới khi cần).
    /// </summary>
    public static string BuildTitleBlockHtml(string mainTitleUpper, string? subTitleBold = null, string? subTitleLine2Bold = null, bool withDividerLine = true)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<div class='doc-title-block'>");
        sb.AppendLine($"<div class='doc-title-main'>{H(mainTitleUpper)}</div>");
        if (!string.IsNullOrWhiteSpace(subTitleBold))
        {
            sb.AppendLine($"<div class='doc-title-sub'>{H(subTitleBold)}</div>");
        }
        if (!string.IsNullOrWhiteSpace(subTitleLine2Bold))
        {
            sb.AppendLine($"<div class='doc-title-sub'>{H(subTitleLine2Bold)}</div>");
        }
        if (withDividerLine)
        {
            sb.AppendLine("<div class='title-line'></div>");
        }
        sb.AppendLine("</div>");
        return sb.ToString();
    }

    /// <summary>
    /// Khối Nơi nhận (trái 12pt đậm nghiêng + 11pt danh mục) &amp; Chức vụ, Chữ ký người ký (phải 14pt in hoa đậm).
    /// </summary>
    public static string BuildRecipientAndSignatureHtml(
        IEnumerable<string> noiNhanItems,
        string chucVuQuyenHanHtml,
        string? hoTenNguoiKy = null)
    {
        var itemsHtml = string.Join("", noiNhanItems.Select(x => $"<div>- {H(x)}</div>"));
        string signerLine = !string.IsNullOrWhiteSpace(hoTenNguoiKy)
            ? $"<div class='sig-name'>{H(hoTenNguoiKy)}</div>"
            : "<div class='sig-placeholder'>(Ký, ghi rõ cấp bậc, họ tên)</div>";

        return $@"<table class='sig-table'>
            <tr>
                <td style='width:52%;text-align:left;'>
                    <div class='noi-nhan-heading'>Nơi nhận:</div>
                    <div class='noi-nhan-list'>{itemsHtml}</div>
                </td>
                <td style='width:48%;text-align:center;'>
                    <div class='sig-authority'>{chucVuQuyenHanHtml}</div>
                    <div class='sig-space'></div>
                    {signerLine}
                </td>
            </tr>
        </table>";
    }

    /// <summary>
    /// Bao đóng toàn bộ các phân đoạn trang (.doc-section.portrait / .doc-section.landscape) thành tài liệu HTML/Print/Word hoàn chỉnh.
    /// </summary>
    public static string WrapSectionsAsHtmlDocument(
        string browserTitle,
        string fileSlug,
        string sectionsHtml,
        bool defaultLandscape = false,
        string portraitMargins = "2.5cm 1.5cm 2cm 3cm",
        string landscapeMargins = "2.5cm 1.5cm 2cm 2.5cm")
    {
        string defaultOrientation = defaultLandscape ? "landscape" : "portrait";
        string defaultMargins = defaultLandscape ? landscapeMargins : portraitMargins;
        string safeFileName = string.IsNullOrWhiteSpace(fileSlug) ? "mau-bieu-nckh" : fileSlug;

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang='vi'><head><meta charset='utf-8'/>");
        sb.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'/>");
        sb.AppendLine($"<title>{H(browserTitle)}</title>");
        sb.AppendLine($@"<style>
            @page {{
                size: A4 {defaultOrientation};
                margin: {defaultMargins};
            }}
            @page portrait_page {{
                size: A4 portrait;
                margin: {portraitMargins};
            }}
            @page landscape_page {{
                size: A4 landscape;
                margin: {landscapeMargins};
            }}
            html, body {{
                margin: 0;
                padding: 0;
                background: #e5e7eb;
                color: #000000;
            }}
            .no-print {{
                position: sticky;
                top: 0;
                z-index: 50;
                display: flex;
                align-items: center;
                justify-content: space-between;
                gap: 12px;
                padding: 8px 20px;
                background: #075d3d;
                color: #ffffff;
                border-bottom: 2px solid #fcbb00;
                font-family: 'Times New Roman', Times, serif;
                font-size: 12pt;
            }}
            .no-print .toolbar-actions {{
                display: flex;
                gap: 8px;
            }}
            .no-print button {{
                padding: 5px 14px;
                border: 1px solid #ffffff;
                border-radius: 4px;
                background: #ffffff;
                color: #075d3d;
                font-family: 'Times New Roman', Times, serif;
                font-size: 11.5pt;
                font-weight: bold;
                cursor: pointer;
            }}
            .no-print button.secondary {{
                background: #fcbb00;
                border-color: #fcbb00;
                color: #000000;
            }}
            .doc-root, .doc-root * {{
                font-family: 'Times New Roman', Times, serif !important;
                color: #000000;
                box-sizing: border-box;
            }}
            .doc-root {{
                padding: 16px 0 32px 0;
                font-size: 14pt;
                line-height: 1.35;
            }}
            .doc-section {{
                background: #ffffff;
                margin: 0 auto 20px auto;
                box-shadow: 0 2px 10px rgba(0, 0, 0, 0.14);
            }}
            .doc-section.portrait {{
                width: 210mm;
                min-height: 297mm;
                padding: {portraitMargins};
            }}
            .doc-section.landscape {{
                width: 297mm;
                min-height: 210mm;
                padding: {landscapeMargins};
            }}
            .hdr-table {{
                width: 100%;
                border-collapse: collapse;
                margin-bottom: 12pt;
                font-size: 13pt;
                line-height: 1.3;
            }}
            .hdr-table td {{
                border: none;
                vertical-align: top;
                text-align: center;
                padding: 0 4px;
                background: #ffffff;
            }}
            .hdr-upper {{
                font-size: 13pt;
                font-weight: normal;
                text-transform: uppercase;
                white-space: nowrap;
                letter-spacing: -0.25px;
            }}
            .hdr-agency {{
                font-size: 13pt;
                font-weight: bold;
                text-transform: uppercase;
                letter-spacing: -0.2px;
            }}
            .agency-line {{
                width: 38%;
                height: 0;
                border-bottom: 1px solid #000000;
                margin: 2px auto 5px auto;
            }}
            .hdr-meta {{
                font-size: 13pt;
                font-weight: normal;
                margin-top: 3pt;
            }}
            .hdr-motto-upper {{
                font-size: 13pt;
                font-weight: bold;
                text-transform: uppercase;
                white-space: nowrap;
                letter-spacing: -0.3px;
            }}
            .hdr-motto-sub {{
                font-size: 13pt;
                font-weight: bold;
            }}
            .motto-underline {{
                display: inline-block;
                border-bottom: 1px solid #000000;
                padding-bottom: 1px;
            }}
            .hdr-date {{
                font-size: 13pt;
                font-style: italic;
                margin-top: 5pt;
            }}
            .doc-title-block {{
                text-align: center;
                margin: 8pt 0 12pt 0;
            }}
            .doc-title-main {{
                font-size: 14pt;
                font-weight: bold;
                text-transform: uppercase;
                line-height: 1.35;
            }}
            .doc-title-sub {{
                font-size: 14pt;
                font-weight: bold;
                line-height: 1.35;
            }}
            .title-line {{
                width: 28%;
                height: 0;
                border-bottom: 1px solid #000000;
                margin: 4px auto 0 auto;
            }}
            .doc-authority-center {{
                font-size: 14pt;
                font-weight: bold;
                text-align: center;
                text-transform: uppercase;
                margin: 10pt 0 8pt 0;
            }}
            .doc-p {{
                font-size: 14pt;
                line-height: 1.38;
                text-align: justify;
                text-indent: 1cm;
                margin: 0 0 5pt 0;
            }}
            .doc-p.no-indent {{
                text-indent: 0;
            }}
            .doc-p.italic {{
                font-style: italic;
            }}
            .doc-p.center {{
                text-align: center;
                text-indent: 0;
            }}
            .doc-section-heading {{
                font-size: 14pt;
                font-weight: bold;
                margin: 8pt 0 4pt 0;
                text-align: left;
            }}
            table.grid {{
                width: 100%;
                border-collapse: collapse;
                margin: 6pt 0 10pt 0;
                font-size: 12pt;
                line-height: 1.3;
                background: #ffffff;
            }}
            table.grid.fs-13 {{
                font-size: 13pt;
            }}
            table.grid.fs-11 {{
                font-size: 11pt;
            }}
            table.grid th, table.grid td {{
                border: 1px solid #000000;
                padding: 4px 5px;
                vertical-align: top;
                background: #ffffff;
                color: #000000;
                word-break: normal;
                overflow-wrap: break-word;
            }}
            table.grid th {{
                font-weight: bold;
                text-align: center;
                vertical-align: middle;
                background: #ffffff;
                overflow-wrap: normal;
            }}
            table.grid tr.sum-row td {{
                font-weight: bold;
                background: #ffffff;
            }}
            .sig-table {{
                width: 100%;
                border-collapse: collapse;
                margin-top: 12pt;
                page-break-inside: avoid;
            }}
            .sig-table td {{
                border: none;
                vertical-align: top;
                padding: 0 4px;
                background: #ffffff;
            }}
            .noi-nhan-heading {{
                font-size: 12pt;
                font-weight: bold;
                font-style: italic;
                margin-bottom: 2pt;
            }}
            .noi-nhan-list {{
                font-size: 11pt;
                line-height: 1.3;
            }}
            .sig-authority {{
                font-size: 14pt;
                font-weight: bold;
                text-transform: uppercase;
                line-height: 1.3;
            }}
            .sig-space {{
                height: 68px;
            }}
            .sig-name {{
                font-size: 14pt;
                font-weight: bold;
            }}
            .sig-placeholder {{
                font-size: 13pt;
                font-style: italic;
            }}
            .fs-18 {{ font-size: 18pt !important; }}
            .fs-16 {{ font-size: 16pt !important; }}
            .fs-14 {{ font-size: 14pt !important; }}
            .fs-13 {{ font-size: 13pt !important; }}
            .fs-12 {{ font-size: 12pt !important; }}
            .fs-11 {{ font-size: 11pt !important; }}
            .fw-b {{ font-weight: bold !important; }}
            .fs-i {{ font-style: italic !important; }}
            .ta-c {{ text-align: center !important; }}
            .ta-l {{ text-align: left !important; }}
            .ta-r {{ text-align: right !important; }}
            .ta-j {{ text-align: justify !important; }}
            @media print {{
                html, body {{
                    background: #ffffff !important;
                }}
                .no-print {{
                    display: none !important;
                }}
                .doc-root {{
                    padding: 0 !important;
                }}
                .doc-section {{
                    width: auto !important;
                    min-height: 0 !important;
                    margin: 0 !important;
                    padding: 0 !important;
                    box-shadow: none !important;
                }}
                .doc-section.portrait {{
                    page: portrait_page;
                }}
                .doc-section.landscape {{
                    page: landscape_page;
                }}
                .doc-section + .doc-section {{
                    break-before: page;
                    page-break-before: always;
                }}
            }}
        </style></head><body>");

        sb.AppendLine($@"<div class='no-print'>
            <div><b>{H(browserTitle)}</b></div>
            <div class='toolbar-actions'>
                <button type='button' onclick='window.print()'>In văn bản / Lưu PDF</button>
                <button type='button' class='secondary' onclick='downloadWordDoc()'>Tải bản Word (.doc)</button>
            </div>
        </div>");

        sb.AppendLine($"<div class='doc-root' id='docRoot'>{sectionsHtml}</div>");

        sb.AppendLine($@"<script>
            function downloadWordDoc() {{
                var root = document.getElementById('docRoot').cloneNode(true);
                var sections = root.querySelectorAll('.doc-section');
                for (var i = 0; i < sections.length; i++) {{
                    var isLand = sections[i].classList.contains('landscape');
                    sections[i].className = isLand ? 'WordSectionLandscape' : 'WordSectionPortrait';
                    if (i > 0) {{
                        var br = document.createElement('br');
                        br.setAttribute('clear', 'all');
                        br.style.pageBreakBefore = 'always';
                        br.style.msoBreakType = 'section-break';
                        sections[i].parentNode.insertBefore(br, sections[i]);
                    }}
                }}
                var wordCss = ""@page WordSectionPortrait {{ size: 595.3pt 841.9pt; margin: {portraitMargins}; }} div.WordSectionPortrait {{ page: WordSectionPortrait; }} "" +
                              ""@page WordSectionLandscape {{ size: 841.9pt 595.3pt; mso-page-orientation: landscape; margin: {landscapeMargins}; }} div.WordSectionLandscape {{ page: WordSectionLandscape; }} "" +
                              ""body, div, p, table, th, td {{ font-family: 'Times New Roman', serif; color: #000000; }} "" +
                              ""table.grid {{ width: 100%; border-collapse: collapse; }} table.grid th, table.grid td {{ border: 1pt solid #000000; padding: 4pt 6pt; background: #ffffff; }}"";
                var html = ""<html xmlns:o='urn:schemas-microsoft-com:office:office' xmlns:w='urn:schemas-microsoft-com:office:word' xmlns='http://www.w3.org/TR/REC-html40'><head><meta charset='utf-8'><style>"" + wordCss + ""</style></head><body>"" + root.innerHTML + ""</body></html>"";
                var blob = new Blob(['\ufeff', html], {{ type: 'application/msword;charset=utf-8' }});
                var a = document.createElement('a');
                a.href = URL.createObjectURL(blob);
                a.download = '{H(safeFileName)}.doc';
                document.body.appendChild(a);
                a.click();
                document.body.removeChild(a);
            }}
        </script>");

        sb.AppendLine("</body></html>");
        return sb.ToString();
    }

    /// <summary>
    /// Hàm tương thích ngược cho các văn bản chuẩn 1 phân đoạn dọc.
    /// </summary>
    public static string BuildOfficialHtmlDocument(
        string documentTitle,
        string soHieu,
        string tieuDeChinh,
        string phuDe,
        string bodyHtml,
        string nguoiKy = "KT. GIÁM ĐỐC<br/>PHÓ GIÁM ĐỐC")
    {
        var section = new StringBuilder();
        section.AppendLine("<section class='doc-section portrait'>");
        section.AppendLine(BuildNationalHeaderHtml("BỘ QUỐC PHÒNG", "HỌC VIỆN KỸ THUẬT QUÂN SỰ", soHieu, DateTime.Today));
        section.AppendLine(BuildTitleBlockHtml(tieuDeChinh, phuDe));
        section.AppendLine(bodyHtml);
        section.AppendLine(BuildRecipientAndSignatureHtml(
            new[]
            {
                "Thủ trưởng Học viện (để b/c);",
                "Các khoa, viện, trung tâm;",
                "Các đơn vị quản lý học viên;",
                "Lưu: VT, P6."
            },
            H(nguoiKy).Replace("&lt;br/&gt;", "<br/>")));
        section.AppendLine("</section>");
        return WrapSectionsAsHtmlDocument(documentTitle, soHieu.Replace('/', '-'), section.ToString());
    }
}
