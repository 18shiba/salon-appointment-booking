using System.Net;
using System.Net.Http.Json;
using Booking.Application.Abstractions;
using Booking.Application.Appointments;
using Booking.Application.Availability;
using Booking.Application.Catalog;
using Booking.Domain.Appointments;
using Booking.Infrastructure.Persistence;
using Booking.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Booking.Tests.Api;

/// <summary>
/// Uses the seeded working hours (10:00–19:00 IST; Avery off Sunday, Nila off Tuesday), a fake Catalog,
/// and a fixed clock (2027-01-01 00:00 UTC). Tests that book use different dates or times, because
/// they share one database.
/// </summary>
public sealed class AppointmentEndpointsTests : IClassFixture<BookingApiFactory>
{
    private static readonly Guid Avery = new("b1000000-0000-4000-8000-000000000001");
    private static readonly Guid Rowan = new("b1000000-0000-4000-8000-000000000002");
    private static readonly Guid Nila = new("b1000000-0000-4000-8000-000000000003");
    private static readonly Guid Kai = new("b1000000-0000-4000-8000-000000000004");

    // Fixed ids: theory data is enumerated at discovery and must match the values used when the test runs.
    private static readonly Guid Haircut = new("d1000000-0000-4000-8000-000000000001"); // 30 minutes
    private static readonly Guid Colour = new("d1000000-0000-4000-8000-000000000002");  // 60 minutes
    private static readonly Guid Retired = new("d1000000-0000-4000-8000-000000000003"); // inactive
    private static readonly Guid UnknownService = new("d1000000-0000-4000-8000-0000000000ff");
    private static readonly Guid UnknownStaff = new("b1000000-0000-4000-8000-0000000000ff");

    private readonly BookingApiFactory _factory;
    private readonly HttpClient _client;

    public AppointmentEndpointsTests(BookingApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();

        var catalog = factory.Catalog;
        catalog.Reset();
        factory.Clock.UtcNow = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        catalog.Add(new CatalogService(Haircut, "Haircut", 30, 500m, IsActive: true));
        catalog.Add(new CatalogService(Colour, "Colour", 60, 2000m, IsActive: true));
        catalog.Add(new CatalogService(Retired, "Retired", 30, 100m, IsActive: false));
        catalog.Add(new CatalogStaff(Avery, "Avery Lane", IsActive: true, [Haircut, Colour]));
        catalog.Add(new CatalogStaff(Rowan, "Rowan Hale", IsActive: true, [Haircut]));
        catalog.Add(new CatalogStaff(Nila, "Nila Ferris", IsActive: true, [Colour]));
        catalog.Add(new CatalogStaff(Kai, "Kai Monroe", IsActive: false, [Haircut]));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    private static DateTimeOffset IstTime(int day, int hour, int minute, int month = 1, int year = 2027) =>
        new(year, month, day, hour, minute, 0, Ist);

    private static object Body(
        Guid serviceId,
        Guid staffId,
        DateTimeOffset start,
        string? name = "Jordan Example",
        string? email = "jordan@example.test",
        string? phone = "+91 90000 00000") =>
        new { serviceId, staffId, startUtc = start.ToUniversalTime(), customerName = name, customerEmail = email, customerPhone = phone };

    private Task<HttpResponseMessage> PostAsync(object body) => _client.PostAsJsonAsync("/api/appointments", body, Ct);

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Book_Valid_Returns201WithSnapshotAndLocation_AndStoresOneSlotRowPer30Minutes()
    {
        // 2027-01-07 (Thursday) 10:00 IST = 04:30 UTC.
        var response = await PostAsync(Body(Colour, Avery, IstTime(7, 10, 0)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AppointmentDto>(Ct);
        Assert.NotNull(created);
        Assert.True(BookingReference.IsValid(created.Reference), created.Reference);
        Assert.Equal($"/api/appointments/{created.Reference}", response.Headers.Location?.OriginalString);
        Assert.Equal(AppointmentStatus.Booked, created.Status);
        Assert.Equal("Avery Lane", created.StaffName);
        Assert.Equal("Colour", created.ServiceName);
        Assert.Equal(60, created.DurationMinutes);
        Assert.Equal(2000m, created.Price);
        Assert.Equal(new DateTimeOffset(2027, 1, 7, 4, 30, 0, TimeSpan.Zero), created.StartUtc);
        Assert.Equal(new DateTimeOffset(2027, 1, 7, 5, 30, 0, TimeSpan.Zero), created.EndUtc);
        Assert.Equal("jordan@example.test", created.CustomerEmail);

        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var slotStarts = await db.AppointmentSlots
            .Where(s => s.StaffId == Avery && s.SlotStartUtc >= created.StartUtc && s.SlotStartUtc < created.EndUtc)
            .Select(s => s.SlotStartUtc)
            .ToListAsync(Ct);
        Assert.Equal(2, slotStarts.Count);
    }

    [Fact]
    public async Task Book_RemovesTheSlotsFromAvailability()
    {
        // 2027-01-08 (Friday): book 11:00–12:00 IST.
        (await PostAsync(Body(Colour, Avery, IstTime(8, 11, 0)))).EnsureSuccessStatusCode();

        var slots = await _client.GetFromJsonAsync<List<AvailableSlotDto>>(
            $"/api/availability?serviceId={Haircut}&date=2027-01-08&staffId={Avery}", Ct);

        var starts = slots!.Select(s => s.StartUtc).ToList();
        Assert.Equal(16, starts.Count);
        Assert.DoesNotContain(IstTime(8, 11, 0), starts);
        Assert.DoesNotContain(IstTime(8, 11, 30), starts);
        Assert.Contains(IstTime(8, 10, 30), starts);
        Assert.Contains(IstTime(8, 12, 0), starts);
    }

    [Fact]
    public async Task Book_SameTimeAgain_Returns409_ButTheNextSlotIsFine()
    {
        // 2027-01-09 (Saturday).
        (await PostAsync(Body(Haircut, Rowan, IstTime(9, 15, 0)))).EnsureSuccessStatusCode();

        await AssertProblemAsync(await PostAsync(Body(Haircut, Rowan, IstTime(9, 15, 0))), HttpStatusCode.Conflict);
        Assert.Equal(HttpStatusCode.Created, (await PostAsync(Body(Haircut, Rowan, IstTime(9, 15, 30)))).StatusCode);
    }

    [Fact]
    public async Task Book_TwoParallelRequestsForTheSameSlot_OneWinsAndOneGets409()
    {
        // 2027-01-05 (Tuesday): ten rounds, each on its own slot (10:00, 10:30, ... 14:30 IST).
        for (var round = 0; round < 10; round++)
        {
            var start = IstTime(5, 10, 0).AddMinutes(30 * round);

            var responses = await Task.WhenAll(
                PostAsync(Body(Haircut, Avery, start, name: "First Customer")),
                PostAsync(Body(Haircut, Avery, start, name: "Second Customer")));

            var codes = responses.Select(r => r.StatusCode).Order().ToList();
            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], codes);
        }
    }

    [Fact]
    public async Task Book_TwoParallelOverlappingRequests_OneWinsAndOneGets409()
    {
        // 2027-01-06 (Wednesday): 60 minutes at hh:00 races 30 minutes at hh:30 (they share one slot).
        for (var round = 0; round < 5; round++)
        {
            var start = IstTime(6, 10 + round, 0);

            var responses = await Task.WhenAll(
                PostAsync(Body(Colour, Avery, start)),
                PostAsync(Body(Haircut, Avery, start.AddMinutes(30))));

            var codes = responses.Select(r => r.StatusCode).Order().ToList();
            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], codes);
        }
    }

    private static Appointment NewAppointment(string reference, DateTimeOffset start, int durationMinutes = 30) =>
        Appointment.Book(reference, Rowan, "Rowan Hale", Haircut, "Haircut", durationMinutes, 500m,
            "Jordan Example", "jordan@example.test", "+91 90000 00000", start, DateTimeOffset.UtcNow);

    [Fact]
    public async Task Store_DatabaseRejectsAnOverlappingSlot_EvenWithoutTheApplicationCheck()
    {
        // Bypasses BookingService: only the unique index on (StaffId, SlotStartUtc) stands in the way.
        // 2027-01-14 (Thursday): 60 minutes at 10:00, then 30 minutes at 10:30.
        await using var scope = _factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IAppointmentStore>();

        var first = await store.AddAsync(NewAppointment(BookingReference.Generate(), IstTime(14, 10, 0), 60), Ct);
        var second = await store.AddAsync(NewAppointment(BookingReference.Generate(), IstTime(14, 10, 30)), Ct);

        Assert.Equal(AppointmentSaveResult.Saved, first);
        Assert.Equal(AppointmentSaveResult.SlotTaken, second);
    }

    [Fact]
    public async Task Store_DuplicateReference_IsReportedAsReferenceTaken()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IAppointmentStore>();
        var reference = BookingReference.Generate();

        var first = await store.AddAsync(NewAppointment(reference, IstTime(14, 15, 0)), Ct);
        var second = await store.AddAsync(NewAppointment(reference, IstTime(14, 16, 0)), Ct);

        Assert.Equal(AppointmentSaveResult.Saved, first);
        Assert.Equal(AppointmentSaveResult.ReferenceTaken, second);
    }

    public static TheoryData<string, Guid, Guid, DateTimeOffset> RuleViolations => new()
    {
        { "unknown service", UnknownService, Avery, IstTime(13, 10, 0) },
        { "unknown staff", Haircut, UnknownStaff, IstTime(13, 10, 0) },
        { "inactive service", Retired, Avery, IstTime(13, 10, 0) },
        { "inactive staff", Haircut, Kai, IstTime(13, 10, 0) },
        { "staff doesn't perform service", Haircut, Nila, IstTime(13, 10, 0) },
        { "off the :00/:30 grid", Haircut, Avery, IstTime(13, 10, 15) },
        { "in the past", Haircut, Avery, IstTime(31, 10, 0, month: 12, year: 2026) },
        { "beyond the horizon", Haircut, Avery, IstTime(15, 10, 0, month: 3) },
        { "before opening", Haircut, Avery, IstTime(13, 9, 30) },
        { "runs past closing", Colour, Avery, IstTime(13, 18, 30) },
        { "staff day off (Sunday)", Haircut, Avery, IstTime(10, 10, 0) },
    };

    [Theory]
    [MemberData(nameof(RuleViolations))]
    public async Task Book_RuleViolation_Returns422(string because, Guid serviceId, Guid staffId, DateTimeOffset start)
    {
        var response = await PostAsync(Body(serviceId, staffId, start));

        Assert.True(response.StatusCode == HttpStatusCode.UnprocessableEntity, $"{because}: got {(int)response.StatusCode}");
        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Book_DuringTimeOff_Returns422()
    {
        // 2027-01-12 (Tuesday) 12:00–13:00 IST.
        (await _client.PostAsJsonAsync(
            $"/api/staff/{Avery}/time-off",
            new { startUtc = IstTime(12, 12, 0), endUtc = IstTime(12, 13, 0), reason = "Lunch" },
            Ct)).EnsureSuccessStatusCode();

        await AssertProblemAsync(await PostAsync(Body(Colour, Avery, IstTime(12, 11, 30))), HttpStatusCode.UnprocessableEntity);
    }

    public static TheoryData<string, string?, string?, string?> InvalidCustomers => new()
    {
        { "missing name", null, "jordan@example.test", "+91 90000 00000" },
        { "blank name", "   ", "jordan@example.test", "+91 90000 00000" },
        { "name too long", new string('x', 101), "jordan@example.test", "+91 90000 00000" },
        { "bad email", "Jordan", "not-an-email", "+91 90000 00000" },
        { "missing phone", "Jordan", "jordan@example.test", null },
        { "phone with letters", "Jordan", "jordan@example.test", "call me maybe" },
        { "phone too short", "Jordan", "jordan@example.test", "12345" },
    };

    [Theory]
    [MemberData(nameof(InvalidCustomers))]
    public async Task Book_InvalidCustomerDetails_Returns400(string because, string? name, string? email, string? phone)
    {
        var response = await PostAsync(Body(Haircut, Avery, IstTime(13, 10, 0), name, email, phone));

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{because}: got {(int)response.StatusCode}");
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Book_EmptyBody_Returns400() =>
        await AssertProblemAsync(await PostAsync(new { }), HttpStatusCode.BadRequest);

    [Fact]
    public async Task Book_CatalogUnavailable_Returns503()
    {
        _factory.Catalog.IsUnavailable = true;

        await AssertProblemAsync(await PostAsync(Body(Haircut, Avery, IstTime(13, 10, 0))), HttpStatusCode.ServiceUnavailable);
    }
}
