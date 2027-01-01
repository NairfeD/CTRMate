using CTRMate.Application.Abstractions;
using CTRMate.Domain.Risk;

namespace CTRMate.Application.Risk;

public sealed record PositionRowDto(string Commodity, string Location, string Unit, DateOnly DeliveryMonth, decimal NetVolume);

public sealed record PositionReportDto(DateOnly AsOf, IReadOnlyList<PositionRowDto> Rows);

public sealed class PositionService(IDealRepository deals, IMasterDataRepository masterData, IClock clock)
{
    public async Task<PositionReportDto> GetAsync(DateOnly? asOf, CancellationToken ct)
    {
        var date = asOf ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
        var commodities = await masterData.GetCommoditiesAsync(ct);
        var locations = await masterData.GetLocationsAsync(ct);
        var live = await deals.ListWithLegsAsync([.. PositionCalculator.LiveStatuses], date, ct);

        var rows = PositionCalculator.Calculate(live, date)
            .Select(r =>
            {
                var commodity = commodities.FirstOrDefault(c => c.Id == r.CommodityId);
                return new PositionRowDto(
                    commodity?.Code ?? r.CommodityId.ToString(),
                    locations.FirstOrDefault(l => l.Id == r.LocationId)?.Code ?? r.LocationId.ToString(),
                    commodity?.Unit ?? "",
                    r.DeliveryMonth,
                    r.NetVolume);
            })
            .ToList();

        return new PositionReportDto(date, rows);
    }
}
