using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

public class StoreHierarchyNodeConfiguration : IEntityTypeConfiguration<StoreHierarchyNode>
{
    public void Configure(EntityTypeBuilder<StoreHierarchyNode> builder)
    {
        builder.ToTable("StoreHierarchyNodes");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.StoreId).IsRequired();
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.MaterialisedPath).IsRequired().HasMaxLength(2048);

        builder.HasIndex(e => new { e.TenantId, e.StoreId });
        builder.HasIndex(e => new { e.TenantId, e.MaterialisedPath });

        builder.HasOne(e => e.ParentNode).WithMany(e => e.ChildNodes).HasForeignKey(e => e.ParentNodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(e => e.Placements).WithOne(e => e.HierarchyNode).HasForeignKey(e => e.StoreHierarchyNodeId).OnDelete(DeleteBehavior.Restrict);
    }
}
