using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

public class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.ToTable("ApiKeys");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.KeyHash).IsRequired().HasMaxLength(256);
        builder.Property(e => e.KeySalt).IsRequired().HasMaxLength(128);
        builder.Property(e => e.KeyPrefix).IsRequired().HasMaxLength(20);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Scopes).HasConversion(
            v => string.Join(',', v),
            v => v.Split(',', StringSplitOptions.RemoveEmptyEntries),
            new ValueComparer<string[]>(
                (a, b) => a != null && b != null && a.SequenceEqual(b),
                a => a.Aggregate(0, (acc, s) => HashCode.Combine(acc, s.GetHashCode())),
                a => a.ToArray()));
        builder.HasIndex(e => e.KeyPrefix);
        builder.HasIndex(e => e.TenantId);
    }
}
