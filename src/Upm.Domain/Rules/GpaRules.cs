using Upm.Domain.Common;

namespace Upm.Domain.Rules;

/// <summary>
/// GPA tích lũy THÔ (chưa làm tròn) cho K5. Đặc tả: GPA tích lũy làm tròn 2 số ≥ 1,90, lấy từ QLĐT.
/// Khi QLĐT chưa trả GPA, hệ thống tự tính: Σ(Điểm hệ 4 × số TC) / Σ(số TC) trên các học phần đã đạt, mỗi học phần
/// lấy lần học gần nhất. Giả định này nằm trong Câu hỏi cho BA (Phần 11).
/// </summary>
public static class GpaRules
{
    /// <param name="hocPhanDat">Mỗi phần tử: điểm hệ 4 của lần học gần nhất và số TC của học phần đã đạt.</param>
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
}
