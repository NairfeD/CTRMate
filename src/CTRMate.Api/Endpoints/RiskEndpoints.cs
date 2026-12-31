using CTRMate.Application.Risk;

namespace CTRMate.Api.Endpoints;

internal static class RiskEndpoints
{
    public static IEndpointRouteBuilder MapRiskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/positions", async (DateOnly? asOf, PositionService s, CancellationToken ct) =>
            Results.Ok(await s.GetAsync(asOf, ct)))
            .WithTags("Risk");

        return app;
    }
}
