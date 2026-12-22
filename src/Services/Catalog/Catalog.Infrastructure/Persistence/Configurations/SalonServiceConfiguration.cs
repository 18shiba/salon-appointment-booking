using Catalog.Domain.Services;
using Catalog.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

internal sealed class SalonServiceConfiguration : IEntityTypeConfiguration<SalonService>
{
    public void Configure(EntityTypeBuilder<SalonService> builder)
    {
        builder.ToTable("Services");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Name)
            .HasMaxLength(SalonService.NameMaxLength)
            .IsRequired();

        builder.HasIndex(s => s.Name).IsUnique();

        builder.Property(s => s.Description)
            .HasMaxLength(SalonService.DescriptionMaxLength);

        builder.Property(s => s.DurationMinutes).IsRequired();

        builder.Property(s => s.Price)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(s => s.IsActive).IsRequired();

        builder.HasData(CatalogSeedData.Services);
    }
}
