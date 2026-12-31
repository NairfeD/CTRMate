using System.Globalization;
using CTRMate.Domain.Curves;
using CTRMate.Domain.MasterData;

namespace CTRMate.Application.Curves;

public sealed record CurveRowError(int Row, string Message);

public sealed record CurveParseResult(IReadOnlyList<CurvePoint> Points, IReadOnlyList<CurveRowError> Errors);

/// <summary>
/// Reads a forward curve CSV (DESIGN §4): header <c>CurveDate,Commodity,Location,DeliveryMonth,Price</c>,
/// dates as <c>yyyy-MM-dd</c>, delivery month as <c>yyyy-MM</c>, invariant decimal prices.
/// Every row is checked; the caller rejects the file if any error is returned.
/// </summary>
public static class CurveCsvParser
{
    public static readonly string[] Header = ["CurveDate", "Commodity", "Location", "DeliveryMonth", "Price"];

    public const int MaxRows = 10_000;

    public static CurveParseResult Parse(string content, IReadOnlyList<Commodity> commodities, IReadOnlyList<Location> locations)
    {
        var points = new List<CurvePoint>();
        var errors = new List<CurveRowError>();
        var lines = content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        var headerIndex = Array.FindIndex(lines, l => !string.IsNullOrWhiteSpace(l));
        if (headerIndex < 0)
        {
            return new CurveParseResult([], [new CurveRowError(1, "The file is empty.")]);
        }

        var header = lines[headerIndex].TrimStart('\uFEFF').Split(',').Select(h => h.Trim()).ToArray();
        if (!header.SequenceEqual(Header, StringComparer.OrdinalIgnoreCase))
        {
            return new CurveParseResult([], [new CurveRowError(headerIndex + 1, $"Header must be: {string.Join(",", Header)}.")]);
        }

        var commodityByCode = commodities.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        var locationByCode = locations.ToDictionary(l => l.Code, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<(DateOnly, int, int, DateOnly)>();
        var dataRows = 0;

        for (var i = headerIndex + 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var row = i + 1;
            if (++dataRows > MaxRows)
            {
                errors.Add(new CurveRowError(row, $"The file has more than {MaxRows} rows."));
                break;
            }

            var fields = line.Split(',').Select(f => f.Trim()).ToArray();
            if (fields.Length != Header.Length)
            {
                errors.Add(new CurveRowError(row, $"Expected {Header.Length} values but found {fields.Length}."));
                continue;
            }

            var rowErrors = new List<string>();

            if (!DateOnly.TryParseExact(fields[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var curveDate))
            {
                rowErrors.Add($"CurveDate '{fields[0]}' is not a yyyy-MM-dd date");
            }

            commodityByCode.TryGetValue(fields[1], out var commodity);
            if (commodity is null)
            {
                rowErrors.Add($"Commodity '{fields[1]}' does not exist");
            }

            locationByCode.TryGetValue(fields[2], out var location);
            if (location is null)
            {
                rowErrors.Add($"Location '{fields[2]}' does not exist");
            }
            else if (commodity is not null && location.CommodityId != commodity.Id)
            {
                rowErrors.Add($"Location '{fields[2]}' does not belong to commodity '{fields[1]}'");
            }

            if (!DateOnly.TryParseExact(fields[3], "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
            {
                rowErrors.Add($"DeliveryMonth '{fields[3]}' is not a yyyy-MM month");
            }

            if (!decimal.TryParse(fields[4], NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price))
            {
                rowErrors.Add($"Price '{fields[4]}' is not a number");
            }

            if (rowErrors.Count == 0 && !seen.Add((curveDate, commodity!.Id, location!.Id, month)))
            {
                rowErrors.Add("Duplicate of an earlier row (same CurveDate, Commodity, Location and DeliveryMonth)");
            }

            if (rowErrors.Count > 0)
            {
                errors.Add(new CurveRowError(row, string.Join("; ", rowErrors) + "."));
                continue;
            }

            points.Add(new CurvePoint(curveDate, commodity!.Id, location!.Id, month, price));
        }

        if (errors.Count == 0 && points.Count == 0)
        {
            errors.Add(new CurveRowError(headerIndex + 2, "The file has no data rows."));
        }

        return new CurveParseResult(errors.Count == 0 ? points : [], errors);
    }
}
