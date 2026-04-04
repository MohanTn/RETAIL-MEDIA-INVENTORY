using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

public class StoreConfiguration : IEntityTypeConfiguration<Store>
{
    public void Configure(EntityTypeBuilder<Store> builder)
    {
        builder.ToTable("Stores");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ExternalId).HasMaxLength(200);
        builder.Property(e => e.Metadata).HasColumnType("text");
        builder.HasIndex(e => new { e.TenantId, e.ExternalId });

        builder.HasMany(e => e.HierarchyNodes).WithOne(e => e.Store).HasForeignKey(e => e.StoreId).OnDelete(DeleteBehavior.Cascade);
    }
}
