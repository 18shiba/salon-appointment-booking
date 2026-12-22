using System.Net;
using System.Net.Http.Json;
using Booking.Application.Availability;
using Booking.Application.Catalog;
using Booking.Tests.Infrastructure;

namespace Booking.Tests.Api;

/// <summary>
/// Uses the migration's seeded working hours (10:00–19:00 IST; Avery off Sunday, Rowan Monday,
/// Nila Tuesday, Kai Wednesday) with a fake Catalog and a fixed clock (2027-01-01 00:00 UTC).
/// </summary>
public sealed class AvailabilityEndpointsTests : IClassFixture<BookingApiFactory>
{
    private static readonly Guid Avery = new("b1000000-0000-4000-8000-000000000001");
    private static readonly Guid Rowan = new("b1000000-0000-4000-8000-000000000002");
    private static readonly Guid Nila = new("b1000000-0000-4000-8000-000000000003");
    private static readonly Guid Kai = new("b1000000-0000-4000-8000-000000000004");

    private static readonly Guid Haircut = Guid.NewGuid();      // 30 minutes
    private static readonly Guid Colour = Guid.NewGuid();       // 60 minutes
    private static readonly Guid Retired = Guid.NewGuid();      // inactive

    private static readonly DateTimeOffset DefaultNow = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly BookingApiFactory _factory;
    private readonly HttpClient _client;

    public AvailabilityEndpointsTests(BookingApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        var catalog = factory.Catalog;
        catalog.Reset();
        factory.Clock.UtcNow = DefaultNow;

        catalog.Add(new CatalogService(Haircut, "Haircut", 30, 500m, IsActive: true));
        catalog.Add(new CatalogService(Colour, "Colour", 60, 2000m, IsActive: true));
        catalog.Add(new CatalogService(Retired, "Retired", 30, 100m, IsActive: false));
        catalog.Add(new CatalogStaff(Avery, "Avery Lane", IsActive: true, [Haircut, Colour]));
        catalog.Add(new CatalogStaff(Rowan, "Rowan Hale", IsActive: true, [Haircut]));
        catalog.Add(new CatalogStaff(Nila, "Nila Ferris", IsActive: true, [Colour]));
        catalog.Add(new CatalogStaff(Kai, "Kai Monroe", IsActive: false, [Haircut]));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Url(Guid serviceId, string date, Guid? staffId = null) =>
        $"/api/availability?serviceId={serviceId}&date={date}" + (staffId is { } id ? $"&staffId={id}" : string.Empty);

    private static DateTimeOffset Utc(int day, int hour, int minute) => new(2027, 1, day, hour, minute, 0, TimeSpan.Zero);

    private async Task<List<AvailableSlotDto>> GetSlotsAsync(string url)
    {
        var response = await _client.GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<List<AvailableSlotDto>>(Ct))!;
    }

    private async Task AssertProblemAsync(string url, HttpStatusCode expected)
    {
        var response = await _client.GetAsync(url, Ct);
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task OneStaff_NormalDay_Returns18SlotsFrom1000Ist()
    {
        // 2027-01-05 is a Tuesday.
        var slots = await GetSlotsAsync(Url(Haircut, "2027-01-05", Avery));

        Assert.Equal(18, slots.Count);
        Assert.Equal(Utc(5, 4, 30), slots[0].StartUtc);  // 10:00 IST
        Assert.Equal(Utc(5, 13, 0), slots[^1].StartUtc); // 18:30 IST
        Assert.All(slots, slot => Assert.Equal(Avery, slot.StaffId));
    }

    [Fact]
    public async Task LongerService_LastStartFitsBeforeClosing()
    {
        var slots = await GetSlotsAsync(Url(Colour, "2027-01-05", Avery));

        Assert.Equal(17, slots.Count);
        Assert.Equal(Utc(5, 12, 30), slots[^1].StartUtc); // 18:00 IST
    }

    [Fact]
    public async Task AnyStaff_ReturnsEveryActiveQualifiedStaffMember_Sorted()
    {
        var slots = await GetSlotsAsync(Url(Haircut, "2027-01-05"));

        // Avery and Rowan perform Haircut; Kai is inactive and Nila doesn't perform it.
        Assert.Equal(36, slots.Count);
        Assert.Equal([Avery, Rowan], slots.Select(s => s.StaffId).Distinct().Order().ToList());
        Assert.Equal(slots.OrderBy(s => s.StartUtc).ThenBy(s => s.StaffId).ToList(), slots);
        Assert.Equal(Utc(5, 4, 30), slots[0].StartUtc);
        Assert.Equal(Utc(5, 4, 30), slots[1].StartUtc);
    }

    [Fact]
    public async Task StaffDayOff_ReturnsEmpty()
    {
        // 2027-01-04 is a Monday, Rowan's day off.
        var slots = await GetSlotsAsync(Url(Haircut, "2027-01-04", Rowan));

        Assert.Empty(slots);
    }

    [Fact]
    public async Task TimeOff_RemovesThoseSlots()
    {
        // 2027-01-06 (Wednesday), 12:00–13:00 IST = 06:30–07:30 UTC.
        var timeOff = await _client.PostAsJsonAsync(
            $"/api/staff/{Avery}/time-off",
            new { startUtc = "2027-01-06T06:30:00Z", endUtc = "2027-01-06T07:30:00Z", reason = "Lunch" },
            Ct);
        timeOff.EnsureSuccessStatusCode();

        var slots = await GetSlotsAsync(Url(Haircut, "2027-01-06", Avery));

        Assert.Equal(16, slots.Count);
        Assert.DoesNotContain(slots, s => s.StartUtc == Utc(6, 6, 30) || s.StartUtc == Utc(6, 7, 0));
        Assert.Contains(slots, s => s.StartUtc == Utc(6, 6, 0));
        Assert.Contains(slots, s => s.StartUtc == Utc(6, 7, 30));
    }

    [Fact]
    public async Task PastDate_ReturnsEmpty()
    {
        _factory.Clock.UtcNow = new DateTimeOffset(2027, 1, 10, 0, 0, 0, TimeSpan.Zero);

        var slots = await GetSlotsAsync(Url(Haircut, "2027-01-05", Avery));

        Assert.Empty(slots);
    }

    [Fact]
    public async Task DateBeyondHorizon_ReturnsEmpty()
    {
        // Now + 60 days = 2027-03-02 00:00 UTC.
        var slots = await GetSlotsAsync(Url(Haircut, "2027-03-15", Avery));

        Assert.Empty(slots);
    }

    [Fact]
    public async Task UnknownService_Returns404() =>
        await AssertProblemAsync(Url(Guid.NewGuid(), "2027-01-05"), HttpStatusCode.NotFound);

    [Fact]
    public async Task InactiveService_Returns422() =>
        await AssertProblemAsync(Url(Retired, "2027-01-05"), HttpStatusCode.UnprocessableEntity);

    [Fact]
    public async Task UnknownStaff_Returns404() =>
        await AssertProblemAsync(Url(Haircut, "2027-01-05", Guid.NewGuid()), HttpStatusCode.NotFound);

    [Fact]
    public async Task InactiveStaff_Returns422() =>
        await AssertProblemAsync(Url(Haircut, "2027-01-05", Kai), HttpStatusCode.UnprocessableEntity);

    [Fact]
    public async Task StaffWhoDoesNotPerformTheService_Returns422() =>
        await AssertProblemAsync(Url(Haircut, "2027-01-05", Nila), HttpStatusCode.UnprocessableEntity);

    [Theory]
    [InlineData("/api/availability?date=2027-01-05")]
    [InlineData("/api/availability?serviceId=a1000000-0000-4000-8000-000000000002")]
    [InlineData("/api/availability?serviceId=a1000000-0000-4000-8000-000000000002&date=2027-13-01")]
    [InlineData("/api/availability?serviceId=not-a-guid&date=2027-01-05")]
    public async Task MissingOrMalformedQuery_Returns400(string url) =>
        await AssertProblemAsync(url, HttpStatusCode.BadRequest);

    [Fact]
    public async Task CatalogUnavailable_Returns503()
    {
        _factory.Catalog.IsUnavailable = true;

        await AssertProblemAsync(Url(Haircut, "2027-01-05", Avery), HttpStatusCode.ServiceUnavailable);
    }
}
