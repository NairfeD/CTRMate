using CTRMate.Application.Abstractions;
using CTRMate.Domain.Common;
using CTRMate.Domain.Deals;

namespace CTRMate.Application.Deals;

public sealed class DealService(
    IDealRepository deals,
    IMasterDataRepository masterData,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<IReadOnlyList<DealSummaryDto>> ListAsync(DealStatus? status, string? commodityCode, CancellationToken ct)
    {
        int? commodityId = null;
        if (!string.IsNullOrWhiteSpace(commodityCode))
        {
            var commodity = (await masterData.GetCommoditiesAsync(ct))
                .FirstOrDefault(c => string.Equals(c.Code, commodityCode.Trim(), StringComparison.OrdinalIgnoreCase));
            if (commodity is null)
            {
                return [];
            }

            commodityId = commodity.Id;
        }

        return (await deals.ListAsync(status, commodityId, ct)).Select(d => d.ToSummary()).ToList();
    }

    public async Task<Result<DealDetailDto>> GetAsync(int id, CancellationToken ct)
    {
        var deal = await deals.GetAsync(id, ct);
        return deal is null ? NotFound(id) : Result<DealDetailDto>.Ok(deal.ToDetail());
    }

    public async Task<Result<DealDetailDto>> CreateAsync(DealInput input, CancellationToken ct)
    {
        var invalid = await CheckReferencesAsync(input, ct);
        if (invalid is not null)
        {
            return invalid;
        }

        Deal deal;
        try
        {
            deal = Deal.Create(
                await deals.NextDealNoAsync(ct),
                input.TradeDate,
                input.CounterpartyId,
                input.CommodityId,
                input.LocationId,
                input.BuySell,
                input.DealType,
                input.Price,
                input.Volume,
                input.DeliveryStart,
                input.DeliveryEnd,
                currentUser.UserName,
                clock.UtcNow);
        }
        catch (DomainException ex)
        {
            return Error.Invalid(ex.Message);
        }

        deals.Add(deal);
        await deals.SaveChangesAsync(ct);
        return Result<DealDetailDto>.Ok(deal.ToDetail());
    }

    public async Task<Result<DealDetailDto>> EditAsync(int id, DealInput input, CancellationToken ct)
    {
        var deal = await deals.GetAsync(id, ct);
        if (deal is null)
        {
            return NotFound(id);
        }

        if (deal.Status != DealStatus.Draft)
        {
            return Error.Conflict($"Only Draft deals can be edited. This deal is {deal.Status}.");
        }

        var invalid = await CheckReferencesAsync(input, ct);
        if (invalid is not null)
        {
            return invalid;
        }

        try
        {
            deal.Edit(
                input.TradeDate,
                input.CounterpartyId,
                input.CommodityId,
                input.LocationId,
                input.BuySell,
                input.DealType,
                input.Price,
                input.Volume,
                input.DeliveryStart,
                input.DeliveryEnd,
                currentUser.UserName,
                clock.UtcNow);
        }
        catch (DomainException ex)
        {
            return Error.Invalid(ex.Message);
        }

        return await SaveAsync(deal, ct);
    }

    public Task<Result<DealDetailDto>> ValidateAsync(int id, string? note, CancellationToken ct) =>
        TransitionAsync(id, (d, user, at) => d.Validate(user, at, note), ct);

    public Task<Result<DealDetailDto>> ConfirmAsync(int id, string? note, CancellationToken ct) =>
        TransitionAsync(id, (d, user, at) => d.Confirm(user, at, note), ct);

    public Task<Result<DealDetailDto>> CancelAsync(int id, string? note, CancellationToken ct) =>
        TransitionAsync(id, (d, user, at) => d.Cancel(user, at, note), ct);

    private async Task<Result<DealDetailDto>> TransitionAsync(
        int id,
        Action<Deal, string, DateTimeOffset> move,
        CancellationToken ct)
    {
        var deal = await deals.GetAsync(id, ct);
        if (deal is null)
        {
            return NotFound(id);
        }

        try
        {
            move(deal, currentUser.UserName, clock.UtcNow);
        }
        catch (InvalidDealTransitionException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return await SaveAsync(deal, ct);
    }

    private async Task<Result<DealDetailDto>> SaveAsync(Deal deal, CancellationToken ct)
    {
        try
        {
            await deals.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException ex)
        {
            return Error.Conflict(ex.Message);
        }

        return Result<DealDetailDto>.Ok(deal.ToDetail());
    }

    private async Task<Error?> CheckReferencesAsync(DealInput input, CancellationToken ct)
    {
        var fields = new Dictionary<string, string[]>();

        var counterparty = (await masterData.GetCounterpartiesAsync(ct)).FirstOrDefault(c => c.Id == input.CounterpartyId);
        if (counterparty is null)
        {
            fields[nameof(DealInput.CounterpartyId)] = ["Counterparty does not exist."];
        }
        else if (!counterparty.IsActive)
        {
            fields[nameof(DealInput.CounterpartyId)] = ["Counterparty is not active."];
        }

        if ((await masterData.GetCommoditiesAsync(ct)).All(c => c.Id != input.CommodityId))
        {
            fields[nameof(DealInput.CommodityId)] = ["Commodity does not exist."];
        }

        var location = (await masterData.GetLocationsAsync(ct)).FirstOrDefault(l => l.Id == input.LocationId);
        if (location is null)
        {
            fields[nameof(DealInput.LocationId)] = ["Location does not exist."];
        }
        else if (location.CommodityId != input.CommodityId)
        {
            fields[nameof(DealInput.LocationId)] = ["Location does not belong to the selected commodity."];
        }

        return fields.Count == 0 ? null : Error.Invalid("The deal has invalid references.", fields);
    }

    private static Error NotFound(int id) => Error.NotFound($"Deal {id} was not found.");
}
