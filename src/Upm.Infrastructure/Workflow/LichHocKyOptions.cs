namespace Upm.Infrastructure.Workflow;

/// <summary>
/// Ngày kết thúc từng học kỳ (khóa "2026.1" → "2027-01-15"). Chưa có bảng lịch học kỳ trong CSDL:
/// cấu hình tạm đọc từ section <c>LichHocKy</c> (nợ kỹ thuật Phần 11). Thiếu học kỳ cần dùng → lỗi rõ ràng.
/// </summary>
public sealed class LichHocKyOptions
{
    public const string Section = "LichHocKy";

    public Dictionary<string, string> NgayKetThuc { get; set; } = new(StringComparer.Ordinal);
}
