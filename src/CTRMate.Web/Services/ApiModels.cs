namespace CTRMate.Web.Services;

// Copies of the API contracts. The Web project stays standalone and talks to the API over HTTP only.
public enum BuySell
{
    Buy = 1,
    Sell = 2,
}

public enum DealType
{
    Physical = 1,
    Financial = 2,
}

public enum DealStatus
{
    Draft = 1,
    Validated = 2,
    Confirmed = 3,
    Cancelled = 4,
}

public sealed record CounterpartyDto(int Id, string Name, string ShortCode, bool IsActive);

public sealed record CommodityDto(int Id, string Code, string Name, string Unit, string Currency);

public sealed record LocationDto(int Id, string Code, string Name, int CommodityId);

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
    string Action,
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

public sealed record ProblemDto(string? Title, string? Detail, int? Status, Dictionary<string, string[]>? Errors);

public sealed record CurvePointDto(DateOnly CurveDate, string Commodity, string Location, DateOnly DeliveryMonth, decimal Price);

public sealed record CurveUploadResult(int PointsImported, int GroupsReplaced, IReadOnlyList<DateOnly> CurveDates);

public sealed record PositionRowDto(string Commodity, string Location, string Unit, DateOnly DeliveryMonth, decimal NetVolume);

public sealed record PositionReportDto(DateOnly AsOf, IReadOnlyList<PositionRowDto> Rows);

public sealed record MtmRowDto(
    string DealNo,
    int DealId,
    string Commodity,
    string Location,
    DateOnly DeliveryMonth,
    decimal Volume,
    decimal DealPrice,
    DateOnly CurveDate,
    decimal CurvePrice,
    decimal Mtm,
    decimal DailyPnl);

public sealed record MtmTotalDto(string Commodity, string Currency, decimal Mtm, decimal DailyPnl);

public sealed record MtmReportDto(
    DateOnly? ValuationDate,
    IReadOnlyList<DateOnly> AvailableDates,
    IReadOnlyList<MtmRowDto> Rows,
    IReadOnlyList<MtmTotalDto> Totals);
