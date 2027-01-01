using CTRMate.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Persistence;

internal sealed class DemoData(CtrmDbContext db) : IDemoData
{
    public async Task<IReadOnlyList<DateOnly>> ResetAsync(DateOnly today, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.MtmResults.ExecuteDeleteAsync(ct);
            await db.Deals.ExecuteDeleteAsync(ct);
            await db.CurvePoints.ExecuteDeleteAsync(ct);
            await db.Locations.ExecuteDeleteAsync(ct);
            await db.Commodities.ExecuteDeleteAsync(ct);
            await db.Counterparties.ExecuteDeleteAsync(ct);
            db.ChangeTracker.Clear();
            await DemoSeeder.SeedAsync(db, today, ct);
            await tx.CommitAsync(ct);
        });

        return DemoSeeder.SeedCurveDates(today);
    }
}
