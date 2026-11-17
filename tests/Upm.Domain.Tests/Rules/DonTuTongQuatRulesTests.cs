using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Phần 13.4 · Khung đơn tổng quát: hạn xử lý theo cấu hình và khớp vai trò duyệt.</summary>
public sealed class DonTuTongQuatRulesTests
{
    [Fact]
    public void C03_han_xu_ly_la_ngay_gui_cong_so_ngay_cau_hinh()
    {
        Assert.Equal(new DateOnly(2026, 11, 25), DonTuTongQuatRules.HanXuLy(new DateOnly(2026, 11, 18), 7));
        Assert.Equal(new DateOnly(2026, 12, 1), DonTuTongQuatRules.HanXuLy(new DateOnly(2026, 11, 30), 1));
    }

    [Fact]
    public void C03_so_ngay_xu_ly_khong_duong_bi_chan()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DonTuTongQuatRules.HanXuLy(new DateOnly(2026, 11, 18), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => DonTuTongQuatRules.HanXuLy(new DateOnly(2026, 11, 18), -3));
    }

    [Theory]
    [InlineData(VaiTroDuyetDon.GVHD, true, false, false, true)]
    [InlineData(VaiTroDuyetDon.GVHD, false, true, true, false)]
    [InlineData(VaiTroDuyetDon.TruongBoMon, false, true, false, true)]
    [InlineData(VaiTroDuyetDon.TruongBoMon, true, false, true, false)]
    [InlineData(VaiTroDuyetDon.PhongDaoTao, false, false, true, true)]
    [InlineData(VaiTroDuyetDon.PhongDaoTao, true, true, false, false)]
    public void C03_vai_tro_duyet_phai_khop_cau_hinh_theo_loai(VaiTroDuyetDon cauHinh, bool gvhd, bool bm, bool pdt, bool duoc)
    {
        Assert.Equal(duoc, DonTuTongQuatRules.VaiTroKhopCauHinh(cauHinh, gvhd, bm, pdt));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Không đủ hồ sơ.", true)]
    public void C03_tu_choi_bat_buoc_ly_do(string? lyDo, bool hopLe)
    {
        Assert.Equal(hopLe, DonTuTongQuatRules.LyDoTuChoiHopLe(lyDo));
    }
}
