using Catalog.Application.Abstractions;
using Catalog.Application.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Catalog.Api.Endpoints;

public static class ServiceEndpoints
{
    public static IEndpointRouteBuilder MapServiceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/services").WithTags("Services");

        group.MapGet("/", GetServices)
            .WithName("GetServices")
            .WithSummary("Lists services, ordered by name. Only active services unless activeOnly=false.");

        group.MapGet("/{id:guid}", GetService)
            .WithName("GetService")
            .WithSummary("Gets one service by id.");

        group.MapPost("/", CreateService)
            .WithName("CreateService")
            .WithSummary("Admin: creates a service. 409 if the name is taken, 422 if a business rule is broken.")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateService)
            .WithName("UpdateService")
            .WithSummary("Admin: updates a service. 409 if the name is taken, 422 if a business rule is broken.")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem();

        group.MapPost("/{id:guid}/deactivate", DeactivateService)
            .WithName("DeactivateService")
            .WithSummary("Admin: deactivates a service. Idempotent.");

        return app;
    }

    private static async Task<Ok<IReadOnlyList<ServiceDto>>> GetServices(
        ICatalogQueries queries,
        CancellationToken cancellationToken,
        bool activeOnly = true) =>
        TypedResults.Ok(await queries.GetServicesAsync(activeOnly, cancellationToken));

    private static async Task<Results<Ok<ServiceDto>, ProblemHttpResult>> GetService(
        Guid id,
        ICatalogQueries queries,
        CancellationToken cancellationToken)
    {
        var service = await queries.GetServiceAsync(id, cancellationToken);
        return service is null ? NotFound(id) : TypedResults.Ok(service);
    }

    private static async Task<Created<ServiceDto>> CreateService(
        SaveServiceRequest request,
        ICatalogCommands commands,
        CancellationToken cancellationToken)
    {
        var service = await commands.CreateServiceAsync(request, cancellationToken);
        return TypedResults.Created($"/api/services/{service.Id}", service);
    }

    private static async Task<Results<Ok<ServiceDto>, ProblemHttpResult>> UpdateService(
        Guid id,
        SaveServiceRequest request,
        ICatalogCommands commands,
        CancellationToken cancellationToken)
    {
        var service = await commands.UpdateServiceAsync(id, request, cancellationToken);
        return service is null ? NotFound(id) : TypedResults.Ok(service);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeactivateService(
        Guid id,
        ICatalogCommands commands,
        CancellationToken cancellationToken) =>
        await commands.DeactivateServiceAsync(id, cancellationToken) ? TypedResults.NoContent() : NotFound(id);

    private static ProblemHttpResult NotFound(Guid id) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Service not found",
            detail: $"No service with id '{id}' exists.");
}
