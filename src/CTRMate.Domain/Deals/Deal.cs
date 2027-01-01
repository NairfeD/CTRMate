using CTRMate.Domain.Common;

namespace CTRMate.Domain.Deals;

/// <summary>
/// A fixed-price forward deal. It is split into one <see cref="DealLeg"/> per delivery month,
/// and the same monthly volume applies to every leg.
/// </summary>
public sealed class Deal
{
    private readonly List<DealLeg> _legs = [];
    private readonly List<DealAudit> _audits = [];

    private Deal()
    {
        DealNo = string.Empty;
        CreatedBy = string.Empty;
    }

    private Deal(
        string dealNo,
        DateOnly tradeDate,
        int counterpartyId,
        int commodityId,
        int locationId,
        BuySell buySell,
        DealType dealType,
        decimal price,
        string createdBy,
        DateTimeOffset createdAt)
    {
        DealNo = dealNo;
        TradeDate = tradeDate;
        CounterpartyId = counterpartyId;
        CommodityId = commodityId;
        LocationId = locationId;
        BuySell = buySell;
        DealType = dealType;
        Price = price;
        Status = DealStatus.Draft;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }

    /// <summary>Business key, for example <c>CTM-000123</c>.</summary>
    public string DealNo { get; private set; }

    public DateOnly TradeDate { get; private set; }

    public int CounterpartyId { get; private set; }

    public int CommodityId { get; private set; }

    public int LocationId { get; private set; }

    public BuySell BuySell { get; private set; }

    public DealType DealType { get; private set; }

    /// <summary>Fixed price per unit. May be negative, which happens in power markets.</summary>
    public decimal Price { get; private set; }

    public DealStatus Status { get; private set; }

    public string CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<DealLeg> Legs => _legs;

    public IReadOnlyList<DealAudit> Audits => _audits;

    /// <summary>
    /// Creates a Draft deal with one leg per month from <paramref name="deliveryStart"/> to
    /// <paramref name="deliveryEnd"/> (inclusive). Any day inside a month stands for that month.
    /// </summary>
    /// <exception cref="DomainException">A deal rule is broken.</exception>
    public static Deal Create(
        string dealNo,
        DateOnly tradeDate,
        int counterpartyId,
        int commodityId,
        int locationId,
        BuySell buySell,
        DealType dealType,
        decimal price,
        decimal monthlyVolume,
        DateOnly deliveryStart,
        DateOnly deliveryEnd,
        string createdBy,
        DateTimeOffset createdAt)
    {
        ValidateTerms(buySell, dealType, monthlyVolume);
        var months = DeliveryMonth.Range(deliveryStart, deliveryEnd);

        var deal = new Deal(
            Guard.NotBlank(dealNo, nameof(dealNo)),
            tradeDate,
            counterpartyId,
            commodityId,
            locationId,
            buySell,
            dealType,
            price,
            Guard.NotBlank(createdBy, nameof(createdBy)),
            createdAt);

        deal._legs.AddRange(months.Select(month => new DealLeg(month, monthlyVolume)));
        deal._audits.Add(new DealAudit(DealAuditAction.Created, null, DealStatus.Draft, deal.CreatedBy, createdAt));

        return deal;
    }

    /// <summary>Changes the terms of a Draft deal and regenerates its legs.</summary>
    /// <exception cref="DomainException">The deal is not Draft, or a deal rule is broken.</exception>
    public void Edit(
        DateOnly tradeDate,
        int counterpartyId,
        int commodityId,
        int locationId,
        BuySell buySell,
        DealType dealType,
        decimal price,
        decimal monthlyVolume,
        DateOnly deliveryStart,
        DateOnly deliveryEnd,
        string changedBy,
        DateTimeOffset changedAt)
    {
        if (Status != DealStatus.Draft)
        {
            throw new DomainException($"Only Draft deals can be edited. This deal is {Status}.");
        }

        ValidateTerms(buySell, dealType, monthlyVolume);
        var months = DeliveryMonth.Range(deliveryStart, deliveryEnd);
        var user = Guard.NotBlank(changedBy, nameof(changedBy));

        TradeDate = tradeDate;
        CounterpartyId = counterpartyId;
        CommodityId = commodityId;
        LocationId = locationId;
        BuySell = buySell;
        DealType = dealType;
        Price = price;

        _legs.Clear();
        _legs.AddRange(months.Select(month => new DealLeg(month, monthlyVolume)));
        _audits.Add(new DealAudit(DealAuditAction.Edited, Status, Status, user, changedAt));
    }

    /// <summary>Draft to Validated.</summary>
    public void Validate(string changedBy, DateTimeOffset changedAt, string? note = null) =>
        MoveTo(DealStatus.Validated, changedBy, changedAt, note);

    /// <summary>Validated to Confirmed.</summary>
    public void Confirm(string changedBy, DateTimeOffset changedAt, string? note = null) =>
        MoveTo(DealStatus.Confirmed, changedBy, changedAt, note);

    /// <summary>Draft or Validated to Cancelled.</summary>
    public void Cancel(string changedBy, DateTimeOffset changedAt, string? note = null) =>
        MoveTo(DealStatus.Cancelled, changedBy, changedAt, note);

    /// <summary>Returns whether the lifecycle allows moving from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static bool CanMove(DealStatus from, DealStatus to) => (from, to) switch
    {
        (DealStatus.Draft, DealStatus.Validated) => true,
        (DealStatus.Validated, DealStatus.Confirmed) => true,
        (DealStatus.Draft, DealStatus.Cancelled) => true,
        (DealStatus.Validated, DealStatus.Cancelled) => true,
        _ => false,
    };

    private void MoveTo(DealStatus target, string changedBy, DateTimeOffset changedAt, string? note)
    {
        if (!CanMove(Status, target))
        {
            throw new InvalidDealTransitionException(Status, target);
        }

        var user = Guard.NotBlank(changedBy, nameof(changedBy));
        var old = Status;
        Status = target;
        _audits.Add(new DealAudit(DealAuditAction.StatusChanged, old, target, user, changedAt, note));
    }

    private static void ValidateTerms(BuySell buySell, DealType dealType, decimal monthlyVolume)
    {
        if (!Enum.IsDefined(buySell))
        {
            throw new DomainException("Buy/sell is not valid.");
        }

        if (!Enum.IsDefined(dealType))
        {
            throw new DomainException("Deal type is not valid.");
        }

        if (monthlyVolume <= 0)
        {
            throw new DomainException("Volume must be greater than zero.");
        }
    }
}
