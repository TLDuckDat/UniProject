using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Upm.Domain.Entities;

namespace Upm.Infrastructure.Persistence.Configurations;

internal sealed class LichHocKyConfiguration : IEntityTypeConfiguration<LichHocKy>
{
    public void Configure(EntityTypeBuilder<LichHocKy> b)
    {
        b.ToUpmTable("LichHocKy");
        b.Property(x => x.NamHoc).Str(9);
        b.HasFk(x => x.CoSo, x => x.CoSoId);
        b.HasIndex(x => new { x.CoSoId, x.NamHoc, x.HocKy }).IsUnique();
        b.ToTable(t => t.HasCheckConstraint("CK_LichHocKy_HocKy", "[HocKy] BETWEEN 1 AND 3"));
        b.ToTable(t => t.HasCheckConstraint("CK_LichHocKy_Ngay", "[NgayBatDau] < [NgayKetThuc]"));
    }
}
