using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Thành phần Hội đồng (E01) và cấu hình bảo vệ trực tuyến (E08) – Phần 11.3.</summary>
public class HoiDongRulesTests
{
    private static (long, ChucDanhHoiDong)[] ThanhVien(int soUV) =>
        [(1, ChucDanhHoiDong.ChuTich), (2, ChucDanhHoiDong.ThuKy), .. Enumerable.Range(0, soUV).Select(i => (3L + i, ChucDanhHoiDong.UyVien))];

    [Theory]
    [InlineData(0)]   // 2 TV: dưới Min
    [InlineData(4)]   // 6 TV: trên Max
    public void E01_so_thanh_vien_ngoai_khoang_bi_chan(int soUV)
    {
        var ketQua = HoiDongRules.KiemTraThanhPhan(ThanhVien(soUV), RuleSetMau.Utc2026);
        Assert.False(ketQua.Dat);
        Assert.Equal("E01", ketQua.MaNgoaiLe);
    }

    [Theory]
    [InlineData(1)]   // 3 TV
    [InlineData(3)]   // 5 TV
    public void E01_so_thanh_vien_trong_khoang_va_du_co_cau_duoc_nhan(int soUV)
    {
        var ketQua = HoiDongRules.KiemTraThanhPhan(ThanhVien(soUV), RuleSetMau.Utc2026);
        Assert.True(ketQua.Dat);
        Assert.Null(ketQua.MaNgoaiLe);
    }

    [Fact]
    public void E01_thieu_thu_ky_bi_chan()
    {
        var thanhVien = new (long, ChucDanhHoiDong)[] { (1, ChucDanhHoiDong.ChuTich), (2, ChucDanhHoiDong.UyVien), (3, ChucDanhHoiDong.UyVien) };
        var ketQua = HoiDongRules.KiemTraThanhPhan(thanhVien, RuleSetMau.Utc2026);
        Assert.False(ketQua.Dat);
        Assert.Contains("Thư ký", ketQua.LyDo);
    }

    [Fact]
    public void E01_hai_chu_tich_bi_chan()
    {
        var thanhVien = new (long, ChucDanhHoiDong)[] { (1, ChucDanhHoiDong.ChuTich), (2, ChucDanhHoiDong.ChuTich), (3, ChucDanhHoiDong.ThuKy) };
        Assert.False(HoiDongRules.KiemTraThanhPhan(thanhVien, RuleSetMau.Utc2026).Dat);
    }

    [Fact]
    public void E01_giang_vien_trung_bi_chan()
    {
        var thanhVien = new (long, ChucDanhHoiDong)[] { (1, ChucDanhHoiDong.ChuTich), (2, ChucDanhHoiDong.ThuKy), (2, ChucDanhHoiDong.UyVien) };
        Assert.False(HoiDongRules.KiemTraThanhPhan(thanhVien, RuleSetMau.Utc2026).Dat);
    }

    [Fact]
    public void E08_truc_tiep_khong_ap_dung()
    {
        var ketQua = HoiDongRules.KiemTraCauHinhTrucTuyen(HinhThucBaoVe.TrucTiep, null, [null, null]);
        Assert.True(ketQua.Dat);
    }

    [Fact]
    public void E08_truc_tuyen_thieu_link_hoac_thieu_dong_y_bi_bao_loi()
    {
        var thieuLink = HoiDongRules.KiemTraCauHinhTrucTuyen(HinhThucBaoVe.TrucTuyen, " ", [true, true, true]);
        Assert.False(thieuLink.Dat);
        Assert.Equal("E08", thieuLink.MaNgoaiLe);

        var motNguoi = HoiDongRules.KiemTraCauHinhTrucTuyen(HinhThucBaoVe.TrucTuyen, "https://ghi.hinh/x", [true, true, null]);
        Assert.False(motNguoi.Dat);
    }

    [Fact]
    public void E08_truc_tuyen_it_hon_3_thanh_vien_bi_bao_loi()
    {
        var ketQua = HoiDongRules.KiemTraCauHinhTrucTuyen(HinhThucBaoVe.TrucTuyen, "https://ghi.hinh/x", [true, true]);
        Assert.False(ketQua.Dat);
    }

    [Fact]
    public void E08_truc_tuyen_du_dieu_kien_duoc_nhan()
    {
        var ketQua = HoiDongRules.KiemTraCauHinhTrucTuyen(HinhThucBaoVe.TrucTuyen, "https://ghi.hinh/x", [true, true, true]);
        Assert.True(ketQua.Dat);
    }
}
