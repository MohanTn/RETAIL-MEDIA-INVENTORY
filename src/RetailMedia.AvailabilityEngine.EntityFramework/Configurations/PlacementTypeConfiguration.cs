using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

public class PlacementTypeConfiguration : IEntityTypeConfiguration<PlacementType>
{
    public void Configure(EntityTypeBuilder<PlacementType> builder)
    {
        builder.ToTable("PlacementTypes");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.MachineName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.DisplayName).IsRequired().HasMaxLength(200);
        builder.HasIndex(e => new { e.TenantId, e.MachineName }).IsUnique();
        builder.HasMany(e => e.Variants).WithOne(e => e.PlacementType).HasForeignKey(e => e.PlacementTypeId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PlacementVariantConfiguration : IEntityTypeConfiguration<PlacementVariant>
{
    public void Configure(EntityTypeBuilder<PlacementVariant> builder)
    {
        builder.ToTable("PlacementVariants");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.MachineName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.DisplayName).IsRequired().HasMaxLength(200);
        builder.HasIndex(e => new { e.TenantId, e.PlacementTypeId, e.MachineName }).IsUnique();
    }
}
