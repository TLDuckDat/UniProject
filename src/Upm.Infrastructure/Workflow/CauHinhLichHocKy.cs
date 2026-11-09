using System.Globalization;
using Microsoft.Extensions.Options;
using Upm.Domain.Common;
using Upm.Domain.Rules;

namespace Upm.Infrastructure.Workflow;

/// <summary>Triển khai <see cref="ILichHocKy"/> từ <see cref="LichHocKyOptions"/> (xem nợ kỹ thuật).</summary>
public sealed class CauHinhLichHocKy(IOptions<LichHocKyOptions> options) : ILichHocKy
{
    public DateOnly NgayKetThuc(HocKy hocKy)
    {
        if (!options.Value.NgayKetThuc.TryGetValue(hocKy.ToString(), out var chuoi)
            || !DateOnly.TryParseExact(chuoi, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var ngay))
        {
            throw new DomainException("UPM_LICH_HOC_KY_THIEU",
                $"Chưa cấu hình ngày kết thúc học kỳ {hocKy} (section {LichHocKyOptions.Section}).");
        }

        return ngay;
    }
}
