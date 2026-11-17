using Upm.Domain.Common;

namespace Upm.Domain.Rules;

/// <summary>
/// Quy tắc nhập phiếu điểm (Phần 12.1): điểm từ 0 đến 10, tối đa một chữ số thập phân (làm tròn bằng <see cref="LamTron"/>);
/// nhận xét bắt buộc khi nộp phiếu CHỈ KHI điểm dưới ngưỡng đạt (ĐATN 5,5) hoặc thành viên đánh cờ "SV không giải trình được số liệu" (E09, BA trả lời);
/// các trường hợp còn lại nhận xét tùy chọn.
/// </summary>
public static class PhieuDiemRules
{
    public static void KiemTraDiem(decimal diem)
    {
        if (diem < 0m || diem > 10m)
            throw new DomainException("UPM_DIEM_NGOAI_THANG_10", "Điểm phải nằm trong khoảng từ 0 đến 10.");
        if (LamTron.Diem(diem) != diem)
            throw new DomainException("UPM_DIEM_MOT_CHU_SO", "Điểm chỉ nhập tối đa một chữ số thập phân.");
    }

    /// <summary>E09: nhận xét bắt buộc khi điểm &lt; ngưỡng đạt hoặc có cờ "SV không giải trình được số liệu".</summary>
    public static void KiemTraNhanXet(decimal diem, bool svKhongGiaiTrinhDuoc, string? nhanXet, decimal nguongDat)
    {
        var batBuoc = svKhongGiaiTrinhDuoc || diem < nguongDat;
        if (batBuoc && string.IsNullOrWhiteSpace(nhanXet))
            throw new DomainException("UPM_E09_THIEU_NHAN_XET",
                svKhongGiaiTrinhDuoc
                    ? "Phiếu có cờ 'SV không giải trình được số liệu' cần nhận xét trước khi nộp (E09)."
                    : $"Điểm dưới {nguongDat:0.0} cần nhận xét trước khi nộp (E09).");
    }
}
