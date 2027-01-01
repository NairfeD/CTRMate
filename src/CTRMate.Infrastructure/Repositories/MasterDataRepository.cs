using CTRMate.Application.Abstractions;
using CTRMate.Domain.MasterData;
using CTRMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Repositories;

internal sealed class MasterDataRepository(CtrmDbContext db) : IMasterDataRepository
{
    public async Task<IReadOnlyList<Counterparty>> GetCounterpartiesAsync(CancellationToken ct) =>
        await db.Counterparties.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<Commodity>> GetCommoditiesAsync(CancellationToken ct) =>
        await db.Commodities.AsNoTracking().OrderBy(c => c.Code).ToListAsync(ct);

    public async Task<IReadOnlyList<Location>> GetLocationsAsync(CancellationToken ct) =>
        await db.Locations.AsNoTracking().OrderBy(l => l.Code).ToListAsync(ct);
}
