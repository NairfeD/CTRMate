using CTRMate.Domain.Common;
using CTRMate.Domain.Deals;

namespace CTRMate.Domain.Tests.Deals;

public class DealCreateTests
{
    private static readonly DateTimeOffset CreatedAt = new(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);

    private static Deal CreateDeal(
        decimal price = 50m,
        decimal volume = 100m,
        DateOnly? start = null,
        DateOnly? end = null,
        string dealNo = "CTM-000001",
        string createdBy = "demo-user",
        BuySell buySell = BuySell.Buy,
        DealType dealType = DealType.Physical) =>
        Deal.Create(
            dealNo,
            tradeDate: new DateOnly(2027, 1, 15),
            counterpartyId: 1,
            commodityId: 1,
            locationId: 1,
            buySell,
            dealType,
            price,
            volume,
            start ?? new DateOnly(2027, 2, 1),
            end ?? new DateOnly(2027, 4, 1),
            createdBy,
            CreatedAt);

    [Fact]
    public void Feb_to_Apr_creates_three_legs_on_the_first_day_of_each_month()
    {
        var deal = CreateDeal(start: new DateOnly(2027, 2, 1), end: new DateOnly(2027, 4, 1));

        deal.Legs.Select(leg => leg.DeliveryMonth).Should().Equal(
            new DateOnly(2027, 2, 1),
            new DateOnly(2027, 3, 1),
            new DateOnly(2027, 4, 1));
    }

    [Fact]
    public void Days_inside_a_month_are_moved_to_the_first_day_of_that_month()
    {
        var deal = CreateDeal(start: new DateOnly(2027, 2, 14), end: new DateOnly(2027, 4, 30));

        deal.Legs.Should().HaveCount(3);
        deal.Legs.Should().OnlyContain(leg => leg.DeliveryMonth.Day == 1);
        deal.Legs[0].DeliveryMonth.Should().Be(new DateOnly(2027, 2, 1));
    }

    [Fact]
    public void Single_month_period_creates_one_leg()
    {
        var deal = CreateDeal(start: new DateOnly(2027, 5, 1), end: new DateOnly(2027, 5, 1));

        deal.Legs.Should().ContainSingle().Which.DeliveryMonth.Should().Be(new DateOnly(2027, 5, 1));
    }

    [Fact]
    public void Period_across_a_year_end_creates_legs_in_order()
    {
        var deal = CreateDeal(start: new DateOnly(2027, 11, 1), end: new DateOnly(2028, 2, 1));

        deal.Legs.Select(leg => leg.DeliveryMonth).Should().Equal(
            new DateOnly(2027, 11, 1),
            new DateOnly(2027, 12, 1),
            new DateOnly(2028, 1, 1),
            new DateOnly(2028, 2, 1));
    }

    [Fact]
    public void Every_leg_gets_the_same_monthly_volume()
    {
        var deal = CreateDeal(volume: 250.5m);

        deal.Legs.Should().OnlyContain(leg => leg.Volume == 250.5m);
    }

    [Fact]
    public void End_month_before_start_month_is_rejected()
    {
        var act = () => CreateDeal(start: new DateOnly(2027, 4, 1), end: new DateOnly(2027, 2, 1));

        act.Should().Throw<DomainException>().WithMessage("*end month*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.0001)]
    public void Volume_must_be_greater_than_zero(decimal volume)
    {
        var act = () => CreateDeal(volume: volume);

        act.Should().Throw<DomainException>().WithMessage("Volume must be greater than zero.");
    }

    [Theory]
    [InlineData(-25.5)]
    [InlineData(0)]
    [InlineData(55.25)]
    public void Negative_zero_and_positive_prices_are_allowed(decimal price)
    {
        var deal = CreateDeal(price: price);

        deal.Price.Should().Be(price);
    }

    [Fact]
    public void New_deal_starts_as_draft_and_keeps_its_details()
    {
        var deal = CreateDeal(buySell: BuySell.Sell, dealType: DealType.Financial);

        deal.Status.Should().Be(DealStatus.Draft);
        deal.DealNo.Should().Be("CTM-000001");
        deal.TradeDate.Should().Be(new DateOnly(2027, 1, 15));
        deal.BuySell.Should().Be(BuySell.Sell);
        deal.DealType.Should().Be(DealType.Financial);
        deal.CreatedBy.Should().Be("demo-user");
        deal.CreatedAt.Should().Be(CreatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Deal_number_is_required(string dealNo)
    {
        var act = () => CreateDeal(dealNo: dealNo);

        act.Should().Throw<DomainException>().WithMessage("dealNo is required.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Created_by_is_required(string createdBy)
    {
        var act = () => CreateDeal(createdBy: createdBy);

        act.Should().Throw<DomainException>().WithMessage("createdBy is required.");
    }

    [Fact]
    public void Unknown_buy_sell_value_is_rejected()
    {
        var act = () => CreateDeal(buySell: (BuySell)99);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Unknown_deal_type_value_is_rejected()
    {
        var act = () => CreateDeal(dealType: (DealType)99);

        act.Should().Throw<DomainException>();
    }
}
