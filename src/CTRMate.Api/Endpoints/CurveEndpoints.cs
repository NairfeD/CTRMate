using CTRMate.Application.Curves;

namespace CTRMate.Api.Endpoints;

internal static class CurveEndpoints
{
    private const long MaxUploadBytes = 1024 * 1024;

    public static IEndpointRouteBuilder MapCurveEndpoints(this IEndpointRouteBuilder app)
    {
        var curves = app.MapGroup("/api/curves").WithTags("Curves");

        curves.MapGet("/", async (DateOnly? curveDate, string? commodity, CurveService s, CancellationToken ct) =>
            Results.Ok(await s.ListAsync(curveDate, commodity, ct)));

        curves.MapPost("/upload", async (IFormFile? file, CurveService s, CancellationToken ct) =>
        {
            if (file is null || file.Length == 0)
            {
                return Results.Problem("Attach a CSV file in the form field 'file'.", statusCode: StatusCodes.Status400BadRequest);
            }

            if (file.Length > MaxUploadBytes)
            {
                return Results.Problem("The file is larger than 1 MB.", statusCode: StatusCodes.Status400BadRequest);
            }

            using var reader = new StreamReader(file.OpenReadStream());
            var csv = await reader.ReadToEndAsync(ct);
            return (await s.UploadAsync(csv, ct)).ToHttp();
        })
        .DisableAntiforgery();

        return app;
    }
}
