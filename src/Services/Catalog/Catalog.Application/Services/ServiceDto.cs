namespace Catalog.Application.Services;

/// <summary>A salon service as returned by the API. Price is in INR.</summary>
public sealed record ServiceDto(
    Guid Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive);
