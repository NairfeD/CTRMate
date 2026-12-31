using System.Text.Json.Serialization;
using CTRMate.Api;
using CTRMate.Api.Endpoints;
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

await app.Services.MigrateAndSeedIfEnabledAsync(app.Configuration);

app.MapGet("/", () => "CTRMate API");
app.MapHealthChecks("/health");
app.MapMasterDataEndpoints();
app.MapDealEndpoints();
app.MapCurveEndpoints();
app.MapRiskEndpoints();

await app.RunAsync();
