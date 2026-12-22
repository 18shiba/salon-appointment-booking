using Catalog.Domain.Common;
using Catalog.Domain.Services;
using Catalog.Domain.Staff;

namespace Catalog.Tests.Domain;

public sealed class StaffMemberTests
{
    [Fact]
    public void Create_WithValidValues_SetsPropertiesAndIsActive()
    {
        var id = Guid.NewGuid();

        var staff = StaffMember.Create(id, "  Avery Lane  ", null);

        Assert.Equal(id, staff.Id);
        Assert.Equal("Avery Lane", staff.DisplayName);
        Assert.Null(staff.Bio);
        Assert.True(staff.IsActive);
        Assert.Empty(staff.Services);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => StaffMember.Create(Guid.NewGuid(), name, null));
    }

    [Fact]
    public void AssignServices_ReplacesExistingAndRemovesDuplicates()
    {
        var staff = StaffMember.Create(Guid.NewGuid(), "Avery Lane", null);
        var cut = NewService("Cut");
        var colour = NewService("Colour");
        var facial = NewService("Facial");
        staff.AssignServices([cut]);

        staff.AssignServices([colour, facial, colour]);

        Assert.Equal(2, staff.Services.Count);
        Assert.DoesNotContain(cut, staff.Services);
        Assert.Contains(colour, staff.Services);
        Assert.Contains(facial, staff.Services);
    }

    [Fact]
    public void AssignServices_WithInactiveService_ThrowsAndKeepsExisting()
    {
        var staff = StaffMember.Create(Guid.NewGuid(), "Avery Lane", null);
        var cut = NewService("Cut");
        var inactive = NewService("Old Service");
        inactive.Deactivate();
        staff.AssignServices([cut]);

        Assert.Throws<DomainException>(() => staff.AssignServices([inactive]));
        Assert.Single(staff.Services, cut);
    }

    [Fact]
    public void Deactivate_SetsIsActiveFalse()
    {
        var staff = StaffMember.Create(Guid.NewGuid(), "Avery Lane", null);

        staff.Deactivate();

        Assert.False(staff.IsActive);
    }

    private static SalonService NewService(string name) =>
        SalonService.Create(Guid.NewGuid(), name, null, 60, 100m);
}
