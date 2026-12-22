using Catalog.Domain.Common;

namespace Catalog.Domain.Services;

/// <summary>A treatment the salon offers, e.g. "Men's Cut".</summary>
public sealed class SalonService
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const int SlotMinutes = 30;
    public const decimal MaxPrice = 99_999_999.99m; // fits decimal(10,2)

    private SalonService()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public int DurationMinutes { get; private set; }

    public decimal Price { get; private set; }

    public bool IsActive { get; private set; }

    public static SalonService Create(Guid id, string name, string? description, int durationMinutes, decimal price)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Service id must not be empty.");
        }

        var service = new SalonService { Id = id, IsActive = true };
        service.Apply(name, description, durationMinutes, price);
        return service;
    }

    public void Update(string name, string? description, int durationMinutes, decimal price) =>
        Apply(name, description, durationMinutes, price);

    public void Deactivate() => IsActive = false;

    private void Apply(string name, string? description, int durationMinutes, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Service name is required.");
        }

        name = name.Trim();
        if (name.Length > NameMaxLength)
        {
            throw new DomainException($"Service name must be at most {NameMaxLength} characters.");
        }

        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (description?.Length > DescriptionMaxLength)
        {
            throw new DomainException($"Service description must be at most {DescriptionMaxLength} characters.");
        }

        if (durationMinutes <= 0 || durationMinutes % SlotMinutes != 0)
        {
            throw new DomainException($"Service duration must be a positive multiple of {SlotMinutes} minutes.");
        }

        if (price < 0 || price > MaxPrice)
        {
            throw new DomainException($"Service price must be between 0 and {MaxPrice}.");
        }

        if (decimal.Round(price, 2) != price)
        {
            throw new DomainException("Service price must have at most 2 decimal places.");
        }

        Name = name;
        Description = description;
        DurationMinutes = durationMinutes;
        Price = price;
    }
}
