using System.Text.RegularExpressions;
using FsCheck.Xunit;
using QLDeTaiNCKH.Api.Shared;

namespace QLDeTaiNCKH.Tests.Unit;

/// <summary>
/// Mục 5 (Property-Based & Fuzz Testing - Backend): Tự động sinh hàng nghìn bộ đầu vào ngẫu nhiên
/// bằng FsCheck để kiểm chứng các bất biến toán học (Invariants) không bao giờ bị phá vỡ.
/// </summary>
public class PropertyBasedRuleFuzzTests
{
    private static int GradeRank(string xepLoai) => xepLoai switch
    {
        "Không đạt" => 0,
        "Đạt" => 1,
        "Khá" => 2,
        "Giỏi" => 3,
        "Xuất sắc" => 4,
        _ => -1
    };

    [Property(MaxTest = 500)]
    public bool Invariant_BonusPointCap_NeverNegative_And_NeverExceedsCumulativeTen(ushort rawDaCong, ushort rawDiemGiai)
    {
        decimal daCong = (rawDaCong % 250) / 10m;   // 0.0 .. 24.9
        decimal diemGiai = (rawDiemGiai % 150) / 10m; // 0.0 .. 14.9

        decimal duocCong = RuleEngineService.TinhDiemCongSauTran(daCong, diemGiai, 10.0m);

        bool nonNegative = duocCong >= 0m;
        bool notOverPrize = duocCong <= diemGiai;
        bool respectsCap = daCong >= 10.0m
            ? duocCong == 0m
            : daCong + duocCong <= 10.0m;

        return nonNegative && notOverPrize && respectsCap;
    }

    [Property(MaxTest = 500)]
    public bool Invariant_AcceptanceClassification_IsStrictlyMonotonic(ushort rawDiem1, ushort rawDiem2)
    {
        decimal d1 = (rawDiem1 % 10001) / 100m; // 0.00 .. 100.00
        decimal d2 = (rawDiem2 % 10001) / 100m;
        if (d1 > d2) (d1, d2) = (d2, d1);

        int rank1 = GradeRank(RuleEngineService.XepLoaiNghiemThu(d1));
        int rank2 = GradeRank(RuleEngineService.XepLoaiNghiemThu(d2));

        return rank1 >= 0 && rank2 >= 0 && rank1 <= rank2;
    }

    [Property(MaxTest = 500)]
    public bool Invariant_TopicCodeFormat_IsUniquePerSequence_And_MatchesStandardRegex(
        byte yearOffset,
        byte unitIndex,
        ushort rawStt1,
        ushort rawStt2)
    {
        string[] units = { "V4", "K11", "K1", "K2", "BM_HTTT" };
        int startYear = 2020 + (yearOffset % 30);
        string maNamHoc = $"{startYear}-{startYear + 1}";
        string maDonVi = units[unitIndex % units.Length];

        int stt1 = (rawStt1 % 500) + 1;
        int stt2 = (rawStt2 % 500) + 1;

        string code1 = RuleEngineService.DinhDangMaDeTai(maNamHoc, maDonVi, stt1);
        string code2 = RuleEngineService.DinhDangMaDeTai(maNamHoc, maDonVi, stt2);

        bool patternOk = Regex.IsMatch(code1, @"^\d{2}\.[A-Z0-9_]+\.\d{2,}$")
                      && Regex.IsMatch(code2, @"^\d{2}\.[A-Z0-9_]+\.\d{2,}$");
        bool uniquenessOk = (stt1 == stt2) == (code1 == code2);

        return patternOk && uniquenessOk;
    }

    [Property(MaxTest = 500)]
    public bool Invariant_RewardQuota_AlwaysPositive_And_MonotonicWithTopicCount(
        ushort rawCount1,
        ushort rawCount2,
        byte rawPercent)
    {
        int n1 = rawCount1 % 1000;
        int n2 = rawCount2 % 1000;
        if (n1 > n2) (n1, n2) = (n2, n1);

        int pct = (rawPercent % 100) + 1; // 1% .. 100%

        int q1 = RuleEngineService.TinhSoSuatChiTieuKhenThuong(n1, pct);
        int q2 = RuleEngineService.TinhSoSuatChiTieuKhenThuong(n2, pct);

        return q1 >= 1 && q2 >= q1;
    }

    [Property(MaxTest = 500)]
    public bool Fuzz_Round2Adjustment_OnlyAcceptsWhitelistedTypes_WhileRound1AcceptsAll(string? fuzzedType)
    {
        bool round1Ok = RuleEngineService.LaDieuChinhHopLeTheoDot(1, fuzzedType);

        var whitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Đổi thành viên",
            "Đổi CBHD",
            "Sửa chính tả"
        };
        bool expectedRound2 = string.IsNullOrWhiteSpace(fuzzedType) || whitelist.Contains(fuzzedType.Trim());
        bool actualRound2 = RuleEngineService.LaDieuChinhHopLeTheoDot(2, fuzzedType);

        return round1Ok && (actualRound2 == expectedRound2);
    }

    [Property(MaxTest = 500)]
    public bool Fuzz_PasswordVerification_NeverThrowsOnArbitraryOrCorruptedStrings(string? pwd, string? hash)
    {
        // Kiểm tra cả chuỗi ngẫu nhiên lẫn tiền tố PBKDF2$ bị hỏng định dạng Base64
        bool r1 = PasswordAndJwtHelper.VerifyPassword(pwd ?? "", hash ?? "");
        bool r2 = PasswordAndJwtHelper.VerifyPassword(pwd ?? "", "PBKDF2$" + (hash ?? "!!!") + "$xyz");
        return !r1 && !r2;
    }
}
