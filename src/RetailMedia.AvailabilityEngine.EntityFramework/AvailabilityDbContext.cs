using Microsoft.EntityFrameworkCore;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.EntityFramework.Configurations;

namespace RetailMedia.AvailabilityEngine.EntityFramework;

public class AvailabilityDbContext : DbContext
{
    private readonly ITenantContext? _tenantContext;

    public AvailabilityDbContext(DbContextOptions<AvailabilityDbContext> options, ITenantContext? tenantContext = null)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();
    public DbSet<Store> Stores => Set<Store>();
    public DbSet<StoreHierarchyNode> StoreHierarchyNodes => Set<StoreHierarchyNode>();
    public DbSet<PlacementType> PlacementTypes => Set<PlacementType>();
    public DbSet<PlacementVariant> PlacementVariants => Set<PlacementVariant>();
    public DbSet<Placement> Placements => Set<Placement>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<BookingConflict> BookingConflicts => Set<BookingConflict>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new TenantConfiguration());
        modelBuilder.ApplyConfiguration(new ApiKeyConfiguration());
        modelBuilder.ApplyConfiguration(new StoreConfiguration());
        modelBuilder.ApplyConfiguration(new StoreHierarchyNodeConfiguration());
        modelBuilder.ApplyConfiguration(new PlacementTypeConfiguration());
        modelBuilder.ApplyConfiguration(new PlacementVariantConfiguration());
        modelBuilder.ApplyConfiguration(new PlacementConfiguration());
        modelBuilder.ApplyConfiguration(new BookingConfiguration());
        modelBuilder.ApplyConfiguration(new BookingConflictConfiguration());

        if (_tenantContext != null)
        {
            var tenantId = _tenantContext.TenantId;
            modelBuilder.Entity<ApiKey>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<Store>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<StoreHierarchyNode>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<PlacementType>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<PlacementVariant>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<Placement>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<Booking>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
            modelBuilder.Entity<BookingConflict>().HasQueryFilter(e => e.TenantId == tenantId && !e.IsDeleted);
        }

        base.OnModelCreating(modelBuilder);
    }

    public override int SaveChanges()
    {
        UpdateAuditFields();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateAuditFields();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateAuditFields()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
                if (_tenantContext != null && entry.Entity.TenantId == Guid.Empty)
                    entry.Entity.TenantId = _tenantContext.TenantId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
