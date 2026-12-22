using Catalog.Domain.Services;
using Catalog.Domain.Staff;
using Catalog.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

internal sealed class StaffMemberConfiguration : IEntityTypeConfiguration<StaffMember>
{
    public void Configure(EntityTypeBuilder<StaffMember> builder)
    {
        builder.ToTable("Staff");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.DisplayName)
            .HasMaxLength(StaffMember.DisplayNameMaxLength)
            .IsRequired();

        builder.Property(s => s.Bio)
            .HasMaxLength(StaffMember.BioMaxLength);

        builder.Property(s => s.IsActive).IsRequired();

        // Many-to-many: which services each staff member performs.
        builder.HasMany(s => s.Services)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "StaffServices",
                right => right.HasOne<SalonService>().WithMany().HasForeignKey("ServiceId"),
                left => left.HasOne<StaffMember>().WithMany().HasForeignKey("StaffId"),
                join =>
                {
                    join.ToTable("StaffServices");
                    join.HasKey("StaffId", "ServiceId");
                    join.HasData(CatalogSeedData.StaffServices);
                });

        builder.Navigation(s => s.Services)
            .HasField("_services")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasData(CatalogSeedData.Staff);
    }
}
