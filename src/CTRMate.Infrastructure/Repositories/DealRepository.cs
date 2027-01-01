using CTRMate.Application.Abstractions;
using CTRMate.Domain.Deals;
using CTRMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Repositories;

internal sealed class DealRepository(CtrmDbContext db) : IDealRepository
{
    private const string Prefix = "CTM-";

    public async Task<IReadOnlyList<Deal>> ListAsync(DealStatus? status, int? commodityId, CancellationToken ct)
    {
        var query = db.Deals.AsNoTracking();
        if (status is not null)
        {
            query = query.Where(d => d.Status == status);
        }

        if (commodityId is not null)
        {
            query = query.Where(d => d.CommodityId == commodityId);
        }

        return await query.OrderByDescending(d => d.Id).ToListAsync(ct);
    }

    public Task<Deal?> GetAsync(int id, CancellationToken ct) =>
        db.Deals
            .Include(d => d.Legs)
            .Include(d => d.Audits)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Deal>> ListWithLegsAsync(
        IReadOnlyCollection<DealStatus> statuses,
        DateOnly tradeDateTo,
        CancellationToken ct) =>
        await db.Deals
            .AsNoTracking()
            .Include(d => d.Legs)
            .Where(d => statuses.Contains(d.Status) && d.TradeDate <= tradeDateTo)
            .ToListAsync(ct);

    public async Task<string> NextDealNoAsync(CancellationToken ct)
    {
        var last = await db.Deals
            .Where(d => d.DealNo.StartsWith(Prefix))
            .OrderByDescending(d => d.DealNo)
            .Select(d => d.DealNo)
            .FirstOrDefaultAsync(ct);

        var next = last is not null && int.TryParse(last[Prefix.Length..], out var n) ? n + 1 : 1;
        return $"{Prefix}{next:000000}";
    }

    public void Add(Deal deal) => db.Deals.Add(deal);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(ex);
        }
    }
}
