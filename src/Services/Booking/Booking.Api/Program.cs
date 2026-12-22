using Booking.Api.Endpoints;
using Booking.Api.ErrorHandling;
using Booking.Application.Appointments;
using Booking.Application.Availability;
using Booking.Application.Options;
using Booking.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Settings are validated when the app starts: invalid values stop startup with an OptionsValidationException.
builder.Services.AddOptions<SalonOptions>()
    .BindConfiguration(SalonOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<SalonOptions>, SalonOptionsValidator>();
builder.Services.AddOptions<BookingOptions>()
    .BindConfiguration(BookingOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddOptions<CatalogClientOptions>()
    .BindConfiguration(CatalogClientOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Every error response (validation, 404, 500, ...) is returned as RFC 9457 ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<BookingExceptionHandler>(); // DomainException -> 422, NotFoundException -> 404, ConflictException -> 409, CatalogUnavailableException -> 503
builder.Services.AddValidation(); // DataAnnotations on request bodies -> 400 ValidationProblem
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddBookingInfrastructure();
builder.Services.AddSingleton(TimeProvider.System); // "now" for availability; replaced in tests
builder.Services.AddScoped<AvailabilityService>();
builder.Services.AddScoped<BookingService>();

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Malformed request values throw BadHttpRequestException in Development;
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
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Booking API v1"));
}

app.UseHttpsRedirection();

// Liveness: the process is up. Runs no checks, so it doesn't need the database.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });

// Readiness: dependencies such as the database are reachable.
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains(DependencyInjection.ReadyTag),
});

app.MapWorkingHoursEndpoints();
app.MapTimeOffEndpoints();
app.MapAvailabilityEndpoints();
app.MapAppointmentEndpoints();

app.Run();

// Exposes the entry point to WebApplicationFactory in the integration tests.
public partial class Program;
