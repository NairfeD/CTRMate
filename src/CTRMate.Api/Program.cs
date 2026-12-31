using CTRMate.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

await app.Services.MigrateAndSeedIfEnabledAsync(app.Configuration);

app.MapGet("/", () => "CTRMate API");
app.MapHealthChecks("/health");

await app.RunAsync();
