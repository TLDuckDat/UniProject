// Lịch học kỳ (D01 – hạn HOAN_BAO_VE = hết học kỳ liền kề). Bảng gốc có CoSoId: mỗi cơ sở (UTC, UTC2) một lịch.
// UK (CoSoId, NamHoc, HocKy). PĐT nhập (quyền LichHocKy.QuanLy); thay cấu hình appsettings `LichHocKy` (trước 23/11/2026).
using Upm.Domain.Common;

namespace Upm.Domain.Entities;

public class LichHocKy : AuditableEntity
{
    public long CoSoId { get; set; }
    public CoSo CoSo { get; set; } = null!;

    /// <summary>Năm học dạng "2026-2027" (cùng quy ước DotDATN.NamHoc).</summary>
    public string NamHoc { get; set; } = string.Empty;

    /// <summary>1, 2 (học kỳ chính) hoặc 3 (học kỳ hè – O10: có là «học kỳ liền kề» hay không chờ BA).</summary>
    public byte HocKy { get; set; }

    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
}
