using CTRMate.Domain.Deals;
using CTRMate.Domain.MasterData;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CTRMate.Infrastructure.Persistence.Configurations;

internal sealed class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.ToTable("Deals");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.DealNo).HasMaxLength(20).IsRequired();
        builder.HasIndex(d => d.DealNo).IsUnique();
        builder.Property(d => d.Price).HasPrecision(18, 4);
        builder.Property(d => d.BuySell).HasConversion<string>().HasMaxLength(10);
        builder.Property(d => d.DealType).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.CreatedBy).HasMaxLength(100).IsRequired();
        builder.Property<byte[]>("RowVersion").IsRowVersion();
        builder.HasIndex(d => d.Status);

        builder.HasOne<Counterparty>().WithMany().HasForeignKey(d => d.CounterpartyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Commodity>().WithMany().HasForeignKey(d => d.CommodityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Location>().WithMany().HasForeignKey(d => d.LocationId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Legs).WithOne().HasForeignKey(l => l.DealId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(d => d.Legs).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(d => d.Audits).WithOne().HasForeignKey(a => a.DealId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(d => d.Audits).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class DealLegConfiguration : IEntityTypeConfiguration<DealLeg>
{
    public void Configure(EntityTypeBuilder<DealLeg> builder)
    {
        builder.ToTable("DealLegs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Volume).HasPrecision(18, 4);
        builder.HasIndex(l => new { l.DealId, l.DeliveryMonth }).IsUnique();
    }
}

internal sealed class DealAuditConfiguration : IEntityTypeConfiguration<DealAudit>
{
    public void Configure(EntityTypeBuilder<DealAudit> builder)
    {
        builder.ToTable("DealAudits");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Action).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.OldStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.NewStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.ChangedBy).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Note).HasMaxLength(500);
    }
}
