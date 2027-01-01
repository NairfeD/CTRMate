using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CTRMate.Web.Services;

/// <summary>Typed client for the CTRMate API. Master data is cached for the session.</summary>
public sealed class CtrmApi(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private IReadOnlyList<CounterpartyDto>? _counterparties;
    private IReadOnlyList<CommodityDto>? _commodities;
    private IReadOnlyList<LocationDto>? _locations;

    public async Task<IReadOnlyList<CounterpartyDto>> CounterpartiesAsync() =>
        _counterparties ??= await GetAsync<List<CounterpartyDto>>("api/counterparties");

    public async Task<IReadOnlyList<CommodityDto>> CommoditiesAsync() =>
        _commodities ??= await GetAsync<List<CommodityDto>>("api/commodities");

    public async Task<IReadOnlyList<LocationDto>> LocationsAsync() =>
        _locations ??= await GetAsync<List<LocationDto>>("api/locations");

    public Task<List<DealSummaryDto>> DealsAsync(DealStatus? status, string? commodity)
    {
        var query = new List<string>();
        if (status is not null)
        {
            query.Add($"status={status}");
        }

        if (!string.IsNullOrEmpty(commodity))
        {
            query.Add($"commodity={Uri.EscapeDataString(commodity)}");
        }

        return GetAsync<List<DealSummaryDto>>("api/deals" + (query.Count > 0 ? "?" + string.Join("&", query) : ""));
    }

    public Task<DealDetailDto> DealAsync(int id) => GetAsync<DealDetailDto>($"api/deals/{id}");

    public Task<DealDetailDto> CreateDealAsync(DealInput input) => SendAsync(HttpMethod.Post, "api/deals", input);

    public Task<DealDetailDto> EditDealAsync(int id, DealInput input) => SendAsync(HttpMethod.Put, $"api/deals/{id}", input);

    public Task<DealDetailDto> MoveDealAsync(int id, DealStatus target, string? note)
    {
        var action = target switch
        {
            DealStatus.Validated => "validate",
            DealStatus.Confirmed => "confirm",
            DealStatus.Cancelled => "cancel",
            _ => throw new ArgumentOutOfRangeException(nameof(target)),
        };

        return SendAsync(HttpMethod.Post, $"api/deals/{id}/{action}", new { note });
    }

    public Task<List<CurvePointDto>> CurvesAsync(DateOnly? curveDate, string? commodity)
    {
        var query = new List<string>();
        if (curveDate is not null)
        {
            query.Add($"curveDate={curveDate:yyyy-MM-dd}");
        }

        if (!string.IsNullOrEmpty(commodity))
        {
            query.Add($"commodity={Uri.EscapeDataString(commodity)}");
        }

        return GetAsync<List<CurvePointDto>>("api/curves" + (query.Count > 0 ? "?" + string.Join("&", query) : ""));
    }

    public async Task<CurveUploadResult> UploadCurveAsync(Stream file, string fileName)
    {
        using var content = new MultipartFormDataContent();
        var stream = new StreamContent(file);
        stream.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/csv");
        content.Add(stream, "file", fileName);
        using var response = await http.PostAsync("api/curves/upload", content);
        return await ReadAsync<CurveUploadResult>(response);
    }

    public Task<PositionReportDto> PositionsAsync(DateOnly? asOf) =>
        GetAsync<PositionReportDto>("api/positions" + (asOf is null ? "" : $"?asOf={asOf:yyyy-MM-dd}"));

    public Task<MtmReportDto> MtmAsync(DateOnly? valuationDate) =>
        GetAsync<MtmReportDto>("api/mtm" + (valuationDate is null ? "" : $"?valuationDate={valuationDate:yyyy-MM-dd}"));

    private async Task<T> GetAsync<T>(string url)
    {
        using var response = await http.GetAsync(url);
        return await ReadAsync<T>(response);
    }

    private async Task<DealDetailDto> SendAsync(HttpMethod method, string url, object body)
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(body, options: Json) };
        using var response = await http.SendAsync(request);
        return await ReadAsync<DealDetailDto>(response);
    }

    internal static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return (await response.Content.ReadFromJsonAsync<T>(Json))!;
        }

        ProblemDto? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<ProblemDto>(Json);
        }
        catch (JsonException)
        {
        }

        throw new ApiException(
            problem?.Detail ?? problem?.Title ?? $"The API returned {(int)response.StatusCode}.",
            problem?.Errors);
    }
}
