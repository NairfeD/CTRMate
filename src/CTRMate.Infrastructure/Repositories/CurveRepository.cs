using CTRMate.Application.Abstractions;
using CTRMate.Domain.Curves;
using CTRMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Repositories;

internal sealed class CurveRepository(CtrmDbContext db) : ICurveRepository
{
    public async Task<IReadOnlyList<CurvePoint>> ListAsync(DateOnly? curveDate, int? commodityId, CancellationToken ct)
    {
        var query = db.CurvePoints.AsNoTracking();
        if (curveDate is not null)
        {
            query = query.Where(p => p.CurveDate == curveDate);
        }

        if (commodityId is not null)
        {
            query = query.Where(p => p.CommodityId == commodityId);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CurvePoint>> ListUpToAsync(DateOnly curveDateTo, CancellationToken ct) =>
        await db.CurvePoints.AsNoTracking().Where(p => p.CurveDate <= curveDateTo).ToListAsync(ct);

    public async Task ReplaceAsync(IReadOnlyList<CurvePoint> points, CancellationToken ct)
    {
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            foreach (var group in points.GroupBy(p => (p.CurveDate, p.CommodityId, p.LocationId)))
            {
                var (curveDate, commodityId, locationId) = group.Key;
                await db.CurvePoints
                    .Where(p => p.CurveDate == curveDate && p.CommodityId == commodityId && p.LocationId == locationId)
                    .ExecuteDeleteAsync(ct);
            }

            db.CurvePoints.AddRange(points);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
    }
}
