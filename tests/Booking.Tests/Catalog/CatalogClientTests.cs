using System.Net;
using Booking.Application.Abstractions;
using Booking.Application.Common;
using Booking.Application.Options;
using Booking.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;

namespace Booking.Tests.Catalog;

/// <summary>
/// Unit tests for the typed Catalog client, built from DI with the real resilience handler
/// and a stubbed primary handler. Retry delays are set to zero so the tests stay fast.
/// </summary>
public sealed class CatalogClientTests
{
    private const string BaseUrl = "http://catalog.test";
    private static readonly Guid ServiceId = new("a1000000-0000-4000-8000-000000000004");
    private static readonly Guid StaffId = new("b1000000-0000-4000-8000-000000000001");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ICatalogClient CreateClient(StubHttpMessageHandler stub)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions<CatalogClientOptions>().Configure(o => o.BaseUrl = BaseUrl);

        var builder = services.AddCatalogClient();
        builder.ConfigurePrimaryHttpMessageHandler(() => stub);
        services.Configure<HttpStandardResilienceOptions>($"{builder.Name}-standard", o => o.Retry.Delay = TimeSpan.Zero);

        return services.BuildServiceProvider().GetRequiredService<ICatalogClient>();
    }

    private const string ServiceJson =
        """{"id":"a1000000-0000-4000-8000-000000000004","name":"Full Colour","description":"x","durationMinutes":120,"price":4500.00,"isActive":true}""";

    private const string StaffJson =
        """{"id":"b1000000-0000-4000-8000-000000000001","displayName":"Avery Lane","bio":null,"isActive":true,"serviceIds":["a1000000-0000-4000-8000-000000000004"]}""";

    [Fact]
    public async Task GetService_200_MapsTheFieldsBookingNeeds()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.OK, ServiceJson);

        var service = await CreateClient(stub).GetServiceAsync(ServiceId, Ct);

        Assert.NotNull(service);
        Assert.Equal(ServiceId, service.Id);
        Assert.Equal("Full Colour", service.Name);
        Assert.Equal(120, service.DurationMinutes);
        Assert.Equal(4500.00m, service.Price);
        Assert.True(service.IsActive);
        Assert.Equal($"{BaseUrl}/api/services/{ServiceId}", stub.Requests.Single().ToString());
    }

    [Fact]
    public async Task GetStaff_200_IncludesServiceIds()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.OK, StaffJson);

        var staff = await CreateClient(stub).GetStaffAsync(StaffId, Ct);

        Assert.NotNull(staff);
        Assert.Equal("Avery Lane", staff.DisplayName);
        Assert.Equal([ServiceId], staff.ServiceIds);
        Assert.Equal($"{BaseUrl}/api/staff/{StaffId}", stub.Requests.Single().ToString());
    }

    [Fact]
    public async Task GetStaffForService_SendsServiceIdAndActiveOnly()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.OK, $"[{StaffJson}]");

        var staff = await CreateClient(stub).GetStaffForServiceAsync(ServiceId, Ct);

        Assert.Single(staff);
        Assert.Equal($"?serviceId={ServiceId}&activeOnly=true", stub.Requests.Single().Query);
    }

    [Fact]
    public async Task GetService_404_ReturnsNull_WithoutRetrying()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.NotFound);

        var service = await CreateClient(stub).GetServiceAsync(ServiceId, Ct);

        Assert.Null(service);
        Assert.Single(stub.Requests);
    }

    [Fact]
    public async Task GetStaff_404_ReturnsNull()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.NotFound);

        Assert.Null(await CreateClient(stub).GetStaffAsync(StaffId, Ct));
    }

    [Fact]
    public async Task Transient503_ThenSuccess_IsRetried()
    {
        var stub = new StubHttpMessageHandler()
            .Respond(HttpStatusCode.ServiceUnavailable)
            .Respond(HttpStatusCode.OK, ServiceJson);

        var service = await CreateClient(stub).GetServiceAsync(ServiceId, Ct);

        Assert.NotNull(service);
        Assert.Equal(2, stub.Requests.Count);
    }

    [Fact]
    public async Task Persistent503_ThrowsCatalogUnavailable_AfterThreeAttempts()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.ServiceUnavailable);

        await Assert.ThrowsAsync<CatalogUnavailableException>(() => CreateClient(stub).GetServiceAsync(ServiceId, Ct));

        Assert.Equal(3, stub.Requests.Count); // first try + 2 retries
    }

    [Fact]
    public async Task ConnectionFailure_ThrowsCatalogUnavailable()
    {
        var stub = new StubHttpMessageHandler().Throw(new HttpRequestException("Connection refused"));

        var exception = await Assert.ThrowsAsync<CatalogUnavailableException>(() => CreateClient(stub).GetStaffAsync(StaffId, Ct));

        Assert.IsType<HttpRequestException>(exception.InnerException);
        Assert.Equal(3, stub.Requests.Count);
    }

    [Fact]
    public async Task Unexpected400_ThrowsCatalogUnavailable_WithoutRetrying()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.BadRequest);

        await Assert.ThrowsAsync<CatalogUnavailableException>(() => CreateClient(stub).GetServiceAsync(ServiceId, Ct));

        Assert.Single(stub.Requests);
    }

    [Fact]
    public async Task StaffList404_IsNotTreatedAsEmpty_ButAsUnavailable()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.NotFound);

        await Assert.ThrowsAsync<CatalogUnavailableException>(() => CreateClient(stub).GetStaffForServiceAsync(ServiceId, Ct));
    }

    [Fact]
    public async Task UnreadableBody_ThrowsCatalogUnavailable()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.OK, "<html>not json</html>");

        await Assert.ThrowsAsync<CatalogUnavailableException>(() => CreateClient(stub).GetServiceAsync(ServiceId, Ct));
    }

    [Fact]
    public async Task CallerCancellation_IsPassedThrough_NotMappedTo503()
    {
        var stub = new StubHttpMessageHandler().Respond(HttpStatusCode.OK, ServiceJson);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CreateClient(stub).GetServiceAsync(ServiceId, cancelled.Token));
    }
}
