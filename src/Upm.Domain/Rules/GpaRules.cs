using Upm.Domain.Common;
using Upm.Domain.Enums;

namespace Upm.Domain.Rules;

/// <summary>Một lần học của một học phần (từ bảng điểm).</summary>
public sealed record LanHocDiem(long HocPhanId, int LanHoc, decimal Diem4, int SoTC, TrangThaiDiem TrangThai, bool TinhDiem);

/// <summary>
/// GPA tích lũy tự tính (đặc tả, BA xác nhận): Σ(Điểm hệ 4 × SoTC) / Σ SoTC trên học phần TÍNH ĐIỂM đã ĐẠT.
/// Không tính R (đã trượt/chờ), GDQP, GDTC, môn không tính điểm. Học lại: chọn một lần học theo
/// <see cref="CachLayDiemHocLai"/> (lần gần nhất hoặc điểm cao nhất), rồi mới xét trạng thái Đạt của lần đó.
/// Kết quả thô chưa làm tròn; làm tròn 2 số ở luật K5 (<see cref="LamTron"/>).
/// </summary>
public static class GpaRules
{
    /// <param name="hocPhanDat">Điểm hệ 4 và số TC của từng học phần đã đạt (đã chọn lần học).</param>
    public static decimal GpaTho(IEnumerable<(decimal Diem4, int SoTC)> hocPhanDat)
    {
        ArgumentNullException.ThrowIfNull(hocPhanDat);
        var tongDiem = 0m;
        var tongTC = 0;
        foreach (var (diem4, soTC) in hocPhanDat)
        {
            if (soTC <= 0)
            {
                throw new DomainException("UPM_GPA_SO_TC_KHONG_HOP_LE", "Số TC học phần phải dương để tính GPA.");
            }

            tongDiem += diem4 * soTC;
            tongTC += soTC;
        }

        return tongTC == 0 ? 0m : tongDiem / tongTC;
    }

    /// <summary>GPA tự tính từ toàn bộ lần học của SV theo cách lấy điểm học lại.</summary>
    public static decimal GpaTinhLai(IEnumerable<LanHocDiem> lanHoc, CachLayDiemHocLai cach)
    {
        ArgumentNullException.ThrowIfNull(lanHoc);
        var moiHocPhan = lanHoc.Where(x => x.TinhDiem)
            .GroupBy(x => x.HocPhanId)
            .Select(g => cach == CachLayDiemHocLai.CaoNhat
                ? g.OrderByDescending(x => x.Diem4).ThenByDescending(x => x.LanHoc).First()
                : g.OrderByDescending(x => x.LanHoc).First())
            .Where(x => x.TrangThai == TrangThaiDiem.Dat)
            .Select(x => (x.Diem4, x.SoTC));
        return GpaTho(moiHocPhan);
    }
}
