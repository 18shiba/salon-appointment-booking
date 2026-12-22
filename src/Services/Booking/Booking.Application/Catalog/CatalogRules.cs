using Booking.Domain.Common;

namespace Booking.Application.Catalog;

/// <summary>
/// Rule R6 on Catalog data: the service and staff member must be active, and the staff member
/// must perform the service. Shared by availability and booking. Callers handle "doesn't exist".
/// </summary>
public static class CatalogRules
{
    public static void EnsureBookable(CatalogService service)
    {
        if (!service.IsActive)
        {
            throw new DomainException($"Service '{service.Name}' is not available for booking.");
        }
    }

    public static void EnsureCanPerform(CatalogStaff staff, CatalogService service)
    {
        if (!staff.IsActive)
        {
            throw new DomainException($"Staff member '{staff.DisplayName}' is not available for booking.");
        }

        if (!staff.ServiceIds.Contains(service.Id))
        {
            throw new DomainException($"Staff member '{staff.DisplayName}' does not perform '{service.Name}'.");
        }
    }
}
