using CTRMate.Application.Abstractions;

namespace CTRMate.Application.MasterData;

public sealed class MasterDataService(IMasterDataRepository repository)
{
    public async Task<IReadOnlyList<CounterpartyDto>> GetCounterpartiesAsync(CancellationToken ct) =>
        (await repository.GetCounterpartiesAsync(ct))
            .Select(c => new CounterpartyDto(c.Id, c.Name, c.ShortCode, c.IsActive))
            .ToList();

    public async Task<IReadOnlyList<CommodityDto>> GetCommoditiesAsync(CancellationToken ct) =>
        (await repository.GetCommoditiesAsync(ct))
            .Select(c => new CommodityDto(c.Id, c.Code, c.Name, c.Unit, c.Currency))
            .ToList();

    public async Task<IReadOnlyList<LocationDto>> GetLocationsAsync(CancellationToken ct) =>
        (await repository.GetLocationsAsync(ct))
            .Select(l => new LocationDto(l.Id, l.Code, l.Name, l.CommodityId))
            .ToList();
}
