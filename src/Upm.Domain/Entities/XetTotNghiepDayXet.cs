// Phần 14 (P2.1a) · Lượt đẩy xét tốt nghiệp: mỗi lần PĐT đẩy xét ghi lại thời điểm, người đẩy và danh sách SV.
using Upm.Domain.Common;

namespace Upm.Domain.Entities;

/// <summary>
/// Một lượt đẩy xét tốt nghiệp. Đẩy xét chỉ xuất danh sách (không đổi trạng thái hồ sơ, quyết định tạm đã được BA xác nhận);
/// lượt này là bản ghi để biết ai đã đẩy SV nào và khi nào. Bảng con lọc phạm vi qua đợt (CLAUDE.md §5.8).
/// </summary>
public class LuotDayXet : AuditableEntity
{
    public long DotId { get; set; }
    public DotDATN Dot { get; set; } = null!;
    public DateTime ThoiDiem { get; set; }
    public long NguoiDayId { get; set; }
    public TaiKhoan NguoiDay { get; set; } = null!;
    public int SoSinhVien { get; set; }

    public ICollection<LuotDayXetSV> SinhViens { get; set; } = [];
}

/// <summary>SV có trong một lượt đẩy xét.</summary>
public class LuotDayXetSV : Entity
{
    public long LuotDayXetId { get; set; }
    public LuotDayXet LuotDayXet { get; set; } = null!;
    public long SVTrongDotId { get; set; }
    public SVTrongDot SVTrongDot { get; set; } = null!;
}
