using Booking.Application.Common;
using Booking.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Booking.Api.ErrorHandling;

/// <summary>
/// Turns known exceptions into ProblemDetails responses:
/// <see cref="DomainException"/> becomes 422, <see cref="NotFoundException"/> becomes 404,
/// <see cref="ConflictException"/> becomes 409,
/// and <see cref="CatalogUnavailableException"/> becomes 503.
/// Anything else falls through to the default handler (500).
/// </summary>
internal sealed class BookingExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail) = exception switch
        {
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Business rule violated", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
            // Don't leak Catalog's internal URLs or status codes to the client.
            CatalogUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Catalog unavailable",
                "The salon catalog is temporarily unavailable. Please try again shortly."),
            _ => (0, string.Empty, string.Empty),
        };

        if (status == 0)
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
            },
        });
    }
}
