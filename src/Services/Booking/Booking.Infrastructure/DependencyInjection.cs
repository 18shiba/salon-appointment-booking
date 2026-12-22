using Booking.Application.Abstractions;
using Booking.Application.Options;
using Booking.Infrastructure.Catalog;
using Booking.Infrastructure.Commands;
using Booking.Infrastructure.Persistence;
using Booking.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Booking.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "BookingDb";
    public const string ReadyTag = "ready";

    public static IServiceCollection AddBookingInfrastructure(this IServiceCollection services)
    {
        // The connection string is read when the DbContext is first resolved, not at startup,
        // so endpoints that don't touch the database (e.g. /health) work without one.
        services.AddDbContext<BookingDbContext>((provider, options) =>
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

        services.AddScoped<IScheduleQueries, ScheduleQueries>();
        services.AddScoped<IScheduleCommands, ScheduleCommands>();
        services.AddScoped<IAvailabilityScheduleQueries, AvailabilityScheduleQueries>();
        services.AddScoped<IAppointmentStore, AppointmentStore>();

        services.AddHealthChecks()
            .AddDbContextCheck<BookingDbContext>("booking-db", tags: [ReadyTag]);

        services.AddCatalogClient();

        return services;
    }

    /// <summary>
    /// Registers the typed Catalog client with the standard resilience handler (retry, timeouts,
    /// circuit breaker), tuned for a customer waiting on the answer. Needs <see cref="CatalogClientOptions"/>.
    /// </summary>
    public static IHttpClientBuilder AddCatalogClient(this IServiceCollection services)
    {
        var builder = services.AddHttpClient<ICatalogClient, CatalogClient>((provider, client) =>
        {
            var baseUrl = provider.GetRequiredService<IOptions<CatalogClientOptions>>().Value.BaseUrl;
            client.BaseAddress = new Uri(baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/");
        });

        builder.AddStandardResilienceHandler(options =>
        {
            options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
            options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
            options.Retry.MaxRetryAttempts = 2;
        });

        return builder;
    }
}
