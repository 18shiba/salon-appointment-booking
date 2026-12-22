using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Services;
using Catalog.Domain.Services;
using Catalog.Infrastructure.Persistence.Seed;
using Catalog.Tests.Infrastructure;

namespace Catalog.Tests.Api;

public sealed class ServiceEndpointsTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetServices_ReturnsActiveSeedServicesOrderedByName()
    {
        var services = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services", Ct);

        Assert.NotNull(services);
        Assert.Equal(
            ["Beard Trim", "Blow Dry", "Facial", "Full Colour", "Highlights", "Manicure", "Men's Cut", "Women's Cut & Finish"],
            services.Select(s => s.Name));
        Assert.All(services, s => Assert.True(s.IsActive));

        var colour = Assert.Single(services, s => s.Id == CatalogSeedData.ServiceIds.FullColour);
        Assert.Equal(120, colour.DurationMinutes);
        Assert.Equal(3500m, colour.Price);
    }

    [Fact]
    public async Task GetServices_ExcludesInactiveByDefault_IncludesThemWhenActiveOnlyIsFalse()
    {
        var retired = SalonService.Create(Guid.NewGuid(), "Retired Treatment", null, 30, 100m);
        retired.Deactivate();
        await factory.AddAsync(retired);

        var activeOnly = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services", Ct);
        var all = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services?activeOnly=false", Ct);

        Assert.DoesNotContain(activeOnly!, s => s.Id == retired.Id);
        var found = Assert.Single(all!, s => s.Id == retired.Id);
        Assert.False(found.IsActive);
    }

    [Fact]
    public async Task GetService_WithSeedId_ReturnsService()
    {
        var service = await _client.GetFromJsonAsync<ServiceDto>($"/api/services/{CatalogSeedData.ServiceIds.MensCut}", Ct);

        Assert.NotNull(service);
        Assert.Equal("Men's Cut", service.Name);
        Assert.Equal(30, service.DurationMinutes);
        Assert.Equal(500m, service.Price);
    }

    [Fact]
    public async Task GetService_WithUnknownId_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"/api/services/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
