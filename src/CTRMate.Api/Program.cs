using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CTRMate.Api;
using CTRMate.Api.Endpoints;
using CTRMate.Application;
using CTRMate.Application.Abstractions;
using CTRMate.Application.Curves;
using CTRMate.Application.Deals;
using CTRMate.Application.MasterData;
using CTRMate.Application.Risk;
using CTRMate.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<DealService>();
builder.Services.AddScoped<MasterDataService>();
builder.Services.AddScoped<CurveService>();
builder.Services.AddScoped<PositionService>();
builder.Services.AddScoped<MtmService>();
builder.Services.AddScoped<DemoResetService>();

// Public demo without login: limit each client IP (reads 120/min, writes 20/min).
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var isWrite = !HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && !HttpMethods.IsOptions(ctx.Request.Method);
        return RateLimitPartition.GetFixedWindowLimiter(
            (isWrite ? "w:" : "r:") + ip,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = isWrite ? 20 : 120, Window = TimeSpan.FromMinutes(1) });
    });
});
builder.Services.AddSingleton<ICurrentUser, ConfigCurrentUser>();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();

await app.Services.MigrateAndSeedIfEnabledAsync(app.Configuration);

app.MapGet("/", () => "CTRMate API");
app.MapHealthChecks("/health");
app.MapMasterDataEndpoints();
app.MapDealEndpoints();
app.MapCurveEndpoints();
app.MapRiskEndpoints();

await app.RunAsync();
