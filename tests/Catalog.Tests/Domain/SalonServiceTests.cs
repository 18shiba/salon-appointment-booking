using Catalog.Domain.Common;
using Catalog.Domain.Services;

namespace Catalog.Tests.Domain;

public sealed class SalonServiceTests
{
    private static readonly Guid Id = Guid.NewGuid();

    [Fact]
    public void Create_WithValidValues_SetsPropertiesAndIsActive()
    {
        var service = SalonService.Create(Id, "  Men's Cut  ", "  Short cut  ", 30, 500m);

        Assert.Equal(Id, service.Id);
        Assert.Equal("Men's Cut", service.Name);
        Assert.Equal("Short cut", service.Description);
        Assert.Equal(30, service.DurationMinutes);
        Assert.Equal(500m, service.Price);
        Assert.True(service.IsActive);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void Create_WithPositiveMultipleOf30_IsAccepted(int duration)
    {
        var service = SalonService.Create(Id, "Facial", null, duration, 0m);

        Assert.Equal(duration, service.DurationMinutes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    [InlineData(10)]
    [InlineData(45)]
    public void Create_WithInvalidDuration_Throws(int duration)
    {
        Assert.Throws<DomainException>(() => SalonService.Create(Id, "Facial", null, duration, 100m));
    }

    [Fact]
    public void Create_WithNegativePrice_Throws()
    {
        Assert.Throws<DomainException>(() => SalonService.Create(Id, "Facial", null, 60, -1m));
    }

    [Fact]
    public void Create_WithMoreThanTwoDecimalPlaces_Throws()
    {
        Assert.Throws<DomainException>(() => SalonService.Create(Id, "Facial", null, 60, 10.555m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_Throws(string name)
    {
        Assert.Throws<DomainException>(() => SalonService.Create(Id, name, null, 60, 100m));
    }

    [Fact]
    public void Create_WithTooLongName_Throws()
    {
        var name = new string('x', SalonService.NameMaxLength + 1);

        Assert.Throws<DomainException>(() => SalonService.Create(Id, name, null, 60, 100m));
    }

    [Fact]
    public void Create_WithEmptyId_Throws()
    {
        Assert.Throws<DomainException>(() => SalonService.Create(Guid.Empty, "Facial", null, 60, 100m));
    }

    [Fact]
    public void Deactivate_SetsIsActiveFalse()
    {
        var service = SalonService.Create(Id, "Facial", null, 60, 100m);

        service.Deactivate();

        Assert.False(service.IsActive);
    }
}
