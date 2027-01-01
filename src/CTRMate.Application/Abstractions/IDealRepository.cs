using CTRMate.Domain.Deals;

namespace CTRMate.Application.Abstractions;

public interface IDealRepository
{
    /// <summary>Deals without legs or audits, newest first.</summary>
    Task<IReadOnlyList<Deal>> ListAsync(DealStatus? status, int? commodityId, CancellationToken ct);

    /// <summary>A deal with its legs and audit entries, or null.</summary>
    Task<Deal?> GetAsync(int id, CancellationToken ct);

    /// <summary>Deals with legs (no audits, not tracked) in the given statuses, traded on or before <paramref name="tradeDateTo"/>.</summary>
    Task<IReadOnlyList<Deal>> ListWithLegsAsync(IReadOnlyCollection<DealStatus> statuses, DateOnly tradeDateTo, CancellationToken ct);

    Task<string> NextDealNoAsync(CancellationToken ct);

    void Add(Deal deal);

    /// <exception cref="ConcurrencyException">Someone else changed the deal first.</exception>
    Task SaveChangesAsync(CancellationToken ct);
}
