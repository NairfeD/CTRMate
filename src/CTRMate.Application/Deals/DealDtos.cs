using CTRMate.Domain.Deals;

namespace CTRMate.Application.Deals;

/// <summary>Input for creating or editing a deal. Delivery months are any day inside the month.</summary>
public sealed record DealInput(
    DateOnly TradeDate,
    int CounterpartyId,
    int CommodityId,
    int LocationId,
    BuySell BuySell,
    DealType DealType,
    decimal Price,
    decimal Volume,
    DateOnly DeliveryStart,
    DateOnly DeliveryEnd);

public sealed record TransitionInput(string? Note);

public sealed record DealSummaryDto(
    int Id,
    string DealNo,
    DateOnly TradeDate,
    int CounterpartyId,
    int CommodityId,
    int LocationId,
    BuySell BuySell,
    DealType DealType,
    decimal Price,
    DealStatus Status);

public sealed record DealLegDto(DateOnly DeliveryMonth, decimal Volume);

public sealed record DealAuditDto(
    DealAuditAction Action,
    DealStatus? OldStatus,
    DealStatus NewStatus,
    string ChangedBy,
    DateTimeOffset ChangedAt,
    string? Note);

public sealed record DealDetailDto(
    int Id,
    string DealNo,
    DateOnly TradeDate,
    int CounterpartyId,
    int CommodityId,
    int LocationId,
    BuySell BuySell,
    DealType DealType,
    decimal Price,
    DealStatus Status,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    IReadOnlyList<DealLegDto> Legs,
    IReadOnlyList<DealAuditDto> Audits,
    IReadOnlyList<DealStatus> AllowedTransitions);

internal static class DealMapping
{
    public static DealSummaryDto ToSummary(this Deal d) =>
        new(d.Id, d.DealNo, d.TradeDate, d.CounterpartyId, d.CommodityId, d.LocationId, d.BuySell, d.DealType, d.Price, d.Status);

    public static DealDetailDto ToDetail(this Deal d) =>
        new(
            d.Id,
            d.DealNo,
            d.TradeDate,
            d.CounterpartyId,
            d.CommodityId,
            d.LocationId,
            d.BuySell,
            d.DealType,
            d.Price,
            d.Status,
            d.CreatedBy,
            d.CreatedAt,
            d.Legs.OrderBy(l => l.DeliveryMonth).Select(l => new DealLegDto(l.DeliveryMonth, l.Volume)).ToList(),
            d.Audits.OrderBy(a => a.ChangedAt).ThenBy(a => a.Id).Select(a =>
                new DealAuditDto(a.Action, a.OldStatus, a.NewStatus, a.ChangedBy, a.ChangedAt, a.Note)).ToList(),
            Enum.GetValues<DealStatus>().Where(s => Deal.CanMove(d.Status, s)).ToList());
}
