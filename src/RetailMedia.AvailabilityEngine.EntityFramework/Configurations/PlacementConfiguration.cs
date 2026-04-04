using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

public class PlacementConfiguration : IEntityTypeConfiguration<Placement>
{
    public void Configure(EntityTypeBuilder<Placement> builder)
    {
        builder.ToTable("Placements");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.ExternalId).HasMaxLength(200);
        builder.Property(e => e.Metadata).HasColumnType("text");

        builder.OwnsOne(e => e.GridPosition, gp =>
        {
            gp.Property(p => p.X).HasColumnName("GridX");
            gp.Property(p => p.Y).HasColumnName("GridY");
            gp.Property(p => p.Width).HasColumnName("GridWidth");
            gp.Property(p => p.Height).HasColumnName("GridHeight");
        });

        builder.HasIndex(e => new { e.TenantId, e.StoreHierarchyNodeId });
        builder.HasOne(e => e.Variant).WithMany(e => e.Placements).HasForeignKey(e => e.PlacementVariantId).OnDelete(DeleteBehavior.Restrict);
    }
}
