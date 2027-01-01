using CTRMate.Domain.Deals;
using CTRMate.Domain.Risk;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CTRMate.Infrastructure.Persistence.Configurations;

internal sealed class MtmResultConfiguration : IEntityTypeConfiguration<MtmResult>
{
    public void Configure(EntityTypeBuilder<MtmResult> builder)
    {
        builder.ToTable("MtmResults");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Volume).HasPrecision(18, 4);
        builder.Property(r => r.DealPrice).HasPrecision(18, 4);
        builder.Property(r => r.CurvePrice).HasPrecision(18, 4);
        builder.Property(r => r.Mtm).HasPrecision(18, 2);
        builder.Property(r => r.DailyPnl).HasPrecision(18, 2);
        builder.HasIndex(r => new { r.ValuationDate, r.DealId, r.DeliveryMonth }).IsUnique();
        builder.HasIndex(r => new { r.DealId, r.DeliveryMonth, r.ValuationDate });
        builder.HasOne<Deal>().WithMany().HasForeignKey(r => r.DealId).OnDelete(DeleteBehavior.Cascade);
    }
}
