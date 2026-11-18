// Phần 14 (P2.1a) · Cấu hình bảng lượt đẩy xét tốt nghiệp.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Upm.Domain.Entities;

namespace Upm.Infrastructure.Persistence.Configurations;

internal sealed class LuotDayXetConfiguration : IEntityTypeConfiguration<LuotDayXet>
{
    public void Configure(EntityTypeBuilder<LuotDayXet> b)
    {
        b.ToUpmTable("LuotDayXet");
        b.HasFk(x => x.Dot, x => x.DotId);
        b.HasFk(x => x.NguoiDay, x => x.NguoiDayId);
        b.HasIndex(x => new { x.DotId, x.ThoiDiem });
    }
}

internal sealed class LuotDayXetSVConfiguration : IEntityTypeConfiguration<LuotDayXetSV>
{
    public void Configure(EntityTypeBuilder<LuotDayXetSV> b)
    {
        b.ToUpmTable("LuotDayXetSV");
        b.HasFk(x => x.LuotDayXet, x => x.LuotDayXetId, p => p.SinhViens);
        b.HasFk(x => x.SVTrongDot, x => x.SVTrongDotId);
        b.HasIndex(x => x.SVTrongDotId);
    }
}
