namespace CTRMate.Domain.Curves;

/// <summary>One forward price: for a curve date, commodity, location and delivery month.</summary>
public sealed class CurvePoint
{
    private CurvePoint()
    {
    }

    /// <param name="price">Price per unit. May be negative.</param>
    public CurvePoint(DateOnly curveDate, int commodityId, int locationId, DateOnly deliveryMonth, decimal price)
    {
        CurveDate = curveDate;
        CommodityId = commodityId;
        LocationId = locationId;
        DeliveryMonth = CTRMate.Domain.Common.DeliveryMonth.StartOf(deliveryMonth);
        Price = price;
    }

    public int Id { get; private set; }

    public DateOnly CurveDate { get; private set; }

    public int CommodityId { get; private set; }

    public int LocationId { get; private set; }

    /// <summary>First day of the delivery month.</summary>
    public DateOnly DeliveryMonth { get; private set; }

    public decimal Price { get; private set; }
}
