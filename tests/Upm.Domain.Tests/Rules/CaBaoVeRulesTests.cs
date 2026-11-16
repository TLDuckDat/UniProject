using Upm.Domain.Common;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Cấu hình giờ các ca của đợt (Phần 11.6b · A3): đánh số liên tục, giờ hợp lệ, không chồng giờ.</summary>
public class CaBaoVeRulesTests
{
    private static TimeOnly G(int gio, int phut = 0) => new(gio, phut);

    [Fact]
    public void Ca_lien_tuc_tu_1_va_gio_tang_dan_duoc_chap_nhan()
    {
        CaBaoVeRules.KiemTra([new CaGio(1, G(7, 30), G(9, 30)), new CaGio(2, G(9, 30), G(11, 30))]);
    }

    [Fact]
    public void Ca_nhap_khong_theo_thu_tu_van_duoc_chap_nhan_khi_sap_xep_dung()
    {
        CaBaoVeRules.KiemTra([new CaGio(2, G(9, 30), G(11, 30)), new CaGio(1, G(7, 30), G(9, 30))]);
    }

    [Fact]
    public void Thieu_ca_1_bi_tu_choi()
    {
        var e = Assert.Throws<DomainException>(() => CaBaoVeRules.KiemTra([new CaGio(2, G(7, 30), G(9, 30))]));
        Assert.Equal("UPM_CA_KHONG_LIEN_TUC", e.Code);
    }

    [Fact]
    public void Trung_so_ca_bi_tu_choi()
    {
        var e = Assert.Throws<DomainException>(() => CaBaoVeRules.KiemTra(
            [new CaGio(1, G(7, 30), G(9, 30)), new CaGio(1, G(9, 30), G(11, 30))]));
        Assert.Equal("UPM_CA_KHONG_LIEN_TUC", e.Code);
    }

    [Fact]
    public void Gio_bat_dau_khong_truoc_gio_ket_thuc_bi_tu_choi()
    {
        var e = Assert.Throws<DomainException>(() => CaBaoVeRules.KiemTra([new CaGio(1, G(9, 30), G(9, 30))]));
        Assert.Equal("UPM_CA_GIO_KHONG_HOP_LE", e.Code);
    }

    [Fact]
    public void Ca_chong_gio_ca_truoc_bi_tu_choi()
    {
        var e = Assert.Throws<DomainException>(() => CaBaoVeRules.KiemTra(
            [new CaGio(1, G(7, 30), G(9, 30)), new CaGio(2, G(9, 0), G(11, 0))]));
        Assert.Equal("UPM_CA_CHONG_GIO", e.Code);
    }

    [Fact]
    public void Danh_sach_rong_bi_tu_choi()
    {
        var e = Assert.Throws<DomainException>(() => CaBaoVeRules.KiemTra([]));
        Assert.Equal("UPM_CA_RONG", e.Code);
    }
}
