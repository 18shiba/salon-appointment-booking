namespace Catalog.Application.Staff;

/// <summary>A staff member as returned by the API, with the ids of the services they perform.</summary>
public sealed record StaffDto(
    Guid Id,
    string DisplayName,
    string? Bio,
    bool IsActive,
    IReadOnlyList<Guid> ServiceIds);
