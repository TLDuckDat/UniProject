using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Phần 13.5 · P2.1c: vòng đời quyết định Nháp → Ban hành; điều chỉnh chỉ sau ban hành.</summary>
public sealed class QuyetDinhRulesTests
{
    [Theory]
    [InlineData(TrangThaiQuyetDinh.Nhap, true)]
    [InlineData(TrangThaiQuyetDinh.BanHanh, false)]
    public void P21c_chi_sua_duoc_khi_con_la_nhap(TrangThaiQuyetDinh trangThai, bool duoc)
    {
        Assert.Equal(duoc, QuyetDinhRules.CoTheSua(trangThai));
    }

    [Theory]
    [InlineData("QD-1", 5L, true)]
    [InlineData(null, 5L, false)]
    [InlineData("   ", 5L, false)]
    [InlineData("QD-1", null, false)]
    public void P21c_ban_hanh_can_so_va_scan(string? so, long? scan, bool duoc)
    {
        Assert.Equal(duoc, QuyetDinhRules.CoTheBanHanh(TrangThaiQuyetDinh.Nhap, so, scan));
        Assert.False(QuyetDinhRules.CoTheBanHanh(TrangThaiQuyetDinh.BanHanh, so, scan));
    }

    [Theory]
    [InlineData(TrangThaiQuyetDinh.Nhap, false)]
    [InlineData(TrangThaiQuyetDinh.BanHanh, true)]
    public void P21c_dieu_chinh_chi_cho_quyet_dinh_goc_da_ban_hanh(TrangThaiQuyetDinh goc, bool duoc)
    {
        Assert.Equal(duoc, QuyetDinhRules.CoTheDieuChinh(goc));
    }
}
