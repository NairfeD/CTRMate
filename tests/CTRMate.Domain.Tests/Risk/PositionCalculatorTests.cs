using CTRMate.Domain.Deals;
using CTRMate.Domain.Risk;

namespace CTRMate.Domain.Tests.Risk;

public class PositionCalculatorTests
{
    private static readonly DateOnly AsOf = new(2027, 2, 10);

    internal static Deal NewDeal(
        BuySell side,
        decimal volume,
        DateOnly start,
        DateOnly end,
        DateOnly? tradeDate = null,
        DealStatus status = DealStatus.Confirmed,
        int locationId = 1,
        decimal price = 50m)
    {
        var deal = Deal.Create("CTM-1", tradeDate ?? new DateOnly(2027, 1, 15), 1, 1, locationId, side, DealType.Physical,
            price, volume, start, end, "u", DateTimeOffset.UnixEpoch);
        if (status is DealStatus.Validated or DealStatus.Confirmed)
        {
            deal.Validate("u", DateTimeOffset.UnixEpoch);
        }

        if (status == DealStatus.Confirmed)
        {
            deal.Confirm("u", DateTimeOffset.UnixEpoch);
        }

        if (status == DealStatus.Cancelled)
        {
            deal.Cancel("u", DateTimeOffset.UnixEpoch);
        }

        return deal;
    }

    [Fact]
    public void Buy_and_sell_of_the_same_month_net_out_and_the_row_is_kept()
    {
        var deals = new[]
        {
            NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1)),
            NewDeal(BuySell.Sell, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), status: DealStatus.Validated),
        };

        PositionCalculator.Calculate(deals, AsOf).Should().ContainSingle()
            .Which.Should().Be(new PositionRow(1, 1, new DateOnly(2027, 3, 1), 0m));
    }

    [Fact]
    public void Sell_counts_negative_and_months_are_grouped()
    {
        var deals = new[]
        {
            NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 4, 1)),
            NewDeal(BuySell.Sell, 30m, new DateOnly(2027, 4, 1), new DateOnly(2027, 5, 1)),
        };

        PositionCalculator.Calculate(deals, AsOf).Select(r => (r.DeliveryMonth.Month, r.NetVolume))
            .Should().Equal((3, 100m), (4, 70m), (5, -30m));
    }

    [Fact]
    public void Deal_traded_after_asOf_is_excluded()
    {
        var deals = new[] { NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), tradeDate: new DateOnly(2027, 2, 11)) };

        PositionCalculator.Calculate(deals, AsOf).Should().BeEmpty();
    }

    [Fact]
    public void Deal_traded_on_asOf_is_included()
    {
        var deals = new[] { NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), tradeDate: AsOf) };

        PositionCalculator.Calculate(deals, AsOf).Should().ContainSingle();
    }

    [Fact]
    public void Past_delivery_months_are_excluded_but_the_current_month_is_kept()
    {
        var deals = new[] { NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 1, 1), new DateOnly(2027, 3, 1), tradeDate: new DateOnly(2026, 12, 1)) };

        PositionCalculator.Calculate(deals, AsOf).Select(r => r.DeliveryMonth.Month).Should().Equal(2, 3);
    }

    [Theory]
    [InlineData(DealStatus.Draft)]
    [InlineData(DealStatus.Cancelled)]
    public void Draft_and_cancelled_deals_are_excluded(DealStatus status)
    {
        var deals = new[] { NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), status: status) };

        PositionCalculator.Calculate(deals, AsOf).Should().BeEmpty();
    }

    [Fact]
    public void Different_locations_are_separate_rows()
    {
        var deals = new[]
        {
            NewDeal(BuySell.Buy, 100m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), locationId: 1),
            NewDeal(BuySell.Buy, 50m, new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), locationId: 2),
        };

        PositionCalculator.Calculate(deals, AsOf).Select(r => (r.LocationId, r.NetVolume)).Should().Equal((1, 100m), (2, 50m));
    }
}
