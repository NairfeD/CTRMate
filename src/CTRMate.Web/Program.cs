using CTRMate.Web;
using CTRMate.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBase = builder.Configuration["ApiBaseUrl"];
if (string.IsNullOrWhiteSpace(apiBase))
{
    apiBase = builder.HostEnvironment.BaseAddress;
}

builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(apiBase.TrimEnd('/') + "/") });
builder.Services.AddScoped<CtrmApi>();
builder.Services.AddMudServices();

await builder.Build().RunAsync();
