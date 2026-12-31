using CTRMate.Application;
using CTRMate.Application.Abstractions;
using CTRMate.Application.Risk;

namespace CTRMate.Api.Endpoints;

internal static class RiskEndpoints
{
    public static IEndpointRouteBuilder MapRiskEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/positions", async (DateOnly? asOf, PositionService s, CancellationToken ct) =>
            Results.Ok(await s.GetAsync(asOf, ct)))
            .WithTags("Risk");

        var mtm = app.MapGroup("/api/mtm").WithTags("Risk");

        mtm.MapPost("/run", async (DateOnly? valuationDate, HttpRequest request, IConfiguration config, MtmService s, IClock clock, CancellationToken ct) =>
        {
            if (!JobKey.IsValid(request, config))
            {
                return Results.Problem($"A valid {JobKey.Header} header is required.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var date = valuationDate ?? DateOnly.FromDateTime(clock.UtcNow.UtcDateTime);
            return Results.Ok(await s.RunAsync(date, ct));
        });

        app.MapPost("/api/admin/reset-demo", async (HttpRequest request, IConfiguration config, DemoResetService s, CancellationToken ct) =>
            JobKey.IsValid(request, config)
                ? Results.Ok(await s.ResetAsync(ct))
                : Results.Problem($"A valid {JobKey.Header} header is required.", statusCode: StatusCodes.Status401Unauthorized))
            .WithTags("Admin");

        mtm.MapGet("/", async (DateOnly? valuationDate, MtmService s, CancellationToken ct) =>
            Results.Ok(await s.GetAsync(valuationDate, ct)));

        return app;
    }
}
