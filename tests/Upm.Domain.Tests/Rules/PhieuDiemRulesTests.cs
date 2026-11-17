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
    public void E09_diem_duoi_nguong_dat_thieu_nhan_xet_bi_tu_choi(string? nhanXet)
    {
        var e = Assert.Throws<DomainException>(() => PhieuDiemRules.KiemTraNhanXet(4.0m, false, nhanXet, 5.5m));
        Assert.Equal("UPM_E09_THIEU_NHAN_XET", e.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void E09_co_co_khong_giai_trinh_thieu_nhan_xet_bi_tu_choi_du_diem_dat(string? nhanXet)
    {
        var e = Assert.Throws<DomainException>(() => PhieuDiemRules.KiemTraNhanXet(8.0m, true, nhanXet, 5.5m));
        Assert.Equal("UPM_E09_THIEU_NHAN_XET", e.Code);
    }

    [Fact]
    public void E09_diem_dat_khong_co_co_thi_nhan_xet_tuy_chon()
    {
        PhieuDiemRules.KiemTraNhanXet(8.0m, false, null, 5.5m);
        PhieuDiemRules.KiemTraNhanXet(5.5m, false, "", 5.5m);
    }

    [Fact]
    public void E09_nhan_xet_co_noi_dung_duoc_nhan()
    {
        PhieuDiemRules.KiemTraNhanXet(4.0m, true, "SV trình bày đúng số liệu thực nghiệm.", 5.5m);
    }
}
