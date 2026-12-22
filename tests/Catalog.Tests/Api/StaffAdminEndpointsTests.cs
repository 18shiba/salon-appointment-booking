using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Services;
using Catalog.Application.Staff;
using Catalog.Infrastructure.Persistence.Seed;
using Catalog.Tests.Infrastructure;

namespace Catalog.Tests.Api;

public sealed class StaffAdminEndpointsTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_ValidStaff_Returns201WithLocation_AndNoServices()
    {
        var response = await _client.PostAsJsonAsync("/api/staff", new { displayName = "Sam Rivers", bio = "New stylist." }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<StaffDto>(Ct);
        Assert.NotNull(created);
        Assert.Equal($"/api/staff/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal("Sam Rivers", created.DisplayName);
        Assert.True(created.IsActive);
        Assert.Empty(created.ServiceIds);
    }

    [Fact]
    public async Task Create_WithMissingName_Returns400ValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/staff", new { bio = "No name." }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Update_ExistingStaff_Returns200WithNewValues()
    {
        var staff = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"/api/staff/{staff.Id}", new { displayName = "Sam Rivers-Lee", bio = (string?)null }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<StaffDto>(Ct);
        Assert.Equal("Sam Rivers-Lee", updated!.DisplayName);
        Assert.Null(updated.Bio);
    }

    [Fact]
    public async Task Update_UnknownStaff_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"/api/staff/{Guid.NewGuid()}", new { displayName = "Nobody" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AssignServices_ReplacesTheSet_AndFilterReflectsIt()
    {
        var staff = await CreateAsync();
        Guid[] first = [CatalogSeedData.ServiceIds.Manicure, CatalogSeedData.ServiceIds.Facial];
        Guid[] second = [CatalogSeedData.ServiceIds.BeardTrim];

        await AssignAsync(staff.Id, first);
        var response = await AssignAsync(staff.Id, second);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<StaffDto>(Ct);
        Assert.Equal(second, updated!.ServiceIds);

        var beardTrimmers = await _client.GetFromJsonAsync<List<StaffDto>>($"/api/staff?serviceId={CatalogSeedData.ServiceIds.BeardTrim}", Ct);
        Assert.Contains(beardTrimmers!, s => s.Id == staff.Id);
    }

    [Fact]
    public async Task AssignServices_WithUnknownServiceId_Returns422()
    {
        var staff = await CreateAsync();

        var response = await AssignAsync(staff.Id, [CatalogSeedData.ServiceIds.Manicure, Guid.NewGuid()]);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task AssignServices_WithInactiveService_Returns422()
    {
        var staff = await CreateAsync();
        var inactive = await CreateInactiveServiceAsync();

        var response = await AssignAsync(staff.Id, [inactive.Id]);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task AssignServices_UnknownStaff_Returns404()
    {
        var response = await AssignAsync(Guid.NewGuid(), [CatalogSeedData.ServiceIds.Manicure]);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeactivatingAService_HidesItFromStaffServiceIds()
    {
        var staff = await CreateAsync();
        var service = await CreateServiceAsync();
        await AssignAsync(staff.Id, [service.Id, CatalogSeedData.ServiceIds.Facial]);

        await _client.PostAsync($"/api/services/{service.Id}/deactivate", null, Ct);

        var read = await _client.GetFromJsonAsync<StaffDto>($"/api/staff/{staff.Id}", Ct);
        Assert.Equal([CatalogSeedData.ServiceIds.Facial], read!.ServiceIds);
    }

    [Fact]
    public async Task Deactivate_Returns204_AndHidesStaffFromDefaultList()
    {
        var staff = await CreateAsync();

        var response = await _client.PostAsync($"/api/staff/{staff.Id}/deactivate", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var active = await _client.GetFromJsonAsync<List<StaffDto>>("/api/staff", Ct);
        Assert.DoesNotContain(active!, s => s.Id == staff.Id);
        var all = await _client.GetFromJsonAsync<List<StaffDto>>("/api/staff?activeOnly=false", Ct);
        Assert.Contains(all!, s => s.Id == staff.Id && !s.IsActive);
    }

    [Fact]
    public async Task Deactivate_UnknownStaff_Returns404()
    {
        var response = await _client.PostAsync($"/api/staff/{Guid.NewGuid()}/deactivate", null, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<StaffDto> CreateAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/staff", new { displayName = "Sam Rivers", bio = "Test stylist." }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<StaffDto>(Ct))!;
    }

    private async Task<ServiceDto> CreateServiceAsync()
    {
        var body = new { name = $"Treatment {Guid.NewGuid():N}", durationMinutes = 30, price = 100m };
        var response = await _client.PostAsJsonAsync("/api/services", body, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ServiceDto>(Ct))!;
    }

    private async Task<ServiceDto> CreateInactiveServiceAsync()
    {
        var service = await CreateServiceAsync();
        (await _client.PostAsync($"/api/services/{service.Id}/deactivate", null, Ct)).EnsureSuccessStatusCode();
        return service;
    }

    private Task<HttpResponseMessage> AssignAsync(Guid staffId, Guid[] serviceIds) =>
        _client.PutAsJsonAsync($"/api/staff/{staffId}/services", new { serviceIds }, Ct);
}
