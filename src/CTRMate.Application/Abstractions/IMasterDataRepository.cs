using CTRMate.Domain.MasterData;

namespace CTRMate.Application.Abstractions;

public interface IMasterDataRepository
{
    Task<IReadOnlyList<Counterparty>> GetCounterpartiesAsync(CancellationToken ct);

    Task<IReadOnlyList<Commodity>> GetCommoditiesAsync(CancellationToken ct);

    Task<IReadOnlyList<Location>> GetLocationsAsync(CancellationToken ct);
}
