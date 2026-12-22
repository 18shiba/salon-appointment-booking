using Booking.Application.Appointments;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Booking.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/appointments").WithTags("Appointments");

        group.MapPost("/", CreateAppointment)
            .WithName("CreateAppointment")
            .WithSummary(
                "Books an appointment. 409 if the time is already taken (also when two requests race); " +
                "422 if a rule is violated (unknown/inactive service or staff, off the :00/:30 grid, past, beyond the horizon, " +
                "outside working hours, time off).")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Created<AppointmentDto>> CreateAppointment(
        CreateAppointmentRequest request,
        BookingService booking,
        CancellationToken cancellationToken)
    {
        var appointment = await booking.BookAsync(request, cancellationToken);

        // GET /api/appointments/{reference} arrives in T14.
        return TypedResults.Created($"/api/appointments/{appointment.Reference}", appointment);
    }
}
