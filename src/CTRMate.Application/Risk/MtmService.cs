using CTRMate.Application.Abstractions;
using CTRMate.Domain.Risk;

namespace CTRMate.Application.Risk;

public sealed record MtmSkipDto(string DealNo, DateOnly DeliveryMonth, string Reason);

public sealed record MtmRunResultDto(
    DateOnly ValuationDate,
    int Valued,
    int Skipped,
    IReadOnlyList<MtmSkipDto> SkippedLegs,
    decimal TotalMtm,
    decimal TotalDailyPnl);

public sealed record MtmRowDto(
    string DealNo,
    int DealId,
    string Commodity,
    string Location,
    DateOnly DeliveryMonth,
    decimal Volume,
    decimal DealPrice,
    DateOnly CurveDate,
    decimal CurvePrice,
    decimal Mtm,
    decimal DailyPnl);

public sealed record MtmTotalDto(string Commodity, string Currency, decimal Mtm, decimal DailyPnl);

public sealed record MtmReportDto(
    DateOnly? ValuationDate,
    IReadOnlyList<DateOnly> AvailableDates,
    IReadOnlyList<MtmRowDto> Rows,
    IReadOnlyList<MtmTotalDto> Totals);

public sealed class MtmService(
    IDealRepository deals,
    ICurveRepository curves,
    IMtmRepository results,
    IMasterDataRepository masterData)
{
    /// <summary>
    /// Values all live legs for <paramref name="valuationDate"/> and replaces that date's stored results.
    /// Later dates are not recalculated (known v1 limitation, DESIGN §4).
    /// </summary>
    public async Task<MtmRunResultDto> RunAsync(DateOnly valuationDate, CancellationToken ct)
    {
        var live = await deals.ListWithLegsAsync([.. PositionCalculator.LiveStatuses], valuationDate, ct);
        var curve = await curves.ListUpToAsync(valuationDate, ct);
        var calculation = MtmCalculator.Calculate(valuationDate, live, curve);

        var previous = (await results.GetPreviousAsync(valuationDate, ct))
            .ToDictionary(r => (r.DealId, r.DeliveryMonth), r => r.Mtm);

        var stored = calculation.Lines
            .Select(line => new MtmResult(
                valuationDate,
                line,
                MtmResult.DailyPnlFrom(line.Mtm, previous.TryGetValue((line.DealId, line.DeliveryMonth), out var p) ? p : null)))
            .ToList();

        await results.ReplaceAsync(valuationDate, stored, ct);

        var dealNo = live.ToDictionary(d => d.Id, d => d.DealNo);
        var skipped = calculation.Skipped
            .Select(s => new MtmSkipDto(dealNo.GetValueOrDefault(s.DealId, s.DealId.ToString()), s.DeliveryMonth, s.Reason))
            .ToList();

        return new MtmRunResultDto(
            valuationDate,
            stored.Count,
            skipped.Count,
            skipped,
            stored.Sum(r => r.Mtm),
            stored.Sum(r => r.DailyPnl));
    }

    /// <summary>Stored results for a date, or for the latest date with results when none is given.</summary>
    public async Task<MtmReportDto> GetAsync(DateOnly? valuationDate, CancellationToken ct)
    {
        var dates = await results.GetValuationDatesAsync(ct);
        var date = valuationDate ?? (dates.Count > 0 ? dates[0] : null);
        if (date is null)
        {
            return new MtmReportDto(null, dates, [], []);
        }

        var rows = await results.GetAsync(date.Value, ct);
        var commodities = await masterData.GetCommoditiesAsync(ct);
        var locations = await masterData.GetLocationsAsync(ct);
        var dealNos = (await deals.ListAsync(null, null, ct)).ToDictionary(d => d.Id, d => d.DealNo);

        string CommodityCode(int id) => commodities.FirstOrDefault(c => c.Id == id)?.Code ?? id.ToString();

        var rowDtos = rows
            .OrderBy(r => r.CommodityId).ThenBy(r => r.LocationId).ThenBy(r => r.DealId).ThenBy(r => r.DeliveryMonth)
            .Select(r => new MtmRowDto(
                dealNos.GetValueOrDefault(r.DealId, r.DealId.ToString()),
                r.DealId,
                CommodityCode(r.CommodityId),
                locations.FirstOrDefault(l => l.Id == r.LocationId)?.Code ?? r.LocationId.ToString(),
                r.DeliveryMonth,
                r.Volume,
                r.DealPrice,
                r.CurveDate,
                r.CurvePrice,
                r.Mtm,
                r.DailyPnl))
            .ToList();

        var totals = rows
            .GroupBy(r => r.CommodityId)
            .OrderBy(g => g.Key)
            .Select(g => new MtmTotalDto(
                CommodityCode(g.Key),
                commodities.FirstOrDefault(c => c.Id == g.Key)?.Currency ?? "",
                g.Sum(r => r.Mtm),
                g.Sum(r => r.DailyPnl)))
            .ToList();

        return new MtmReportDto(date, dates, rowDtos, totals);
    }
}
