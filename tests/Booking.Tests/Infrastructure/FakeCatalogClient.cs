using System.Collections.Concurrent;
using Booking.Application.Abstractions;
using Booking.Application.Catalog;
using Booking.Application.Common;

namespace Booking.Tests.Infrastructure;

/// <summary>In-memory stand-in for the Catalog API, configured per test.</summary>
public sealed class FakeCatalogClient : ICatalogClient
{
    private readonly ConcurrentDictionary<Guid, CatalogService> _services = new();
    private readonly ConcurrentDictionary<Guid, CatalogStaff> _staff = new();

    /// <summary>When true, every call throws <see cref="CatalogUnavailableException"/>.</summary>
    public bool IsUnavailable { get; set; }

    public void Add(CatalogService service) => _services[service.Id] = service;

    public void Add(CatalogStaff staff) => _staff[staff.Id] = staff;

    public void Reset()
    {
        _services.Clear();
        _staff.Clear();
        IsUnavailable = false;
    }

    public Task<CatalogService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        ThrowIfUnavailable();
        return Task.FromResult(_services.GetValueOrDefault(serviceId));
    }

    public Task<CatalogStaff?> GetStaffAsync(Guid staffId, CancellationToken cancellationToken)
    {
        ThrowIfUnavailable();
        return Task.FromResult(_staff.GetValueOrDefault(staffId));
    }

    public Task<IReadOnlyList<CatalogStaff>> GetStaffForServiceAsync(Guid serviceId, CancellationToken cancellationToken)
    {
        ThrowIfUnavailable();
        IReadOnlyList<CatalogStaff> staff = _staff.Values.Where(s => s.IsActive && s.ServiceIds.Contains(serviceId)).ToList();
        return Task.FromResult(staff);
    }

    private void ThrowIfUnavailable()
    {
        if (IsUnavailable)
        {
            throw new CatalogUnavailableException("Fake Catalog is unavailable.");
        }
    }
}
