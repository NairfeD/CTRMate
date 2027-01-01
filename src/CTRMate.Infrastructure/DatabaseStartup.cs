using CTRMate.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CTRMate.Infrastructure;

public static class DatabaseStartup
{
    /// <summary>
    /// Applies migrations and seeds demo data when <c>Database:MigrateAndSeedOnStartup</c> is true.
    /// </summary>
    public static async Task MigrateAndSeedIfEnabledAsync(this IServiceProvider services, IConfiguration configuration)
    {
        if (!bool.TryParse(configuration["Database:MigrateAndSeedOnStartup"], out var enabled) || !enabled)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CtrmDbContext>();
        await db.Database.MigrateAsync();
        await DemoSeeder.SeedAsync(db, DateOnly.FromDateTime(DateTime.UtcNow));
    }
}
