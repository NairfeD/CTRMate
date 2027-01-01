using CTRMate.Application.Abstractions;
using CTRMate.Infrastructure.Persistence;
using CTRMate.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CTRMate.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Ctrm");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'Ctrm' is missing. Set the ConnectionStrings__Ctrm environment variable or use dotnet user-secrets.");
        }

        services.AddDbContext<CtrmDbContext>(options => options.UseSqlServer(connectionString));
        services.AddHealthChecks().AddDbContextCheck<CtrmDbContext>("database");
        services.AddScoped<IDealRepository, DealRepository>();
        services.AddScoped<IMasterDataRepository, MasterDataRepository>();
        services.AddScoped<ICurveRepository, CurveRepository>();
        services.AddScoped<IMtmRepository, MtmRepository>();
        services.AddScoped<IDemoData, DemoData>();
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}
