using Booking.Application.Abstractions;
using Booking.Application.Schedules;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Booking.Api.Endpoints;

public static class WorkingHoursEndpoints
{
    public static IEndpointRouteBuilder MapWorkingHoursEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/staff/{staffId:guid}/working-hours").WithTags("Working hours");

        group.MapGet("/", GetWorkingHours)
            .WithName("GetWorkingHours")
            .WithSummary("Gets a staff member's weekly working hours (salon local time), Monday first. Empty if none are set.");

        group.MapPut("/", SetWorkingHours)
            .WithName("SetWorkingHours")
            .WithSummary("Admin: replaces the whole weekly pattern. Weekdays not listed are days off. 422 if a rule is broken.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<Ok<IReadOnlyList<WorkingHoursDto>>> GetWorkingHours(
        Guid staffId,
        IScheduleQueries queries,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await queries.GetWorkingHoursAsync(staffId, cancellationToken));

    private static async Task<Ok<IReadOnlyList<WorkingHoursDto>>> SetWorkingHours(
        Guid staffId,
        SetWorkingHoursRequest request,
        IScheduleCommands commands,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await commands.SetWorkingHoursAsync(staffId, request, cancellationToken));
}
