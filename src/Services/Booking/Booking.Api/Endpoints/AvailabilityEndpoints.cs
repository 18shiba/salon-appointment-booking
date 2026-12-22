using Booking.Application.Availability;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Booking.Api.Endpoints;

public static class AvailabilityEndpoints
{
    public static IEndpointRouteBuilder MapAvailabilityEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/availability", GetAvailability)
            .WithTags("Availability")
            .WithName("GetAvailability")
            .WithSummary(
                "Free start times (UTC) for a service on a salon-local date (yyyy-MM-dd), for one staff member or any qualified staff. " +
                "404 unknown service/staff; 422 inactive, or the staff member doesn't perform the service; " +
                "past dates and dates beyond the horizon return an empty list.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Ok<IReadOnlyList<AvailableSlotDto>>> GetAvailability(
        Guid serviceId,
        DateOnly date,
        AvailabilityService availability,
        CancellationToken cancellationToken,
        Guid? staffId = null) =>
        TypedResults.Ok(await availability.GetAvailabilityAsync(serviceId, date, staffId, cancellationToken));
}
