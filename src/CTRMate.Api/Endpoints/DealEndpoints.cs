using CTRMate.Application.Deals;
using CTRMate.Application.MasterData;
using CTRMate.Domain.Deals;

namespace CTRMate.Api.Endpoints;

internal static class DealEndpoints
{
    public static IEndpointRouteBuilder MapMasterDataEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").WithTags("Master data");
        api.MapGet("/counterparties", (MasterDataService s, CancellationToken ct) => s.GetCounterpartiesAsync(ct));
        api.MapGet("/commodities", (MasterDataService s, CancellationToken ct) => s.GetCommoditiesAsync(ct));
        api.MapGet("/locations", (MasterDataService s, CancellationToken ct) => s.GetLocationsAsync(ct));
        return app;
    }

    public static IEndpointRouteBuilder MapDealEndpoints(this IEndpointRouteBuilder app)
    {
        var deals = app.MapGroup("/api/deals").WithTags("Deals");

        deals.MapGet("/", async (DealStatus? status, string? commodity, DealService s, CancellationToken ct) =>
            Results.Ok(await s.ListAsync(status, commodity, ct)));

        deals.MapGet("/{id:int}", async (int id, DealService s, CancellationToken ct) =>
            (await s.GetAsync(id, ct)).ToHttp());

        deals.MapPost("/", async (DealInput input, DealService s, CancellationToken ct) =>
            (await s.CreateAsync(input, ct)).ToHttp(d => Results.Created($"/api/deals/{d.Id}", d)));

        deals.MapPut("/{id:int}", async (int id, DealInput input, DealService s, CancellationToken ct) =>
            (await s.EditAsync(id, input, ct)).ToHttp());

        deals.MapPost("/{id:int}/validate", async (int id, TransitionInput? input, DealService s, CancellationToken ct) =>
            (await s.ValidateAsync(id, input?.Note, ct)).ToHttp());

        deals.MapPost("/{id:int}/confirm", async (int id, TransitionInput? input, DealService s, CancellationToken ct) =>
            (await s.ConfirmAsync(id, input?.Note, ct)).ToHttp());

        deals.MapPost("/{id:int}/cancel", async (int id, TransitionInput? input, DealService s, CancellationToken ct) =>
            (await s.CancelAsync(id, input?.Note, ct)).ToHttp());

        return app;
    }
}
