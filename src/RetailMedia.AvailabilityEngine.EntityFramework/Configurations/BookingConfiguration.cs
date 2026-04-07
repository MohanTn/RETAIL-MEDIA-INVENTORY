using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.PlacementId).IsRequired();
        builder.Property(e => e.CampaignId).IsRequired().HasMaxLength(200);
        builder.Property(e => e.AdvertiserName).IsRequired().HasMaxLength(500);
        builder.Property(e => e.IdempotencyKey).HasMaxLength(200);
        builder.Property(e => e.Status).HasConversion<string>();
        builder.Property(e => e.Metadata).HasColumnType("text");

        builder.OwnsOne(e => e.DateRange, dr =>
        {
            dr.Property(p => p.StartDate).HasColumnName("StartDate").IsRequired();
            dr.Property(p => p.EndDate).HasColumnName("EndDate").IsRequired();
            // Critical composite index for date-range overlap queries (within the owned entity builder)
            dr.HasIndex(nameof(DateRange.StartDate), nameof(DateRange.EndDate)).HasDatabaseName("IX_Bookings_DateRange");
        });

        // Critical composite index for tenant+placement+status queries
        builder.HasIndex(e => new { e.TenantId, e.PlacementId, e.Status }).HasDatabaseName("IX_Bookings_TenantPlacementStatus");
        builder.HasIndex(e => e.IdempotencyKey).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");

        builder.HasOne(e => e.Placement).WithMany(e => e.Bookings).HasForeignKey(e => e.PlacementId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class BookingConflictConfiguration : IEntityTypeConfiguration<BookingConflict>
{
    public void Configure(EntityTypeBuilder<BookingConflict> builder)
    {
        builder.ToTable("BookingConflicts");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.TenantId).IsRequired();

        builder.OwnsOne(e => e.OverlapPeriod, dr =>
        {
            dr.Property(p => p.StartDate).HasColumnName("OverlapStart").IsRequired();
            dr.Property(p => p.EndDate).HasColumnName("OverlapEnd").IsRequired();
        });

        builder.HasOne(e => e.AttemptedBooking).WithMany().HasForeignKey(e => e.AttemptedBookingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.ConflictingBooking).WithMany(e => e.Conflicts).HasForeignKey(e => e.ConflictingBookingId).OnDelete(DeleteBehavior.Restrict);
    }
}
