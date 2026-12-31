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

        return deal;
    }
}
