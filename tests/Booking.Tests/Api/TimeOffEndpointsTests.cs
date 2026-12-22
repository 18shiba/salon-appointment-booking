using System.Net;
using System.Net.Http.Json;
using Booking.Application.Schedules;
using Booking.Tests.Infrastructure;

namespace Booking.Tests.Api;

public sealed class TimeOffEndpointsTests(BookingApiFactory factory) : IClassFixture<BookingApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Url(Guid staffId) => $"/api/staff/{staffId}/time-off";

    // 2027-01-05 in UTC. On the IST grid: 04:30Z = 10:00 IST.
    private static string Utc(int hour, int minute) => $"2027-01-05T{hour:D2}:{minute:D2}:00Z";

    private static object Body(string start, string end, string? reason = "Training") =>
        new { startUtc = start, endUtc = end, reason };

    [Fact]
    public async Task Post_Valid_Returns201WithLocation_AndAppearsInList()
    {
        var staffId = Guid.NewGuid();

        var response = await _client.PostAsJsonAsync(Url(staffId), Body(Utc(4, 30), Utc(8, 30)), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TimeOffDto>(Ct);
        Assert.NotNull(created);
        Assert.Equal($"{Url(staffId)}/{created.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(DateTimeOffset.Parse(Utc(4, 30)), created.StartUtc);
        Assert.Equal("Training", created.Reason);

        var list = await _client.GetFromJsonAsync<List<TimeOffDto>>(Url(staffId), Ct);
        Assert.Equal([created], list);
    }

    [Fact]
    public async Task Post_WithLocalOffset_IsStoredAsUtc()
    {
        var staffId = Guid.NewGuid();

        var response = await _client.PostAsJsonAsync(Url(staffId), Body("2027-01-05T10:00:00+05:30", "2027-01-05T11:00:00+05:30"), Ct);

        var created = await response.Content.ReadFromJsonAsync<TimeOffDto>(Ct);
        Assert.Equal(new DateTimeOffset(2027, 1, 5, 4, 30, 0, TimeSpan.Zero), created!.StartUtc);
        Assert.Equal(TimeSpan.Zero, created.StartUtc.Offset);
    }

    [Fact]
    public async Task Post_Overlapping_Returns422_ButBackToBackIsAllowed()
    {
        var staffId = Guid.NewGuid();
        (await _client.PostAsJsonAsync(Url(staffId), Body(Utc(4, 30), Utc(8, 30)), Ct)).EnsureSuccessStatusCode();

        var overlapping = await _client.PostAsJsonAsync(Url(staffId), Body(Utc(8, 0), Utc(9, 30)), Ct);
        var backToBack = await _client.PostAsJsonAsync(Url(staffId), Body(Utc(8, 30), Utc(9, 30)), Ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, overlapping.StatusCode);
        Assert.Equal("application/problem+json", overlapping.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Created, backToBack.StatusCode);
    }

    [Fact]
    public async Task Post_OverlapWithAnotherStaffMember_IsAllowed()
    {
        (await _client.PostAsJsonAsync(Url(Guid.NewGuid()), Body(Utc(4, 30), Utc(8, 30)), Ct)).EnsureSuccessStatusCode();

        var response = await _client.PostAsJsonAsync(Url(Guid.NewGuid()), Body(Utc(4, 30), Utc(8, 30)), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(8, 30, 4, 30)] // end before start
    [InlineData(4, 15, 5, 30)] // 09:45 IST, off the grid
    public async Task Post_InvalidRange_Returns422(int startHour, int startMinute, int endHour, int endMinute)
    {
        var response = await _client.PostAsJsonAsync(Url(Guid.NewGuid()), Body(Utc(startHour, startMinute), Utc(endHour, endMinute)), Ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Post_MissingEnd_Returns400()
    {
        var response = await _client.PostAsJsonAsync(Url(Guid.NewGuid()), new { startUtc = Utc(4, 30) }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_FromTo_ReturnsOnlyOverlappingTimeOff_OrderedByStart()
    {
        var staffId = Guid.NewGuid();
        foreach (var (start, end) in new[] { (Utc(10, 30), Utc(11, 30)), (Utc(4, 30), Utc(5, 30)), (Utc(7, 30), Utc(8, 30)) })
        {
            (await _client.PostAsJsonAsync(Url(staffId), Body(start, end), Ct)).EnsureSuccessStatusCode();
        }

        // [05:00, 11:00) overlaps the 04:30–05:30 and 07:30–08:30 periods and the 10:30–11:30 one.
        var all = await _client.GetFromJsonAsync<List<TimeOffDto>>($"{Url(staffId)}?from={Utc(5, 0)}&to={Utc(11, 0)}", Ct);
        // [05:30, 07:30) touches two periods only at their edges, so nothing overlaps.
        var none = await _client.GetFromJsonAsync<List<TimeOffDto>>($"{Url(staffId)}?from={Utc(5, 30)}&to={Utc(7, 30)}", Ct);

        Assert.Equal([Utc(4, 30), Utc(7, 30), Utc(10, 30)], all!.Select(t => t.StartUtc.ToString("yyyy-MM-ddTHH:mm:ssZ")));
        Assert.Empty(none!);
    }

    [Fact]
    public async Task Get_FromAfterTo_Returns400()
    {
        var response = await _client.GetAsync($"{Url(Guid.NewGuid())}?from={Utc(9, 0)}&to={Utc(8, 0)}", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Delete_Returns204_ThenSecondDeleteReturns404()
    {
        var staffId = Guid.NewGuid();
        var created = await CreateAsync(staffId);

        var first = await _client.DeleteAsync($"{Url(staffId)}/{created.Id}", Ct);
        var second = await _client.DeleteAsync($"{Url(staffId)}/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);
        Assert.Empty((await _client.GetFromJsonAsync<List<TimeOffDto>>(Url(staffId), Ct))!);
    }

    [Fact]
    public async Task Delete_ThroughAnotherStaffMember_Returns404_AndKeepsTheRow()
    {
        var staffId = Guid.NewGuid();
        var created = await CreateAsync(staffId);

        var response = await _client.DeleteAsync($"{Url(Guid.NewGuid())}/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Single((await _client.GetFromJsonAsync<List<TimeOffDto>>(Url(staffId), Ct))!);
    }

    [Fact]
    public async Task HealthReady_WithDatabase_Returns200()
    {
        var response = await _client.GetAsync("/health/ready", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<TimeOffDto> CreateAsync(Guid staffId)
    {
        var response = await _client.PostAsJsonAsync(Url(staffId), Body(Utc(4, 30), Utc(5, 30)), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TimeOffDto>(Ct))!;
    }
}
