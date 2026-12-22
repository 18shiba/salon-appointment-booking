using Booking.Application.Abstractions;
using Booking.Infrastructure;
using Booking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Booking.Tests.Infrastructure;

/// <summary>
/// Runs the Booking API against a throwaway SQL Server container (Testcontainers, random host port).
/// The migrations, including the working-hours seed, are applied once per test class.
/// Requires Docker to be running.
/// </summary>
public sealed class BookingApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private string ConnectionString =>
        new SqlConnectionStringBuilder(_database.GetConnectionString()) { InitialCatalog = "Salon_Booking_Tests" }.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync(TestContext.Current.CancellationToken);

        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>Replaces the HTTP Catalog client; configure it per test.</summary>
    public FakeCatalogClient Catalog { get; } = new();

    /// <summary>"Now" for the API. Defaults to 2027-01-01 00:00 UTC so 2027 test dates are in the future.</summary>
    public FixedTimeProvider Clock { get; } = new(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", ConnectionString);
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ICatalogClient>(Catalog);
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
