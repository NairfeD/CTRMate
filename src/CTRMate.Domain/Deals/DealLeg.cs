namespace CTRMate.Domain.Deals;

/// <summary>One delivery month of a deal.</summary>
public sealed class DealLeg
{
    private DealLeg()
    {
    }

    internal DealLeg(DateOnly deliveryMonth, decimal volume)
    {
        DeliveryMonth = deliveryMonth;
        Volume = volume;
    }

    public int Id { get; private set; }

    public int DealId { get; private set; }

    /// <summary>First day of the delivery month.</summary>
    public DateOnly DeliveryMonth { get; private set; }

    /// <summary>Volume for this month, in the commodity's unit. Always greater than zero.</summary>
    public decimal Volume { get; private set; }
}
