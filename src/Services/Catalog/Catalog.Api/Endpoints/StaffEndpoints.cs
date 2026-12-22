using Catalog.Application.Abstractions;
using Catalog.Application.Staff;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Catalog.Api.Endpoints;

public static class StaffEndpoints
{
    public static IEndpointRouteBuilder MapStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/staff").WithTags("Staff");

        group.MapGet("/", GetStaff)
            .WithName("GetStaff")
            .WithSummary("Lists staff, ordered by name. Optionally only those who perform serviceId. Only active staff unless activeOnly=false.");

        group.MapGet("/{id:guid}", GetStaffMember)
            .WithName("GetStaffMember")
            .WithSummary("Gets one staff member by id, with the ids of the active services they perform.");

        group.MapPost("/", CreateStaffMember)
            .WithName("CreateStaffMember")
            .WithSummary("Admin: creates a staff member.")
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateStaffMember)
            .WithName("UpdateStaffMember")
            .WithSummary("Admin: updates a staff member's name and bio.")
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}/services", AssignServices)
            .WithName("AssignStaffServices")
            .WithSummary("Admin: replaces the services a staff member performs. 422 for unknown or inactive services.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem();

        group.MapPost("/{id:guid}/deactivate", DeactivateStaffMember)
            .WithName("DeactivateStaffMember")
            .WithSummary("Admin: deactivates a staff member. Idempotent.");

        return app;
    }

    private static async Task<Ok<IReadOnlyList<StaffDto>>> GetStaff(
        ICatalogQueries queries,
        CancellationToken cancellationToken,
        Guid? serviceId = null,
        bool activeOnly = true) =>
        TypedResults.Ok(await queries.GetStaffAsync(serviceId, activeOnly, cancellationToken));

    private static async Task<Results<Ok<StaffDto>, ProblemHttpResult>> GetStaffMember(
        Guid id,
        ICatalogQueries queries,
        CancellationToken cancellationToken)
    {
        var staff = await queries.GetStaffMemberAsync(id, cancellationToken);
        return staff is null ? NotFound(id) : TypedResults.Ok(staff);
    }

    private static async Task<Created<StaffDto>> CreateStaffMember(
        SaveStaffRequest request,
        ICatalogCommands commands,
        CancellationToken cancellationToken)
    {
        var staff = await commands.CreateStaffAsync(request, cancellationToken);
        return TypedResults.Created($"/api/staff/{staff.Id}", staff);
    }

    private static async Task<Results<Ok<StaffDto>, ProblemHttpResult>> UpdateStaffMember(
        Guid id,
        SaveStaffRequest request,
        ICatalogCommands commands,
        CancellationToken cancellationToken)
    {
        var staff = await commands.UpdateStaffAsync(id, request, cancellationToken);
        return staff is null ? NotFound(id) : TypedResults.Ok(staff);
    }

    private static async Task<Results<Ok<StaffDto>, ProblemHttpResult>> AssignServices(
        Guid id,
        AssignStaffServicesRequest request,
        ICatalogCommands commands,
        CancellationToken cancellationToken)
    {
        var staff = await commands.AssignStaffServicesAsync(id, request, cancellationToken);
        return staff is null ? NotFound(id) : TypedResults.Ok(staff);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeactivateStaffMember(
        Guid id,
        ICatalogCommands commands,
        CancellationToken cancellationToken) =>
        await commands.DeactivateStaffAsync(id, cancellationToken) ? TypedResults.NoContent() : NotFound(id);

    private static ProblemHttpResult NotFound(Guid id) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Staff member not found",
            detail: $"No staff member with id '{id}' exists.");
}
