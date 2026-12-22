using System.Net;
using System.Net.Http.Json;
using Booking.Application.Schedules;
using Booking.Infrastructure.Persistence.Seed;
using Booking.Tests.Infrastructure;

namespace Booking.Tests.Api;

public sealed class WorkingHoursEndpointsTests(BookingApiFactory factory) : IClassFixture<BookingApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string Url(Guid staffId) => $"/api/staff/{staffId}/working-hours";

    [Fact]
    public async Task Get_SeedStaff_ReturnsSixDaysMondayFirst_WithoutTheirDayOff()
    {
        // Rowan Hale's day off is Monday.
        var hours = await _client.GetFromJsonAsync<List<WorkingHoursDto>>(Url(BookingSeedData.StaffIds.RowanHale), Ct);

        Assert.NotNull(hours);
        Assert.Equal(
            [DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday],
            hours.Select(h => h.DayOfWeek));
        Assert.All(hours, h =>
        {
            Assert.Equal(new TimeOnly(10, 0), h.Start);
            Assert.Equal(new TimeOnly(19, 0), h.End);
        });
    }

    [Fact]
    public async Task Get_UnknownStaff_ReturnsEmptyList()
    {
        var hours = await _client.GetFromJsonAsync<List<WorkingHoursDto>>(Url(Guid.NewGuid()), Ct);

        Assert.NotNull(hours);
        Assert.Empty(hours);
    }

    [Fact]
    public async Task Put_ReplacesTheWholePattern()
    {
        var staffId = Guid.NewGuid();
        await _client.PutAsJsonAsync(Url(staffId), new
        {
            days = new[]
            {
                new { dayOfWeek = "Monday", start = "10:00", end = "19:00" },
                new { dayOfWeek = "Tuesday", start = "10:00", end = "19:00" },
            },
        }, Ct);

        var response = await _client.PutAsJsonAsync(Url(staffId), new
        {
            days = new[]
            {
                new { dayOfWeek = "Sunday", start = "12:00", end = "16:30" },
                new { dayOfWeek = "Wednesday", start = "09:30", end = "18:00" },
            },
        }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var hours = await _client.GetFromJsonAsync<List<WorkingHoursDto>>(Url(staffId), Ct);
        Assert.Equal(
            [
                new WorkingHoursDto(DayOfWeek.Wednesday, new TimeOnly(9, 30), new TimeOnly(18, 0)),
                new WorkingHoursDto(DayOfWeek.Sunday, new TimeOnly(12, 0), new TimeOnly(16, 30)),
            ],
            hours);
    }

    [Fact]
    public async Task Put_SameDayTwice_Returns422()
    {
        var response = await _client.PutAsJsonAsync(Url(Guid.NewGuid()), new
        {
            days = new[]
            {
                new { dayOfWeek = "Friday", start = "10:00", end = "14:00" },
                new { dayOfWeek = "Friday", start = "15:00", end = "19:00" },
            },
        }, Ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("19:00", "10:00")]
    [InlineData("10:15", "19:00")]
    public async Task Put_InvalidRange_Returns422(string start, string end)
    {
        var response = await _client.PutAsJsonAsync(Url(Guid.NewGuid()), new
        {
            days = new[] { new { dayOfWeek = "Monday", start, end } },
        }, Ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Put_MissingDays_Returns400()
    {
        var response = await _client.PutAsJsonAsync(Url(Guid.NewGuid()), new { }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Put_DayWithoutEnd_Returns400()
    {
        var response = await _client.PutAsJsonAsync(Url(Guid.NewGuid()), new
        {
            days = new[] { new { dayOfWeek = "Monday", start = "10:00" } },
        }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
