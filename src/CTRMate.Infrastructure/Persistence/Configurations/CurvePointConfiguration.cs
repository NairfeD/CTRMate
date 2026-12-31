using CTRMate.Domain.Curves;
using CTRMate.Domain.MasterData;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CTRMate.Infrastructure.Persistence.Configurations;

internal sealed class CurvePointConfiguration : IEntityTypeConfiguration<CurvePoint>
{
    public void Configure(EntityTypeBuilder<CurvePoint> builder)
    {
        builder.ToTable("CurvePoints");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Price).HasPrecision(18, 4);
        builder.HasIndex(p => new { p.CurveDate, p.CommodityId, p.LocationId, p.DeliveryMonth }).IsUnique();
        builder.HasOne<Commodity>().WithMany().HasForeignKey(p => p.CommodityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Location>().WithMany().HasForeignKey(p => p.LocationId).OnDelete(DeleteBehavior.Restrict);
    }
}
