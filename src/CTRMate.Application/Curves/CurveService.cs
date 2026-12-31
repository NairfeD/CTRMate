using CTRMate.Application.Abstractions;

namespace CTRMate.Application.Curves;

public sealed record CurvePointDto(DateOnly CurveDate, string Commodity, string Location, DateOnly DeliveryMonth, decimal Price);

public sealed record CurveUploadResult(int PointsImported, int GroupsReplaced, IReadOnlyList<DateOnly> CurveDates);

public sealed class CurveService(ICurveRepository curves, IMasterDataRepository masterData)
{
    public async Task<Result<CurveUploadResult>> UploadAsync(string csv, CancellationToken ct)
    {
        var parsed = CurveCsvParser.Parse(
            csv,
            await masterData.GetCommoditiesAsync(ct),
            await masterData.GetLocationsAsync(ct));

        if (parsed.Errors.Count > 0)
        {
            var fields = parsed.Errors
                .GroupBy(e => $"row {e.Row}")
                .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray());
            return Error.Invalid($"The file was rejected: {parsed.Errors.Count} row(s) have errors. Nothing was imported.", fields);
        }

        await curves.ReplaceAsync(parsed.Points, ct);

        var groups = parsed.Points.Select(p => (p.CurveDate, p.CommodityId, p.LocationId)).Distinct().Count();
        var dates = parsed.Points.Select(p => p.CurveDate).Distinct().Order().ToList();
        return Result<CurveUploadResult>.Ok(new CurveUploadResult(parsed.Points.Count, groups, dates));
    }

    public async Task<IReadOnlyList<CurvePointDto>> ListAsync(DateOnly? curveDate, string? commodityCode, CancellationToken ct)
    {
        var commodities = await masterData.GetCommoditiesAsync(ct);
        var locations = await masterData.GetLocationsAsync(ct);

        int? commodityId = null;
        if (!string.IsNullOrWhiteSpace(commodityCode))
        {
            var commodity = commodities.FirstOrDefault(c => string.Equals(c.Code, commodityCode.Trim(), StringComparison.OrdinalIgnoreCase));
            if (commodity is null)
            {
                return [];
            }

            commodityId = commodity.Id;
        }

        var points = await curves.ListAsync(curveDate, commodityId, ct);
        return points
            .OrderBy(p => p.CurveDate).ThenBy(p => p.CommodityId).ThenBy(p => p.LocationId).ThenBy(p => p.DeliveryMonth)
            .Select(p => new CurvePointDto(
                p.CurveDate,
                commodities.FirstOrDefault(c => c.Id == p.CommodityId)?.Code ?? p.CommodityId.ToString(),
                locations.FirstOrDefault(l => l.Id == p.LocationId)?.Code ?? p.LocationId.ToString(),
                p.DeliveryMonth,
                p.Price))
            .ToList();
    }
}
