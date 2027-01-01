using CTRMate.Domain.Common;
using CTRMate.Domain.Deals;

namespace CTRMate.Domain.Tests.Deals;

public class DealEditTests
{
    private static readonly DateTimeOffset Later = TestDeals.At.AddDays(1);

    private static void EditDeal(Deal deal, decimal volume = 75m, decimal price = -12.5m) =>
        deal.Edit(
            new DateOnly(2027, 1, 16),
            counterpartyId: 2,
            commodityId: 2,
            locationId: 3,
            BuySell.Sell,
            DealType.Financial,
            price,
            volume,
            new DateOnly(2027, 6, 1),
            new DateOnly(2027, 7, 1),
            "trader-2",
            Later);

    [Fact]
    public void Editing_a_draft_updates_terms_regenerates_legs_and_writes_audit()
    {
        var deal = TestDeals.Draft();

        EditDeal(deal);

        deal.TradeDate.Should().Be(new DateOnly(2027, 1, 16));
        deal.CounterpartyId.Should().Be(2);
        deal.CommodityId.Should().Be(2);
        deal.LocationId.Should().Be(3);
        deal.BuySell.Should().Be(BuySell.Sell);
        deal.DealType.Should().Be(DealType.Financial);
        deal.Price.Should().Be(-12.5m);
        deal.Legs.Select(l => l.DeliveryMonth).Should().Equal(new DateOnly(2027, 6, 1), new DateOnly(2027, 7, 1));
        deal.Legs.Should().OnlyContain(l => l.Volume == 75m);
        deal.Status.Should().Be(DealStatus.Draft);

        var audit = deal.Audits[^1];
        audit.Action.Should().Be(DealAuditAction.Edited);
        audit.ChangedBy.Should().Be("trader-2");
        audit.ChangedAt.Should().Be(Later);
    }

    [Theory]
    [InlineData(DealStatus.Validated)]
    [InlineData(DealStatus.Confirmed)]
    [InlineData(DealStatus.Cancelled)]
    public void Only_draft_deals_can_be_edited(DealStatus status)
    {
        var deal = TestDeals.InStatus(status);
        var auditsBefore = deal.Audits.Count;

        var act = () => EditDeal(deal);

        act.Should().Throw<DomainException>().WithMessage("Only Draft deals can be edited*");
        deal.Price.Should().Be(50m);
        deal.Audits.Should().HaveCount(auditsBefore);
    }

    [Fact]
    public void Edit_with_invalid_volume_changes_nothing()
    {
        var deal = TestDeals.Draft();

        var act = () => EditDeal(deal, volume: 0m);

        act.Should().Throw<DomainException>().WithMessage("Volume must be greater than zero.");
        deal.Price.Should().Be(50m);
        deal.Legs.Should().HaveCount(3);
        deal.Audits.Should().ContainSingle();
    }
}
