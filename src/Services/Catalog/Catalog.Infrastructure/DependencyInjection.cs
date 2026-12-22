using Catalog.Application.Abstractions;
using Catalog.Infrastructure.Commands;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "CatalogDb";
    public const string ReadyTag = "ready";

    public static IServiceCollection AddCatalogInfrastructure(this IServiceCollection services)
    {
        // The connection string is read when the DbContext is first resolved, not at startup,
        // so endpoints that don't touch the database (e.g. /health) work without one.
        services.AddDbContext<CatalogDbContext>((provider, options) =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName);
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    $"Connection string '{ConnectionStringName}' is not configured. " +
                    "Set it with 'dotnet user-secrets' (see README).");
            }

            options.UseSqlServer(connectionString);
        });

        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<ICatalogCommands, CatalogCommands>();

        services.AddHealthChecks()
            .AddDbContextCheck<CatalogDbContext>("catalog-db", tags: [ReadyTag]);

        return services;
    }
}
