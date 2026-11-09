using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>GPA tích lũy thô cho K5 (bảng quyết định mục 7; làm tròn ở luật K5).</summary>
public sealed class GpaRulesTests
{
    [Fact]
    public void GPA_co_trong_so_theo_so_TC()
    {
        // (4 × 3 + 2 × 1) / 4 = 3,5
        var gpa = GpaRules.GpaTho([(4m, 3), (2m, 1)]);
        Assert.Equal(3.5m, gpa);
    }

    [Fact]
    public void GPA_bien_1_895_lam_tron_len_1_90_theo_K5()
    {
        // Tổng điểm = 1,895 × 1 → làm tròn half-up 2 số = 1,90 (đạt K5 ≥ 1,90).
        var gpaTho = GpaRules.GpaTho([(1.895m, 1)]);
        Assert.Equal(1.90m, LamTron.Gpa(gpaTho));
    }

    [Fact]
    public void Khong_co_hoc_phan_dat_thi_GPA_bang_0()
    {
        Assert.Equal(0m, GpaRules.GpaTho([]));
    }

    [Fact]
    public void So_TC_khong_duong_bi_tu_choi()
    {
        Assert.Throws<Upm.Domain.Common.DomainException>(() => GpaRules.GpaTho([(3m, 0)]));
    }
}
