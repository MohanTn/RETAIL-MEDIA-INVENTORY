using FluentAssertions;
using NSubstitute;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Repositories;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.Core.Models;
using RetailMedia.AvailabilityEngine.EntityFramework.Services;

namespace RetailMedia.AvailabilityEngine.Tests.Unit.Services;

public class AvailabilityEngineTests
{
    private readonly IAvailabilityQueryStrategy _strategy = Substitute.For<IAvailabilityQueryStrategy>();
    private readonly ITenantContext _tenantContext = Substitute.For<ITenantContext>();
    private readonly AvailabilityEngineService _sut;

    public AvailabilityEngineTests()
    {
        _tenantContext.TenantId.Returns(Guid.NewGuid());
        _sut = new AvailabilityEngineService(_strategy, _tenantContext);
    }

    [Fact]
    public async Task GetAvailabilityAsync_PlacementNotFound_ThrowsKeyNotFoundException()
    {
        var placementId = Guid.NewGuid();
        var dateRange = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        _strategy.QuerySingleAsync(Arg.Any<Guid>(), placementId, dateRange, Arg.Any<CancellationToken>())
            .Returns((PlacementAvailabilityData?)null);

        var act = async () => await _sut.GetAvailabilityAsync(placementId, dateRange);
        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Theory]
    [InlineData(0, 1, AvailabilityStatus.Available)]
    [InlineData(1, 2, AvailabilityStatus.PartiallyBooked)]
    [InlineData(2, 2, AvailabilityStatus.FullyBooked)]
    public async Task GetAvailabilityAsync_VariousBookingCounts_ReturnsCorrectStatus(int booked, int maxConcurrent, AvailabilityStatus expectedStatus)
    {
        var placementId = Guid.NewGuid();
        var dateRange = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        _strategy.QuerySingleAsync(Arg.Any<Guid>(), placementId, dateRange, Arg.Any<CancellationToken>())
            .Returns(new PlacementAvailabilityData { PlacementId = placementId, MaxConcurrentBookings = maxConcurrent, OverlappingBookingCount = booked });

        var result = await _sut.GetAvailabilityAsync(placementId, dateRange);
        result.Status.Should().Be(expectedStatus);
        result.RemainingCapacity.Should().Be(maxConcurrent - booked);
    }

    [Fact]
    public async Task GetBulkAvailabilityAsync_MultiPlacements_ReturnsAllResults()
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };
        var dateRange = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        var data = ids.Select(id => new PlacementAvailabilityData { PlacementId = id, MaxConcurrentBookings = 1, OverlappingBookingCount = 0 }).ToList();
        _strategy.QueryBulkAsync(Arg.Any<Guid>(), ids, dateRange, Arg.Any<CancellationToken>())
            .Returns(data);

        var results = await _sut.GetBulkAvailabilityAsync(ids, dateRange);
        results.Should().HaveCount(3);
        results.Should().AllSatisfy(r => r.Status.Should().Be(AvailabilityStatus.Available));
    }
}
