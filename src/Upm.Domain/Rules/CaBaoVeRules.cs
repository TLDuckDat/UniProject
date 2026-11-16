using Upm.Domain.Common;

namespace Upm.Domain.Rules;

/// <summary>Giờ của một ca (đầu vào của luật, không phụ thuộc EF).</summary>
public sealed record CaGio(byte Ca, TimeOnly GioBatDau, TimeOnly GioKetThuc);

/// <summary>
/// Cấu hình giờ các ca của đợt (Phần 11.6b · A3). Ca đánh số liên tục từ 1; mỗi ca có giờ bắt đầu trước giờ kết thúc;
/// ca sau không bắt đầu trước khi ca trước kết thúc (theo thứ tự thời gian, không chồng giờ).
/// </summary>
public static class CaBaoVeRules
{
    public static void KiemTra(IReadOnlyList<CaGio> cac)
    {
        ArgumentNullException.ThrowIfNull(cac);
        if (cac.Count == 0) throw new DomainException("UPM_CA_RONG", "Cần ít nhất một ca.");

        var theoSo = cac.OrderBy(x => x.Ca).ToList();
        for (var i = 0; i < theoSo.Count; i++)
        {
            var ca = theoSo[i];
            if (ca.Ca != i + 1)
                throw new DomainException("UPM_CA_KHONG_LIEN_TUC", "Các ca phải đánh số liên tục từ 1 và không được trùng số.");
            if (ca.GioBatDau >= ca.GioKetThuc)
                throw new DomainException("UPM_CA_GIO_KHONG_HOP_LE", $"Ca {ca.Ca}: giờ bắt đầu phải trước giờ kết thúc.");
            if (i > 0 && ca.GioBatDau < theoSo[i - 1].GioKetThuc)
                throw new DomainException("UPM_CA_CHONG_GIO", $"Ca {ca.Ca} bắt đầu trước khi ca {theoSo[i - 1].Ca} kết thúc.");
        }
    }
}
