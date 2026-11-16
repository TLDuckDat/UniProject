using Upm.Domain.Common;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Phiếu điểm (Phần 12.1): điểm 0–10 một chữ số thập phân; nhận xét bắt buộc (E09).</summary>
public class PhieuDiemRulesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(7.5)]
    [InlineData(10)]
    public void Diem_trong_khoang_mot_chu_so_duoc_nhan(double diem)
    {
        PhieuDiemRules.KiemTraDiem((decimal)diem);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(10.1)]
    public void Diem_ngoai_0_den_10_bi_tu_choi(double diem)
    {
        var e = Assert.Throws<DomainException>(() => PhieuDiemRules.KiemTraDiem((decimal)diem));
        Assert.Equal("UPM_DIEM_NGOAI_THANG_10", e.Code);
    }

    [Fact]
    public void Diem_hai_chu_so_thap_phan_bi_tu_choi()
    {
        var e = Assert.Throws<DomainException>(() => PhieuDiemRules.KiemTraDiem(7.25m));
        Assert.Equal("UPM_DIEM_MOT_CHU_SO", e.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Nhan_xet_trong_bi_tu_choi_E09(string? nhanXet)
    {
        var e = Assert.Throws<DomainException>(() => PhieuDiemRules.KiemTraNhanXet(nhanXet));
        Assert.Equal("UPM_E09_THIEU_NHAN_XET", e.Code);
    }

    [Fact]
    public void Nhan_xet_co_noi_dung_duoc_nhan()
    {
        PhieuDiemRules.KiemTraNhanXet("SV trình bày đúng số liệu thực nghiệm.");
    }
}
