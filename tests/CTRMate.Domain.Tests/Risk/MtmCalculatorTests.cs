using CTRMate.Domain.Curves;
using CTRMate.Domain.Deals;
using CTRMate.Domain.Risk;

namespace CTRMate.Domain.Tests.Risk;

public class MtmCalculatorTests
{
    private static readonly DateOnly Valuation = new(2027, 2, 10);
    private static readonly DateOnly March = new(2027, 3, 1);

    private static Deal Deal(BuySell side = BuySell.Buy, decimal price = 50m, decimal volume = 100m, DateOnly? start = null,
        DateOnly? end = null, DateOnly? tradeDate = null, DealStatus status = DealStatus.Confirmed) =>
        PositionCalculatorTests.NewDeal(side, volume, start ?? March, end ?? start ?? March, tradeDate, status, price: price);

    private static CurvePoint Point(DateOnly month, decimal price, DateOnly? curveDate = null, int locationId = 1) =>
        new(curveDate ?? new DateOnly(2027, 2, 9), 1, locationId, month, price);

    [Theory]
    [InlineData(BuySell.Buy, 50.00, 55.00, 100, 500.00)]
    [InlineData(BuySell.Sell, 50.00, 55.00, 100, -500.00)]
    [InlineData(BuySell.Buy, 3.20, 2.95, 10000, -2500.00)]
    [InlineData(BuySell.Sell, 3.20, 2.95, 10000, 2500.00)]
    public void Worked_examples_from_the_design(BuySell side, decimal dealPrice, decimal curvePrice, decimal volume, decimal expected)
    {
        MtmCalculator.LegMtm(side, dealPrice, curvePrice, volume).Should().Be(expected);

        var result = MtmCalculator.Calculate(Valuation, [Deal(side, dealPrice, volume)], [Point(March, curvePrice)]);
        result.Lines.Should().ContainSingle().Which.Mtm.Should().Be(expected);
    }

    [Theory]
    [InlineData(0.005, 0.00)]
    [InlineData(0.015, 0.02)]
    [InlineData(0.025, 0.02)]
    [InlineData(-0.015, -0.02)]
    public void Rounds_to_two_decimals_with_bankers_rounding(decimal curvePrice, decimal expected)
    {
        MtmCalculator.LegMtm(BuySell.Buy, 0m, curvePrice, 1m).Should().Be(expected);
    }

    [Fact]
    public void Negative_prices_are_valued_normally()
    {
        MtmCalculator.LegMtm(BuySell.Buy, -5m, -2m, 10m).Should().Be(30m);
        MtmCalculator.LegMtm(BuySell.Sell, 10m, -4m, 10m).Should().Be(140m);
    }

    [Fact]
    public void Past_delivery_month_is_excluded_and_current_month_is_valued()
    {
        var deal = Deal(start: new DateOnly(2027, 1, 1), end: March, tradeDate: new DateOnly(2026, 12, 1));
        var curve = new[] { Point(new DateOnly(2027, 1, 1), 60m), Point(new DateOnly(2027, 2, 1), 60m), Point(March, 60m) };

        MtmCalculator.Calculate(Valuation, [deal], curve).Lines.Select(l => l.DeliveryMonth.Month).Should().Equal(2, 3);
    }

    [Theory]
    [InlineData(DealStatus.Draft)]
    [InlineData(DealStatus.Cancelled)]
    public void Draft_and_cancelled_deals_are_excluded(DealStatus status)
    {
        var result = MtmCalculator.Calculate(Valuation, [Deal(status: status)], [Point(March, 60m)]);

        result.Lines.Should().BeEmpty();
        result.Skipped.Should().BeEmpty();
    }

    [Fact]
    public void Validated_deal_is_included()
    {
        MtmCalculator.Calculate(Valuation, [Deal(status: DealStatus.Validated)], [Point(March, 60m)]).Lines.Should().ContainSingle();
    }

    [Fact]
    public void Deal_traded_after_the_valuation_date_is_excluded()
    {
        var result = MtmCalculator.Calculate(Valuation, [Deal(tradeDate: Valuation.AddDays(1))], [Point(March, 60m)]);

        result.Lines.Should().BeEmpty();
    }

    [Fact]
    public void Missing_curve_price_skips_the_leg_and_reports_it()
    {
        var deal = Deal(start: March, end: new DateOnly(2027, 4, 1));

        var result = MtmCalculator.Calculate(Valuation, [deal], [Point(March, 60m)]);

        result.Lines.Should().ContainSingle().Which.DeliveryMonth.Should().Be(March);
        result.Skipped.Should().ContainSingle()
            .Which.Should().Be(new MtmSkip(deal.Id, new DateOnly(2027, 4, 1), MtmCalculator.NoCurveReason));
    }

    [Fact]
    public void Uses_the_latest_curve_date_on_or_before_the_valuation_date()
    {
        var curve = new[]
        {
            Point(March, 52m, new DateOnly(2027, 2, 1)),
            Point(March, 58m, new DateOnly(2027, 2, 9)),
            Point(March, 99m, new DateOnly(2027, 2, 11)),
        };

        var line = MtmCalculator.Calculate(Valuation, [Deal()], curve).Lines.Single();

        line.CurveDate.Should().Be(new DateOnly(2027, 2, 9));
        line.CurvePrice.Should().Be(58m);
        line.Mtm.Should().Be(800m);
    }

    [Fact]
    public void Curve_of_another_location_is_not_used()
    {
        var result = MtmCalculator.Calculate(Valuation, [Deal()], [Point(March, 60m, locationId: 2)]);

        result.Lines.Should().BeEmpty();
        result.Skipped.Should().ContainSingle();
    }
}
