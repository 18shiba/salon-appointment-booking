using Catalog.Domain.Common;
using Catalog.Domain.Services;

namespace Catalog.Domain.Staff;

/// <summary>A stylist or therapist, and the services they perform.</summary>
public sealed class StaffMember
{
    public const int DisplayNameMaxLength = 100;
    public const int BioMaxLength = 500;

    private readonly List<SalonService> _services = [];

    private StaffMember()
    {
    }

    public Guid Id { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public string? Bio { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<SalonService> Services => _services.AsReadOnly();

    public static StaffMember Create(Guid id, string displayName, string? bio)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Staff id must not be empty.");
        }

        var staff = new StaffMember { Id = id, IsActive = true };
        staff.Apply(displayName, bio);
        return staff;
    }

    public void Update(string displayName, string? bio) => Apply(displayName, bio);

    public void Deactivate() => IsActive = false;

    /// <summary>Replaces the set of services this staff member performs.</summary>
    public void AssignServices(IEnumerable<SalonService> services)
    {
        var distinct = services.DistinctBy(s => s.Id).ToList();

        var inactive = distinct.FirstOrDefault(s => !s.IsActive);
        if (inactive is not null)
        {
            throw new DomainException($"Service '{inactive.Name}' is inactive and cannot be assigned.");
        }

        _services.Clear();
        _services.AddRange(distinct);
    }

    private void Apply(string displayName, string? bio)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("Staff display name is required.");
        }

        displayName = displayName.Trim();
        if (displayName.Length > DisplayNameMaxLength)
        {
            throw new DomainException($"Staff display name must be at most {DisplayNameMaxLength} characters.");
        }

        bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        if (bio?.Length > BioMaxLength)
        {
            throw new DomainException($"Staff bio must be at most {BioMaxLength} characters.");
        }

        DisplayName = displayName;
        Bio = bio;
    }
}
