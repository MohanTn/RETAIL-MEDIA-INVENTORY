using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace RetailMedia.AvailabilityEngine.EntityFramework;

public enum DbProvider { PostgreSQL, SqlServer, SQLite }

public static class AvailabilityEngineEfExtensions
{
    private static readonly HashSet<string> AllowedProviders = new(StringComparer.OrdinalIgnoreCase)
        { "postgresql", "sqlserver", "sqlite" };

    public static IServiceCollection AddAvailabilityEngineEf(this IServiceCollection services, string connectionString, string providerName)
    {
        if (!AllowedProviders.Contains(providerName))
            throw new ArgumentException($"Invalid DB_PROVIDER '{providerName}'. Must be one of: {string.Join(", ", AllowedProviders)}");

        var provider = providerName.ToLowerInvariant() switch
        {
            "postgresql" => DbProvider.PostgreSQL,
            "sqlserver" => DbProvider.SqlServer,
            "sqlite" => DbProvider.SQLite,
            _ => throw new ArgumentException($"Unknown provider: {providerName}")
        };

        services.AddDbContext<AvailabilityDbContext>((sp, options) =>
            ConfigureProvider(options, provider, connectionString));

        return services;
    }

    public static DbContextOptionsBuilder ConfigureProvider(DbContextOptionsBuilder options, DbProvider provider, string connectionString)
    {
        return provider switch
        {
            DbProvider.PostgreSQL => options.UseNpgsql(connectionString, o => o.EnableRetryOnFailure(3)),
            DbProvider.SqlServer => options.UseSqlServer(connectionString, o => o.EnableRetryOnFailure(3)),
            DbProvider.SQLite => options.UseSqlite(connectionString),
            _ => throw new ArgumentException($"Unsupported provider: {provider}")
        };
    }
}
