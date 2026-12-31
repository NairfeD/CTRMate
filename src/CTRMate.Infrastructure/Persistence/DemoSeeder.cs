using CTRMate.Domain.Curves;
using CTRMate.Domain.Deals;
using CTRMate.Domain.MasterData;
using Microsoft.EntityFrameworkCore;

namespace CTRMate.Infrastructure.Persistence;

/// <summary>
/// Fills an empty database with fictional demo data. Dates are relative to <c>today</c>,
/// so the sample deals always have future delivery months.
/// </summary>
public static class DemoSeeder
{
    public const string SeedUser = "seed";

    public static async Task SeedAsync(CtrmDbContext db, DateOnly today, CancellationToken ct = default)
    {
        if (await db.Counterparties.AnyAsync(ct))
        {
            return;
        }

        var aurora = new Counterparty("Aurora Energy Trading", "AURORA");
        var bluewater = new Counterparty("Bluewater Gas Supply", "BLUEWTR");
        var summit = new Counterparty("Summit Power Partners", "SUMMIT");
        db.Counterparties.AddRange(aurora, bluewater, summit);

        var power = new Commodity("PWR", "Power", "MWh", "USD");
        var gas = new Commodity("NG", "Natural Gas", "MMBtu", "USD");
        db.Commodities.AddRange(power, gas);
        await db.SaveChangesAsync(ct);

        var northPwr = new Location("NORTH-PWR", "North Power Hub", power.Id);
        var southPwr = new Location("SOUTH-PWR", "South Power Hub", power.Id);
        var gulfGas = new Location("GULF-GAS", "Gulf Gas Hub", gas.Id);
        var westGas = new Location("WEST-GAS", "West Gas Hub", gas.Id);
        db.Locations.AddRange(northPwr, southPwr, gulfGas, westGas);
        await db.SaveChangesAsync(ct);

        var at = new DateTimeOffset(today.ToDateTime(new TimeOnly(9, 0)), TimeSpan.Zero);
        var firstOfMonth = new DateOnly(today.Year, today.Month, 1);
        var month1 = firstOfMonth.AddMonths(1);

        Deal NewDeal(int no, int daysAgo, Counterparty cp, Commodity c, Location l, BuySell side, DealType type,
            decimal price, decimal volume, int startOffset, int months) =>
            Deal.Create(
                $"CTM-{no:000000}",
                today.AddDays(-daysAgo),
                cp.Id,
                c.Id,
                l.Id,
                side,
                type,
                price,
                volume,
                month1.AddMonths(startOffset),
                month1.AddMonths(startOffset + months - 1),
                SeedUser,
                at.AddDays(-daysAgo));

        var deals = new[]
        {
            NewDeal(1, 10, aurora, power, northPwr, BuySell.Buy, DealType.Physical, 52.50m, 100m, 0, 3),
            NewDeal(2, 8, summit, power, southPwr, BuySell.Sell, DealType.Financial, 61.75m, 50m, 0, 6),
            NewDeal(3, 6, bluewater, gas, gulfGas, BuySell.Buy, DealType.Physical, 3.20m, 10000m, 1, 4),
            NewDeal(4, 3, aurora, gas, westGas, BuySell.Sell, DealType.Financial, 3.45m, 5000m, 0, 2),
            NewDeal(5, 1, summit, power, northPwr, BuySell.Buy, DealType.Physical, -5.00m, 25m, 2, 1),
        };

        deals[0].Validate(SeedUser, at.AddDays(-9));
        deals[0].Confirm(SeedUser, at.AddDays(-9));
        deals[1].Validate(SeedUser, at.AddDays(-7));
        deals[2].Validate(SeedUser, at.AddDays(-5));
        deals[2].Confirm(SeedUser, at.AddDays(-5));
        deals[3].Cancel(SeedUser, at.AddDays(-2), "Entered twice");

        db.Deals.AddRange(deals);
        db.CurvePoints.AddRange(DemoCurves(today, month1, [northPwr, southPwr, gulfGas, westGas]));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>The curve dates the seed creates: the three days before <paramref name="today"/>, oldest first.</summary>
    public static IReadOnlyList<DateOnly> SeedCurveDates(DateOnly today) => [today.AddDays(-3), today.AddDays(-2), today.AddDays(-1)];

    private static IEnumerable<CurvePoint> DemoCurves(DateOnly today, DateOnly month1, IReadOnlyList<Location> locations)
    {
        // Base price per hub, a winter/summer shape and a small move per curve date, so MTM changes from day to day.
        var basePrice = new Dictionary<string, decimal>
        {
            ["NORTH-PWR"] = 55m,
            ["SOUTH-PWR"] = 60m,
            ["GULF-GAS"] = 3.2m,
            ["WEST-GAS"] = 3.4m,
        };
        decimal[] moves = [0m, 0.015m, -0.01m];
        var dates = SeedCurveDates(today);

        for (var d = 0; d < dates.Count; d++)
        {
            foreach (var location in locations)
            {
                for (var m = 0; m < 12; m++)
                {
                    var month = month1.AddMonths(m);
                    var season = (decimal)Math.Cos((month.Month - 1) / 12.0 * 2 * Math.PI) * 0.1m;
                    var price = Math.Round(basePrice[location.Code] * (1 + season) * (1 + moves[d]), 4);
                    yield return new CurvePoint(dates[d], location.CommodityId, location.Id, month, price);
                }
            }
        }
    }
}
