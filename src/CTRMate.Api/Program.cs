using System.Text.Json.Serialization;
using CTRMate.Api;
using CTRMate.Api.Endpoints;
using CTRMate.Application.Abstractions;
using CTRMate.Application.Deals;
using CTRMate.Application.MasterData;
using CTRMate.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<DealService>();
builder.Services.AddScoped<MasterDataService>();
builder.Services.AddSingleton<ICurrentUser, ConfigCurrentUser>();
builder.Services.AddProblemDetails();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

await app.Services.MigrateAndSeedIfEnabledAsync(app.Configuration);

app.MapGet("/", () => "CTRMate API");
app.MapHealthChecks("/health");
app.MapMasterDataEndpoints();
app.MapDealEndpoints();

await app.RunAsync();
