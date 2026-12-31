using System.Reflection;
using CTRMate.Application.Abstractions;
using CTRMate.Domain.Deals;
using CTRMate.Domain.MasterData;

namespace CTRMate.Application.Tests.Deals;

internal sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
}

internal sealed class FakeUser : ICurrentUser
{
    public string UserName => "demo-user";
}

internal static class Ids
{
    public static T WithId<T>(this T entity, int id)
    {
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entity, id);
        return entity;
    }
}

internal sealed class FakeMasterData : IMasterDataRepository
{
    public List<Counterparty> Counterparties { get; } =
    [
        new Counterparty("Aurora Energy Trading", "AURORA").WithId(1),
        new Counterparty("Old Gas Co", "OLDGAS", isActive: false).WithId(2),
    ];

    public List<Commodity> Commodities { get; } =
    [
        new Commodity("PWR", "Power", "MWh", "USD").WithId(1),
        new Commodity("NG", "Natural Gas", "MMBtu", "USD").WithId(2),
    ];

    public List<Location> Locations { get; } =
    [
        new Location("NORTH-PWR", "North Power Hub", 1).WithId(1),
        new Location("GULF-GAS", "Gulf Gas Hub", 2).WithId(2),
    ];

    public Task<IReadOnlyList<Counterparty>> GetCounterpartiesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Counterparty>>(Counterparties);

    public Task<IReadOnlyList<Commodity>> GetCommoditiesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Commodity>>(Commodities);

    public Task<IReadOnlyList<Location>> GetLocationsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Location>>(Locations);
}

internal sealed class FakeDeals : IDealRepository
{
    private int _nextId = 1;

    public List<Deal> Deals { get; } = [];

    public int Saves { get; private set; }

    public bool FailWithConcurrency { get; set; }

    public Task<IReadOnlyList<Deal>> ListAsync(DealStatus? status, int? commodityId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Deal>>(Deals
            .Where(d => status is null || d.Status == status)
            .Where(d => commodityId is null || d.CommodityId == commodityId)
            .ToList());

    public Task<Deal?> GetAsync(int id, CancellationToken ct) => Task.FromResult(Deals.FirstOrDefault(d => d.Id == id));

    public Task<IReadOnlyList<Deal>> ListWithLegsAsync(IReadOnlyCollection<DealStatus> statuses, DateOnly tradeDateTo, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Deal>>(Deals.Where(d => statuses.Contains(d.Status) && d.TradeDate <= tradeDateTo).ToList());

    public Task<string> NextDealNoAsync(CancellationToken ct) => Task.FromResult($"CTM-{Deals.Count + 1:000000}");

    public void Add(Deal deal) => Deals.Add(deal.WithId(_nextId++));

    public Task SaveChangesAsync(CancellationToken ct)
    {
        if (FailWithConcurrency)
        {
            throw new ConcurrencyException(new InvalidOperationException("row changed"));
        }

        Saves++;
        return Task.CompletedTask;
    }
}
