using Catalog.Application.Abstractions;
using Catalog.Application.Common;
using Catalog.Application.Services;
using Catalog.Application.Staff;
using Catalog.Domain.Common;
using Catalog.Domain.Services;
using Catalog.Domain.Staff;
using Catalog.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Infrastructure.Commands;

internal sealed class CatalogCommands(CatalogDbContext db, ICatalogQueries queries) : ICatalogCommands
{
    // SQL Server error numbers for unique index / unique constraint violations.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task<ServiceDto> CreateServiceAsync(SaveServiceRequest request, CancellationToken cancellationToken)
    {
        var service = SalonService.Create(Guid.NewGuid(), request.Name, request.Description, request.DurationMinutes, request.Price);
        await EnsureServiceNameIsFreeAsync(service.Name, service.Id, cancellationToken);

        db.Services.Add(service);
        await SaveServiceChangesAsync(service.Name, cancellationToken);

        return (await queries.GetServiceAsync(service.Id, cancellationToken))!;
    }

    public async Task<ServiceDto?> UpdateServiceAsync(Guid id, SaveServiceRequest request, CancellationToken cancellationToken)
    {
        var service = await db.Services.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (service is null)
        {
            return null;
        }

        service.Update(request.Name, request.Description, request.DurationMinutes, request.Price);
        await EnsureServiceNameIsFreeAsync(service.Name, service.Id, cancellationToken);
        await SaveServiceChangesAsync(service.Name, cancellationToken);

        return await queries.GetServiceAsync(id, cancellationToken);
    }

    public async Task<bool> DeactivateServiceAsync(Guid id, CancellationToken cancellationToken)
    {
        var service = await db.Services.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (service is null)
        {
            return false;
        }

        service.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<StaffDto> CreateStaffAsync(SaveStaffRequest request, CancellationToken cancellationToken)
    {
        var staff = StaffMember.Create(Guid.NewGuid(), request.DisplayName, request.Bio);

        db.Staff.Add(staff);
        await db.SaveChangesAsync(cancellationToken);

        return (await queries.GetStaffMemberAsync(staff.Id, cancellationToken))!;
    }

    public async Task<StaffDto?> UpdateStaffAsync(Guid id, SaveStaffRequest request, CancellationToken cancellationToken)
    {
        var staff = await db.Staff.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (staff is null)
        {
            return null;
        }

        staff.Update(request.DisplayName, request.Bio);
        await db.SaveChangesAsync(cancellationToken);

        return await queries.GetStaffMemberAsync(id, cancellationToken);
    }

    public async Task<StaffDto?> AssignStaffServicesAsync(Guid id, AssignStaffServicesRequest request, CancellationToken cancellationToken)
    {
        var staff = await db.Staff
            .Include(s => s.Services)
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (staff is null)
        {
            return null;
        }

        var requestedIds = request.ServiceIds.Distinct().ToList();
        var services = await db.Services
            .Where(s => requestedIds.Contains(s.Id))
            .ToListAsync(cancellationToken);

        var unknownIds = requestedIds.Except(services.Select(s => s.Id)).ToList();
        if (unknownIds.Count > 0)
        {
            throw new DomainException($"Unknown service id(s): {string.Join(", ", unknownIds)}.");
        }

        staff.AssignServices(services);
        await db.SaveChangesAsync(cancellationToken);

        return await queries.GetStaffMemberAsync(id, cancellationToken);
    }

    public async Task<bool> DeactivateStaffAsync(Guid id, CancellationToken cancellationToken)
    {
        var staff = await db.Staff.SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (staff is null)
        {
            return false;
        }

        staff.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureServiceNameIsFreeAsync(string name, Guid id, CancellationToken cancellationToken)
    {
        // The database collation is case-insensitive, so "facial" and "Facial" count as the same name.
        if (await db.Services.AnyAsync(s => s.Name == name && s.Id != id, cancellationToken))
        {
            throw new ConflictException($"A service named '{name}' already exists.");
        }
    }

    private async Task SaveServiceChangesAsync(string name, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // A concurrent request took the name between our check and the save.
            throw new ConflictException($"A service named '{name}' already exists.");
        }
    }
}
