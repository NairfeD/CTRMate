using CTRMate.Application.Abstractions;
using CTRMate.Domain.Risk;
using CTRMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Repositories;

internal sealed class MtmRepository(CtrmDbContext db) : IMtmRepository
{
    public async Task<IReadOnlyList<MtmResult>> GetAsync(DateOnly valuationDate, CancellationToken ct) =>
        await db.MtmResults.AsNoTracking().Where(r => r.ValuationDate == valuationDate).ToListAsync(ct);

    public async Task<IReadOnlyList<MtmResult>> GetPreviousAsync(DateOnly valuationDate, CancellationToken ct)
    {
        var latestPerLeg = db.MtmResults
            .Where(r => r.ValuationDate < valuationDate)
            .GroupBy(r => new { r.DealId, r.DeliveryMonth })
            .Select(g => new { g.Key.DealId, g.Key.DeliveryMonth, ValuationDate = g.Max(r => r.ValuationDate) });

        return await db.MtmResults
            .AsNoTracking()
            .Join(
                latestPerLeg,
                r => new { r.DealId, r.DeliveryMonth, r.ValuationDate },
                l => new { l.DealId, l.DeliveryMonth, l.ValuationDate },
                (r, _) => r)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DateOnly>> GetValuationDatesAsync(CancellationToken ct) =>
        await db.MtmResults.Select(r => r.ValuationDate).Distinct().OrderByDescending(d => d).ToListAsync(ct);

    public async Task ReplaceAsync(DateOnly valuationDate, IReadOnlyList<MtmResult> results, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.MtmResults.Where(r => r.ValuationDate == valuationDate).ExecuteDeleteAsync(ct);
            db.MtmResults.AddRange(results);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
    }
}
