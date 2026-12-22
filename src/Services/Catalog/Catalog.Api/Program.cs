using Catalog.Api.Endpoints;
using Catalog.Api.ErrorHandling;
using Catalog.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Every error response (validation, 404, 500, ...) is returned as RFC 9457 ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CatalogExceptionHandler>(); // DomainException -> 422, ConflictException -> 409
builder.Services.AddValidation(); // DataAnnotations on request bodies -> 400 ValidationProblem
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddCatalogInfrastructure();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Malformed request values (e.g. ?serviceId=abc) throw BadHttpRequestException in Development;
    // keep their 400 status instead of turning them into a 500.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Swagger UI at /swagger, reading the built-in OpenAPI document.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Catalog API v1"));
}

app.UseHttpsRedirection();

// Liveness: the process is up. Runs no checks, so it doesn't need the database.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });

// Readiness: dependencies such as the database are reachable.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(DependencyInjection.ReadyTag),
});

app.MapServiceEndpoints();
app.MapStaffEndpoints();

app.Run();

// Exposes the entry point to WebApplicationFactory in the integration tests.
public partial class Program;
