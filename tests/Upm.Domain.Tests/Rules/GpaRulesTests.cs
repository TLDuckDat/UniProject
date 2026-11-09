using Upm.Domain.Enums;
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

    [Fact]
    public void Hoc_lai_lan_gan_nhat_va_cao_nhat_cho_ket_qua_khac_nhau()
    {
        // HP 101: lần 1 đạt 3,0 (2 TC), lần 2 đạt 2,0 (2 TC). HP 102: đạt 4,0 (3 TC).
        IReadOnlyList<LanHocDiem> rows =
        [
            new(101, 1, 3.0m, 2, TrangThaiDiem.Dat, true),
            new(101, 2, 2.0m, 2, TrangThaiDiem.Dat, true),
            new(102, 1, 4.0m, 3, TrangThaiDiem.Dat, true),
        ];
        Assert.Equal(3.2m, GpaRules.GpaTinhLai(rows, CachLayDiemHocLai.LanGanNhat)); // (2×2 + 4×3)/5
        Assert.Equal(3.6m, GpaRules.GpaTinhLai(rows, CachLayDiemHocLai.CaoNhat));    // (3×2 + 4×3)/5
    }

    [Fact]
    public void Lan_hoc_gan_nhat_truot_thi_HP_khong_tinh_du_lan_cu_da_dat()
    {
        IReadOnlyList<LanHocDiem> rows =
        [
            new(101, 1, 4.0m, 2, TrangThaiDiem.Dat, true),
            new(101, 2, 0m, 2, TrangThaiDiem.Rot, true),
            new(102, 1, 2.0m, 2, TrangThaiDiem.Dat, true),
        ];
        // LanGanNhat: HP 101 chọn lần 2 (trượt) → loại; GPA = 2,0.
        Assert.Equal(2.0m, GpaRules.GpaTinhLai(rows, CachLayDiemHocLai.LanGanNhat));
        // CaoNhat: HP 101 chọn lần 1 (4,0) → GPA = (4×2 + 2×2)/4 = 3,0.
        Assert.Equal(3.0m, GpaRules.GpaTinhLai(rows, CachLayDiemHocLai.CaoNhat));
    }

    [Fact]
    public void R_GDQP_va_mon_khong_tinh_diem_khong_vao_GPA()
    {
        IReadOnlyList<LanHocDiem> rows =
        [
            new(201, 1, 4.0m, 3, TrangThaiDiem.Dat, false), // GDQP / không tính điểm
            new(202, 1, 3.0m, 3, TrangThaiDiem.R, true),    // R: không tính
            new(203, 1, 3.0m, 2, TrangThaiDiem.Dat, true),
        ];
        Assert.Equal(3.0m, GpaRules.GpaTinhLai(rows, CachLayDiemHocLai.LanGanNhat));
    }
}
