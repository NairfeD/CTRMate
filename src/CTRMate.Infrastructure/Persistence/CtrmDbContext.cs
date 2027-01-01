using CTRMate.Domain.Curves;
using CTRMate.Domain.Deals;
using CTRMate.Domain.MasterData;
using CTRMate.Domain.Risk;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Persistence;

public class CtrmDbContext(DbContextOptions<CtrmDbContext> options) : DbContext(options)
{
    public DbSet<Counterparty> Counterparties => Set<Counterparty>();

    public DbSet<Commodity> Commodities => Set<Commodity>();

    public DbSet<Location> Locations => Set<Location>();

    public DbSet<Deal> Deals => Set<Deal>();

    public DbSet<CurvePoint> CurvePoints => Set<CurvePoint>();

    public DbSet<MtmResult> MtmResults => Set<MtmResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CtrmDbContext).Assembly);
    }
}
