using Catalog.Infrastructure.Persistence.Seed;

namespace Catalog.Tests.Infrastructure;

public sealed class CatalogSeedDataTests
{
    [Fact]
    public void SeedData_HasExpectedCountsAndUniqueIds()
    {
        Assert.Equal(8, CatalogSeedData.Services.Count);
        Assert.Equal(4, CatalogSeedData.Staff.Count);
        Assert.Equal(CatalogSeedData.Services.Count, CatalogSeedData.Services.Select(s => s.Id).Distinct().Count());
        Assert.Equal(CatalogSeedData.Staff.Count, CatalogSeedData.Staff.Select(s => s.Id).Distinct().Count());
    }

    [Fact]
    public void StaffServices_ReferenceExistingRows_AndEveryStaffMemberHasAService()
    {
        var serviceIds = CatalogSeedData.Services.Select(s => s.Id).ToHashSet();
        var staffIds = CatalogSeedData.Staff.Select(s => s.Id).ToHashSet();
        var links = CatalogSeedData.StaffServices
            .Cast<IReadOnlyDictionary<string, object>>()
            .Select(row => (StaffId: (Guid)row["StaffId"], ServiceId: (Guid)row["ServiceId"]))
            .ToList();

        Assert.All(links, link => Assert.Contains(link.StaffId, staffIds));
        Assert.All(links, link => Assert.Contains(link.ServiceId, serviceIds));
        Assert.Equal(links.Count, links.Distinct().Count());
        Assert.All(staffIds, id => Assert.Contains(links, link => link.StaffId == id));
    }
}
