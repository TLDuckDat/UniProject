using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Phần 13.6 · Hồ sơ liêm chính (D11, G06): điều kiện thao tác.</summary>
public sealed class LiemChinhRulesTests
{
    [Fact]
    public void D11_chi_xu_ly_khi_dang_xu_ly_con_da_ket_luan_thi_khong()
    {
        Assert.True(LiemChinhRules.CoTheXuLy(TrangThaiLiemChinh.DangXuLy));
        Assert.False(LiemChinhRules.CoTheXuLy(TrangThaiLiemChinh.DaKetLuan));
    }

    [Theory]
    [InlineData(TrangThaiSVTrongDot.HOAN_TAT, true)]
    [InlineData(TrangThaiSVTrongDot.DANG_THUC_HIEN, false)]
    [InlineData(TrangThaiSVTrongDot.DAT, false)]
    [InlineData(TrangThaiSVTrongDot.CHO_BAN_CUOI, false)]
    public void G06_chi_mo_hau_kiem_sau_khi_tot_nghiep(TrangThaiSVTrongDot trangThai, bool duoc)
    {
        Assert.Equal(duoc, LiemChinhRules.CoTheMoHauKiem(trangThai));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("  \t", false)]
    [InlineData("Đã đối chiếu với nguồn gốc.", true)]
    public void D11_noi_dung_bat_buoc_khong_de_trong(string? noiDung, bool hopLe)
    {
        Assert.Equal(hopLe, LiemChinhRules.NoiDungHopLe(noiDung));
    }
}
