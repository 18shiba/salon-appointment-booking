using Booking.Application.Abstractions;
using Booking.Application.Schedules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Booking.Api.Endpoints;

public static class TimeOffEndpoints
{
    public static IEndpointRouteBuilder MapTimeOffEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/staff/{staffId:guid}/time-off").WithTags("Time off");

        group.MapGet("/", GetTimeOff)
            .WithName("GetTimeOff")
            .WithSummary("Lists a staff member's time off overlapping [from, to), ordered by start. Both bounds are optional.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/", CreateTimeOff)
            .WithName("CreateTimeOff")
            .WithSummary("Admin: adds time off. 422 if start >= end, off the :00/:30 grid in salon time, or overlapping existing time off.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem();

        group.MapDelete("/{id:guid}", DeleteTimeOff)
            .WithName("DeleteTimeOff")
            .WithSummary("Admin: removes time off. 404 if it doesn't exist for this staff member.");

        return app;
    }

    private static async Task<Results<Ok<IReadOnlyList<TimeOffDto>>, ProblemHttpResult>> GetTimeOff(
        Guid staffId,
        IScheduleQueries queries,
        CancellationToken cancellationToken,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null)
    {
        if (from is not null && to is not null && from >= to)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid range",
                detail: "'from' must be before 'to'.");
        }

        return TypedResults.Ok(await queries.GetTimeOffAsync(staffId, from, to, cancellationToken));
    }

    private static async Task<Created<TimeOffDto>> CreateTimeOff(
        Guid staffId,
        CreateTimeOffRequest request,
        IScheduleCommands commands,
        CancellationToken cancellationToken)
    {
        var timeOff = await commands.CreateTimeOffAsync(staffId, request, cancellationToken);
        return TypedResults.Created($"/api/staff/{staffId}/time-off/{timeOff.Id}", timeOff);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteTimeOff(
        Guid staffId,
        Guid id,
        IScheduleCommands commands,
        CancellationToken cancellationToken) =>
        await commands.DeleteTimeOffAsync(staffId, id, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Time off not found",
                detail: $"No time off with id '{id}' exists for staff member '{staffId}'.");
}
