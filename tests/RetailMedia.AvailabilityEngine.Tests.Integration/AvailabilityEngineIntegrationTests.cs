using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RetailMedia.AvailabilityEngine.Core.Domain.Entities;
using RetailMedia.AvailabilityEngine.Core.Domain.Exceptions;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;
using RetailMedia.AvailabilityEngine.EntityFramework;
using RetailMedia.AvailabilityEngine.EntityFramework.Services;
using RetailMedia.AvailabilityEngine.Tests.Integration.Infrastructure;

namespace RetailMedia.AvailabilityEngine.Tests.Integration;

public class AvailabilityEngineIntegrationTests : IClassFixture<TestWebAppFactory>, IDisposable
{
    private readonly TestWebAppFactory _factory;
    private readonly IServiceScope _scope;
    private readonly AvailabilityDbContext _db;
    private readonly TenantContext _tenantContext;
    private readonly IAvailabilityEngine _engine;

    public AvailabilityEngineIntegrationTests(TestWebAppFactory factory)
    {
        _factory = factory;
        _scope = factory.Services.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<AvailabilityDbContext>();
        _tenantContext = _scope.ServiceProvider.GetRequiredService<TenantContext>();
        _engine = _scope.ServiceProvider.GetRequiredService<IAvailabilityEngine>();
    }

    [Fact]
    public async Task GetAvailability_NoBookings_ReturnsAvailable()
    {
        var (tenantId, placementId) = await SeedPlacementAsync(maxConcurrent: 1);
        _tenantContext.Initialize(tenantId, new[] { "read:availability" });

        var dateRange = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        var result = await _engine.GetAvailabilityAsync(placementId, dateRange);

        result.Status.Should().Be(AvailabilityStatus.Available);
        result.RemainingCapacity.Should().Be(1);
    }

    [Fact]
    public async Task GetAvailability_FullyBooked_ReturnsFullyBooked()
    {
        var (tenantId, placementId) = await SeedPlacementAsync(maxConcurrent: 1);
        _tenantContext.Initialize(tenantId, new[] { "read:availability", "write:bookings" });

        var dateRange = new DateRange(new DateOnly(2024, 3, 1), new DateOnly(2024, 3, 31));

        // Create a booking that fills capacity
        _db.Bookings.Add(new Booking
        {
            TenantId = tenantId,
            PlacementId = placementId,
            DateRange = dateRange,
            CampaignId = "CAM001",
            AdvertiserName = "Test Advertiser",
            Status = BookingStatus.Active
        });
        await _db.SaveChangesAsync();

        var result = await _engine.GetAvailabilityAsync(placementId, dateRange);
        result.Status.Should().Be(AvailabilityStatus.FullyBooked);
        result.RemainingCapacity.Should().Be(0);
    }

    [Fact]
    public async Task TenantIsolation_DifferentTenant_CannotSeeOtherPlacement()
    {
        var (tenantId1, placementId1) = await SeedPlacementAsync(maxConcurrent: 1);
        var tenantId2 = Guid.NewGuid();
        _tenantContext.Initialize(tenantId2, new[] { "read:availability" });

        var dateRange = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        var act = async () => await _engine.GetAvailabilityAsync(placementId1, dateRange);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task BulkAvailability_MultiPlacements_ReturnsSingleRoundTrip()
    {
        var (tenantId, p1) = await SeedPlacementAsync(maxConcurrent: 2);
        var (_, p2) = await SeedPlacementAsync(maxConcurrent: 1, existingTenantId: tenantId);
        _tenantContext.Initialize(tenantId, new[] { "read:availability" });

        var dateRange = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        var results = await _engine.GetBulkAvailabilityAsync(new[] { p1, p2 }, dateRange);

        results.Should().HaveCount(2);
        results.Should().AllSatisfy(r => r.Status.Should().Be(AvailabilityStatus.Available));
    }

    private async Task<(Guid TenantId, Guid PlacementId)> SeedPlacementAsync(int maxConcurrent = 1, Guid? existingTenantId = null)
    {
        var tenantId = existingTenantId ?? Guid.NewGuid();

        if (!existingTenantId.HasValue)
        {
            var tenant = new Tenant { Id = tenantId, TenantId = tenantId, Name = "Test Tenant", Slug = $"tenant-{tenantId:N}" };
            _db.Tenants.Add(tenant);
        }

        var store = new Store { TenantId = tenantId, Name = "Test Store", ExternalId = Guid.NewGuid().ToString() };
        _db.Stores.Add(store);

        var node = new StoreHierarchyNode { TenantId = tenantId, StoreId = store.Id, Name = "Category", MaterialisedPath = "/Category", Depth = 1 };
        _db.StoreHierarchyNodes.Add(node);

        var type = new PlacementType { TenantId = tenantId, MachineName = $"banner_{Guid.NewGuid():N}", DisplayName = "Banner" };
        _db.PlacementTypes.Add(type);

        var variant = new PlacementVariant { TenantId = tenantId, PlacementTypeId = type.Id, MachineName = $"standard_{Guid.NewGuid():N}", DisplayName = "Standard" };
        _db.PlacementVariants.Add(variant);

        var placement = new Placement { TenantId = tenantId, StoreHierarchyNodeId = node.Id, PlacementVariantId = variant.Id, Name = "Test Placement", MaxConcurrentBookings = maxConcurrent };
        _db.Placements.Add(placement);

        await _db.SaveChangesAsync();
        return (tenantId, placement.Id);
    }

    public void Dispose() => _scope.Dispose();
}
