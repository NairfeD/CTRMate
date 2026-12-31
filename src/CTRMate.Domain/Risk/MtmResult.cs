namespace CTRMate.Domain.Risk;

/// <summary>Stored MTM of one deal leg on one valuation date.</summary>
public sealed class MtmResult
{
    private MtmResult()
    {
    }

    public MtmResult(DateOnly valuationDate, MtmLine line, decimal dailyPnl)
    {
        ValuationDate = valuationDate;
        DealId = line.DealId;
        CommodityId = line.CommodityId;
        LocationId = line.LocationId;
        DeliveryMonth = line.DeliveryMonth;
        Volume = line.Volume;
        DealPrice = line.DealPrice;
        CurveDate = line.CurveDate;
        CurvePrice = line.CurvePrice;
        Mtm = line.Mtm;
        DailyPnl = dailyPnl;
    }

    public int Id { get; private set; }

    public DateOnly ValuationDate { get; private set; }

    public int DealId { get; private set; }

    public int CommodityId { get; private set; }

    public int LocationId { get; private set; }

    public DateOnly DeliveryMonth { get; private set; }

    public decimal Volume { get; private set; }

    public decimal DealPrice { get; private set; }

    public DateOnly CurveDate { get; private set; }

    public decimal CurvePrice { get; private set; }

    public decimal Mtm { get; private set; }

    /// <summary>MTM minus the MTM of the same leg on its previous valuation date; 0 if there is none.</summary>
    public decimal DailyPnl { get; private set; }

    /// <summary>DailyPnl for a new MTM, given the previous stored MTM of the same leg (or null).</summary>
    public static decimal DailyPnlFrom(decimal mtm, decimal? previousMtm) => previousMtm is null ? 0m : mtm - previousMtm.Value;
}
