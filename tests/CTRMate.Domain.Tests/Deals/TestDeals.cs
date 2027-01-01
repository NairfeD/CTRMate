using CTRMate.Domain.Deals;

namespace CTRMate.Domain.Tests.Deals;

internal static class TestDeals
{
    public static readonly DateTimeOffset At = new(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);

    public static Deal Draft() =>
        Deal.Create(
            "CTM-000001",
            new DateOnly(2027, 1, 15),
            counterpartyId: 1,
            commodityId: 1,
            locationId: 1,
            BuySell.Buy,
            DealType.Physical,
            price: 50m,
            monthlyVolume: 100m,
            new DateOnly(2027, 2, 1),
            new DateOnly(2027, 4, 1),
            "demo-user",
            At);

    public static Deal InStatus(DealStatus status)
    {
        var deal = Draft();
        switch (status)
        {
            case DealStatus.Validated:
                deal.Validate("demo-user", At);
                break;
            case DealStatus.Confirmed:
                deal.Validate("demo-user", At);
                deal.Confirm("demo-user", At);
                break;
            case DealStatus.Cancelled:
                deal.Cancel("demo-user", At);
                break;
        }

        return deal;
    }
}
