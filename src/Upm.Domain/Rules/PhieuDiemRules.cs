using Upm.Domain.Common;

namespace Upm.Domain.Rules;

/// <summary>
/// Quy tắc nhập phiếu điểm (Phần 12.1): điểm từ 0 đến 10, tối đa một chữ số thập phân (làm tròn bằng <see cref="LamTron"/>);
/// nhận xét bắt buộc trước khi nộp phiếu (E09: SV phải giải trình được số liệu, nhận xét ghi lại căn cứ chấm).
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

    public static void KiemTraNhanXet(string? nhanXet)
    {
        if (string.IsNullOrWhiteSpace(nhanXet))
            throw new DomainException("UPM_E09_THIEU_NHAN_XET", "Phiếu điểm cần có nhận xét trước khi nộp (E09).");
    }
}
