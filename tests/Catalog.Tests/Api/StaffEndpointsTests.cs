using System.Net;
using System.Net.Http.Json;
using Catalog.Application.Staff;
using Catalog.Infrastructure.Persistence.Seed;
using Catalog.Tests.Infrastructure;

namespace Catalog.Tests.Api;

public sealed class StaffEndpointsTests(CatalogApiFactory factory) : IClassFixture<CatalogApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetStaff_ReturnsSeedStaffOrderedByName_WithServiceIds()
    {
        var staff = await _client.GetFromJsonAsync<List<StaffDto>>("/api/staff", Ct);

        Assert.NotNull(staff);
        Assert.Equal(["Avery Lane", "Kai Monroe", "Nila Ferris", "Rowan Hale"], staff.Select(s => s.DisplayName));

        var rowan = Assert.Single(staff, s => s.Id == CatalogSeedData.StaffIds.RowanHale);
        Assert.Equivalent(
            new[] { CatalogSeedData.ServiceIds.MensCut, CatalogSeedData.ServiceIds.BeardTrim, CatalogSeedData.ServiceIds.WomensCutAndFinish },
            rowan.ServiceIds,
            strict: true);
    }

    [Fact]
    public async Task GetStaff_FilteredByService_ReturnsOnlyStaffWhoPerformIt()
    {
        var staff = await _client.GetFromJsonAsync<List<StaffDto>>(
            $"/api/staff?serviceId={CatalogSeedData.ServiceIds.FullColour}", Ct);

        Assert.NotNull(staff);
        Assert.Equal(["Avery Lane", "Kai Monroe"], staff.Select(s => s.DisplayName));
    }

    [Fact]
    public async Task GetStaff_FilteredByUnknownService_ReturnsEmptyList()
    {
        var staff = await _client.GetFromJsonAsync<List<StaffDto>>($"/api/staff?serviceId={Guid.NewGuid()}", Ct);

        Assert.NotNull(staff);
        Assert.Empty(staff);
    }

    [Fact]
    public async Task GetStaff_WithMalformedServiceId_Returns400ProblemDetails()
    {
        var response = await _client.GetAsync("/api/staff?serviceId=abc", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetStaffMember_WithSeedId_ReturnsStaffWithServiceIds()
    {
        var avery = await _client.GetFromJsonAsync<StaffDto>($"/api/staff/{CatalogSeedData.StaffIds.AveryLane}", Ct);

        Assert.NotNull(avery);
        Assert.Equal("Avery Lane", avery.DisplayName);
        Assert.Equal(4, avery.ServiceIds.Count);
        Assert.Contains(CatalogSeedData.ServiceIds.Highlights, avery.ServiceIds);
    }

    [Fact]
    public async Task GetStaffMember_WithUnknownId_Returns404ProblemDetails()
    {
        var response = await _client.GetAsync($"/api/staff/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
