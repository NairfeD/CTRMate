using CTRMate.Domain.Common;
using CTRMate.Domain.Curves;
using CTRMate.Domain.Deals;

namespace CTRMate.Domain.Risk;

public sealed record MtmLine(
    int DealId,
    int CommodityId,
    int LocationId,
    DateOnly DeliveryMonth,
    decimal Volume,
    decimal DealPrice,
    DateOnly CurveDate,
    decimal CurvePrice,
    decimal Mtm);

public sealed record MtmSkip(int DealId, DateOnly DeliveryMonth, string Reason);

public sealed record MtmCalculation(DateOnly ValuationDate, IReadOnlyList<MtmLine> Lines, IReadOnlyList<MtmSkip> Skipped);

/// <summary>Mark-to-market per leg against the forward curve (DESIGN §4).</summary>
public static class MtmCalculator
{
    public const string NoCurveReason = "No curve price on or before the valuation date";

    /// <summary>(CurvePrice - DealPrice) x Volume x Direction, rounded to 2 decimals with banker's rounding.</summary>
    public static decimal LegMtm(BuySell side, decimal dealPrice, decimal curvePrice, decimal volume) =>
        Math.Round((curvePrice - dealPrice) * volume * PositionCalculator.Direction(side), 2, MidpointRounding.ToEven);

    /// <summary>
    /// Values every leg of Validated or Confirmed deals traded on or before <paramref name="valuationDate"/>,
    /// from the valuation month onward. Each leg uses the latest curve date on or before the valuation date
    /// for its commodity, location and month. A leg without a price is skipped and reported.
    /// </summary>
    public static MtmCalculation Calculate(DateOnly valuationDate, IEnumerable<Deal> deals, IEnumerable<CurvePoint> curve)
    {
        var firstMonth = DeliveryMonth.StartOf(valuationDate);

        var latest = curve
            .Where(p => p.CurveDate <= valuationDate)
            .GroupBy(p => (p.CommodityId, p.LocationId, p.DeliveryMonth))
            .ToDictionary(g => g.Key, g => g.MaxBy(p => p.CurveDate)!);

        var lines = new List<MtmLine>();
        var skipped = new List<MtmSkip>();

        foreach (var deal in deals.Where(d => PositionCalculator.LiveStatuses.Contains(d.Status) && d.TradeDate <= valuationDate))
        {
            foreach (var leg in deal.Legs.Where(l => l.DeliveryMonth >= firstMonth).OrderBy(l => l.DeliveryMonth))
            {
                if (!latest.TryGetValue((deal.CommodityId, deal.LocationId, leg.DeliveryMonth), out var point))
                {
                    skipped.Add(new MtmSkip(deal.Id, leg.DeliveryMonth, NoCurveReason));
                    continue;
                }

                lines.Add(new MtmLine(
                    deal.Id,
                    deal.CommodityId,
                    deal.LocationId,
                    leg.DeliveryMonth,
                    leg.Volume,
                    deal.Price,
                    point.CurveDate,
                    point.Price,
                    LegMtm(deal.BuySell, deal.Price, point.Price, leg.Volume)));
            }
        }

        return new MtmCalculation(valuationDate, lines, skipped);
    }
}
