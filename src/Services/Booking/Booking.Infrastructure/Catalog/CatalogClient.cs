using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Booking.Application.Abstractions;
using Booking.Application.Catalog;
using Booking.Application.Common;
using Polly;

namespace Booking.Infrastructure.Catalog;

/// <summary>
/// Typed HttpClient for the Catalog API. Retries, timeouts and the circuit breaker come from the
/// resilience handler registered in <see cref="DependencyInjection.AddCatalogClient"/>.
/// </summary>
internal sealed class CatalogClient(HttpClient http) : ICatalogClient
{
    public Task<CatalogService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken) =>
        GetAsync<CatalogService>($"api/services/{serviceId}", notFoundIsNull: true, cancellationToken);

    public Task<CatalogStaff?> GetStaffAsync(Guid staffId, CancellationToken cancellationToken) =>
        GetAsync<CatalogStaff>($"api/staff/{staffId}", notFoundIsNull: true, cancellationToken);

    public async Task<IReadOnlyList<CatalogStaff>> GetStaffForServiceAsync(Guid serviceId, CancellationToken cancellationToken) =>
        (await GetAsync<List<CatalogStaff>>($"api/staff?serviceId={serviceId}&activeOnly=true", notFoundIsNull: false, cancellationToken))!;

    private async Task<T?> GetAsync<T>(string uri, bool notFoundIsNull, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using var response = await http.GetAsync(uri, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound && notFoundIsNull)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new CatalogUnavailableException($"Catalog returned {(int)response.StatusCode} for GET {uri}.");
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                ?? throw new CatalogUnavailableException($"Catalog returned an empty body for GET {uri}.");
        }
        catch (Exception exception) when (IsUnavailable(exception, cancellationToken))
        {
            throw new CatalogUnavailableException($"Catalog is unavailable (GET {uri}).", exception);
        }
    }

    /// <summary>
    /// Connection failures, Polly timeouts / open circuit, unreadable JSON, and timeouts that the
    /// caller did not ask for. A cancellation requested by the caller is passed through unchanged.
    /// </summary>
    private static bool IsUnavailable(Exception exception, CancellationToken cancellationToken) => exception switch
    {
        HttpRequestException or ExecutionRejectedException or JsonException => true,
        OperationCanceledException => !cancellationToken.IsCancellationRequested,
        _ => false,
    };
}
