using Catalog.Application.Abstractions;
using Catalog.Application.Services;
using Catalog.Application.Staff;
using Catalog.Domain.Services;
using Catalog.Domain.Staff;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Queries;

internal sealed class CatalogQueries(CatalogDbContext db) : ICatalogQueries
{
    public async Task<IReadOnlyList<ServiceDto>> GetServicesAsync(bool activeOnly, CancellationToken cancellationToken)
    {
        var query = db.Services.AsNoTracking();
        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Name)
            .Select(ToServiceDto)
            .ToListAsync(cancellationToken);
    }

    public Task<ServiceDto?> GetServiceAsync(Guid id, CancellationToken cancellationToken) =>
        db.Services.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(ToServiceDto)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<StaffDto>> GetStaffAsync(Guid? serviceId, bool activeOnly, CancellationToken cancellationToken)
    {
        var query = db.Staff.AsNoTracking();
        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        if (serviceId is { } id)
        {
            query = query.Where(s => s.Services.Any(service => service.Id == id));
        }

        return await query
            .OrderBy(s => s.DisplayName)
            .Select(ToStaffDto)
            .ToListAsync(cancellationToken);
    }

    public Task<StaffDto?> GetStaffMemberAsync(Guid id, CancellationToken cancellationToken) =>
        db.Staff.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(ToStaffDto)
            .SingleOrDefaultAsync(cancellationToken);

    private static readonly System.Linq.Expressions.Expression<Func<SalonService, ServiceDto>> ToServiceDto =
        s => new ServiceDto(s.Id, s.Name, s.Description, s.DurationMinutes, s.Price, s.IsActive);

    private static readonly System.Linq.Expressions.Expression<Func<StaffMember, StaffDto>> ToStaffDto =
        s => new StaffDto(
            s.Id,
            s.DisplayName,
            s.Bio,
            s.IsActive,
            // Links to inactive services stay in the database but are not exposed.
            s.Services.Where(service => service.IsActive).OrderBy(service => service.Name).Select(service => service.Id).ToList());
}
