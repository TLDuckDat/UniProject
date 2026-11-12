using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Mở phiên (Phần 11.5): hạn nộp minh chứng vắng có lý do E06 (5 ngày làm việc).</summary>
public class MoPhienRulesTests
{
    [Fact]
    public void E06_han_5_ngay_lam_viec_tu_thu_nam_la_thu_nam_tuan_sau()
    {
        // 2027-01-07 là thứ Năm → 5 ngày làm việc: T6, T2, T3, T4, T5 → 2027-01-14.
        Assert.Equal(new DateOnly(2027, 1, 14), MoPhienRules.HanNopMinhChung(new DateOnly(2027, 1, 7)));
    }

    [Fact]
    public void E06_bo_qua_thu_bay_va_chu_nhat()
    {
        // 2027-01-08 là thứ Sáu → T2(11), T3(12), T4(13), T5(14), T6(15).
        Assert.Equal(new DateOnly(2027, 1, 15), MoPhienRules.HanNopMinhChung(new DateOnly(2027, 1, 8)));
    }

    [Fact]
    public void E06_so_ngay_lay_tu_RuleSet_khong_hard_code()
    {
        // 2027-01-07 (thứ Năm), 3 ngày làm việc: T6(8), T2(11), T3(12) → 2027-01-12.
        var ruleSet = new Upm.Domain.Entities.RuleSet { MaRuleSet = "TEST", SoNgayNopMinhChungVang = 3 };
        var tham = ThamSoQuyChe.Tu(ruleSet);
        Assert.Equal(3, tham.SoNgayNopMinhChungVang);
        Assert.Equal(new DateOnly(2027, 1, 12),
            MoPhienRules.HanNopMinhChung(new DateOnly(2027, 1, 7), tham.SoNgayNopMinhChungVang));
    }

    [Fact]
    public void E06_RuleSet_mac_dinh_5_ngay()
    {
        Assert.Equal(5, new Upm.Domain.Entities.RuleSet().SoNgayNopMinhChungVang);
    }
}
