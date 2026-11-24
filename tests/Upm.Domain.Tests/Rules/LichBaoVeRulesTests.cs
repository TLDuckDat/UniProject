using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Lịch bảo vệ (Phần 11.4): E05 trùng lịch và gợi ý xếp theo bộ môn.</summary>
public class LichBaoVeRulesTests
{
    private static readonly DateOnly Ngay = new(2027, 1, 10);

    [Fact]
    public void E05_hai_hoi_dong_cung_phong_cung_ca_bi_chan()
    {
        var dangCo = new[] { new SlotBaoVe(1, 10, Ngay, 1, [1L, 2L]) };
        var moi = new SlotBaoVe(2, 10, Ngay, 1, [3L, 4L]);

        var ketQua = LichBaoVeRules.KiemTraTrungLich(moi, dangCo);
        Assert.False(ketQua.Dat);
        Assert.Equal("E05", ketQua.MaNgoaiLe);
    }

    [Fact]
    public void E05_giang_vien_o_hai_hoi_dong_cung_ca_bi_chan()
    {
        var dangCo = new[] { new SlotBaoVe(1, 10, Ngay, 1, [1L, 2L]) };
        var moi = new SlotBaoVe(2, 11, Ngay, 1, [2L, 5L]);

        Assert.False(LichBaoVeRules.KiemTraTrungLich(moi, dangCo).Dat);
    }

    [Fact]
    public void E05_khac_ca_hoac_khac_ngay_thi_duoc_nhan()
    {
        var dangCo = new[] { new SlotBaoVe(1, 10, Ngay, 1, [1L, 2L]) };

        Assert.True(LichBaoVeRules.KiemTraTrungLich(new SlotBaoVe(2, 10, Ngay, 2, [1L]), dangCo).Dat);
        Assert.True(LichBaoVeRules.KiemTraTrungLich(new SlotBaoVe(2, 10, Ngay.AddDays(1), 1, [1L]), dangCo).Dat);
    }

    [Fact]
    public void E05_cung_hoi_dong_nhieu_suat_cung_ca_cung_phong_duoc_nhan()
    {
        var dangCo = new[] { new SlotBaoVe(1, 10, Ngay, 1, [1L, 2L]) };
        Assert.True(LichBaoVeRules.KiemTraTrungLich(new SlotBaoVe(1, 10, Ngay, 1, [1L, 2L]), dangCo).Dat);
    }

    [Fact]
    public void GoiY_uu_tien_hoi_dong_cung_bo_mon_voi_GVHD()
    {
        var hds = new[] { new HoiDongChoXepLich(1, 100, [1L]), new HoiDongChoXepLich(2, 200, [2L]) };
        var svs = new[] { new SVChoXepLich(55, "6551019001", 200) };

        var ketQua = LichBaoVeRules.GoiYXep(svs, hds, [10L], new CauHinhLichBaoVe(Ngay, 1, 1, 4));

        var suat = Assert.Single(ketQua);
        Assert.Equal(2, suat.HoiDongId);
        Assert.Equal(1, suat.ThuTu);
    }

    [Fact]
    public void GoiY_hai_hoi_dong_chung_giang_vien_khong_roi_vao_cung_ca()
    {
        var hds = new[] { new HoiDongChoXepLich(1, 100, [1L, 9L]), new HoiDongChoXepLich(2, 100, [2L, 9L]) };
        var svs = new[] { new SVChoXepLich(1, "A", 100), new SVChoXepLich(2, "B", 100) };

        var ketQua = LichBaoVeRules.GoiYXep(svs, hds, [10L, 11L], new CauHinhLichBaoVe(Ngay, 2, 1, 1));

        Assert.Equal(2, ketQua.Count);
        Assert.NotEqual((ketQua[0].Ngay, ketQua[0].Ca), (ketQua[1].Ngay, ketQua[1].Ca));
    }

    [Fact]
    public void GoiY_moi_buoi_toi_da_SoSVMoiCa_va_thu_tu_lien_tiep()
    {
        var hds = new[] { new HoiDongChoXepLich(1, 100, [1L]) };
        var svs = Enumerable.Range(1, 5).Select(i => new SVChoXepLich(i, $"SV{i:00}", 100)).ToList();

        var ketQua = LichBaoVeRules.GoiYXep(svs, hds, [10L], new CauHinhLichBaoVe(Ngay, 3, 1, 2));

        Assert.Equal(5, ketQua.Count);
        var theoNgay = ketQua.GroupBy(x => x.Ngay).OrderBy(g => g.Key).Select(g => g.Count()).ToArray();
        Assert.Equal([2, 2, 1], theoNgay);
        Assert.Equal([1, 2], ketQua.Where(x => x.Ngay == Ngay).Select(x => x.ThuTu).ToArray());
    }

    [Fact]
    public void GoiY_het_slot_thi_SV_con_lai_khong_duoc_xep()
    {
        var hds = new[] { new HoiDongChoXepLich(1, 100, [1L]) };
        var svs = Enumerable.Range(1, 4).Select(i => new SVChoXepLich(i, $"SV{i:00}", 100)).ToList();

        var ketQua = LichBaoVeRules.GoiYXep(svs, hds, [10L], new CauHinhLichBaoVe(Ngay, 1, 1, 2));

        Assert.Equal(2, ketQua.Count);
    }
}
