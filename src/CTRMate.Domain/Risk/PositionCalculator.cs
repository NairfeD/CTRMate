using CTRMate.Domain.Common;
using CTRMate.Domain.Deals;

namespace CTRMate.Domain.Risk;

public sealed record PositionRow(int CommodityId, int LocationId, DateOnly DeliveryMonth, decimal NetVolume);

/// <summary>Net position per commodity, location and delivery month (DESIGN §4).</summary>
public static class PositionCalculator
{
    /// <summary>Statuses whose deals count towards position and MTM.</summary>
    public static readonly IReadOnlySet<DealStatus> LiveStatuses = new HashSet<DealStatus> { DealStatus.Validated, DealStatus.Confirmed };

    public static int Direction(BuySell side) => side == BuySell.Buy ? 1 : -1;

    /// <summary>
    /// Sums Volume x Direction for deals whose current status is Validated or Confirmed, traded on or before
    /// <paramref name="asOf"/>, over legs from the month of <paramref name="asOf"/> onward.
    /// Rows that net to zero are kept, so a hedged month is still visible.
    /// </summary>
    public static IReadOnlyList<PositionRow> Calculate(IEnumerable<Deal> deals, DateOnly asOf)
    {
        var firstMonth = DeliveryMonth.StartOf(asOf);

        return deals
            .Where(d => LiveStatuses.Contains(d.Status) && d.TradeDate <= asOf)
            .SelectMany(d => d.Legs
                .Where(l => l.DeliveryMonth >= firstMonth)
                .Select(l => (d.CommodityId, d.LocationId, l.DeliveryMonth, Volume: l.Volume * Direction(d.BuySell))))
            .GroupBy(x => (x.CommodityId, x.LocationId, x.DeliveryMonth))
            .Select(g => new PositionRow(g.Key.CommodityId, g.Key.LocationId, g.Key.DeliveryMonth, g.Sum(x => x.Volume)))
            .OrderBy(r => r.CommodityId).ThenBy(r => r.LocationId).ThenBy(r => r.DeliveryMonth)
            .ToList();
    }
}
