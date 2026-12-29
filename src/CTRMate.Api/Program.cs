using CTRMate.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.MapGet("/", () => "CTRMate API");
app.MapHealthChecks("/health");

app.Run();
