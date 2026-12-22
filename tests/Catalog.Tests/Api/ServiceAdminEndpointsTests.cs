using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Services;
using Catalog.Infrastructure.Persistence.Seed;
using Catalog.Tests.Infrastructure;

namespace Catalog.Tests.Api;

public sealed class ServiceAdminEndpointsTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object NewServiceBody(string? name = null, int duration = 60, decimal price = 750m) =>
        new { name = name ?? $"Treatment {Guid.NewGuid():N}", description = "Test treatment", durationMinutes = duration, price };

    [Fact]
    public async Task Create_ValidService_Returns201WithLocation_AndCanBeRead()
    {
        var response = await _client.PostAsJsonAsync("/api/services", NewServiceBody(duration: 90, price: 1999.50m), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ServiceDto>(Ct);
        Assert.NotNull(created);
        Assert.Equal($"/api/services/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.True(created.IsActive);
        Assert.Equal(90, created.DurationMinutes);
        Assert.Equal(1999.50m, created.Price);

        var read = await _client.GetFromJsonAsync<ServiceDto>($"/api/services/{created.Id}", Ct);
        Assert.Equal(created, read);
    }

    [Fact]
    public async Task Create_WithBlankName_Returns400ValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/services", NewServiceBody(name: "   "), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_WithDurationNotMultipleOf30_Returns422()
    {
        var response = await _client.PostAsJsonAsync("/api/services", NewServiceBody(duration: 45), Ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Create_WithExistingName_IgnoringCase_Returns409()
    {
        var response = await _client.PostAsJsonAsync("/api/services", NewServiceBody(name: "facial"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Update_ExistingService_Returns200WithNewValues()
    {
        var created = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"/api/services/{created.Id}", NewServiceBody(name: created.Name + " Deluxe", duration: 120, price: 2500m), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ServiceDto>(Ct);
        Assert.NotNull(updated);
        Assert.Equal(created.Name + " Deluxe", updated.Name);
        Assert.Equal(120, updated.DurationMinutes);
        Assert.Equal(2500m, updated.Price);
    }

    [Fact]
    public async Task Update_KeepingItsOwnName_IsNotAConflict()
    {
        var created = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"/api/services/{created.Id}", NewServiceBody(name: created.Name, price: 10m), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_ToAnotherServicesName_Returns409()
    {
        var created = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"/api/services/{created.Id}", NewServiceBody(name: "Manicure"), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Update_UnknownService_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"/api/services/{Guid.NewGuid()}", NewServiceBody(), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Deactivate_Returns204_IsIdempotent_AndHidesServiceFromDefaultList()
    {
        var created = await CreateAsync();

        var first = await _client.PostAsync($"/api/services/{created.Id}/deactivate", null, Ct);
        var second = await _client.PostAsync($"/api/services/{created.Id}/deactivate", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        var active = await _client.GetFromJsonAsync<List<ServiceDto>>("/api/services", Ct);
        Assert.DoesNotContain(active!, s => s.Id == created.Id);
    }

    [Fact]
    public async Task Deactivate_UnknownService_Returns404()
    {
        var response = await _client.PostAsync($"/api/services/{Guid.NewGuid()}/deactivate", null, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SeedServicesAreUntouched_ByThisClassesWrites()
    {
        var colour = await _client.GetFromJsonAsync<ServiceDto>($"/api/services/{CatalogSeedData.ServiceIds.FullColour}", Ct);

        Assert.NotNull(colour);
        Assert.True(colour.IsActive);
    }

    private async Task<ServiceDto> CreateAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/services", NewServiceBody(), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ServiceDto>(Ct))!;
    }
}
