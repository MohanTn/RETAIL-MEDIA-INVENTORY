using FluentAssertions;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Tests.Unit.Domain;

public class DateRangeTests
{
    [Fact]
    public void Constructor_ValidRange_CreatesDateRange()
    {
        var start = new DateOnly(2024, 1, 1);
        var end = new DateOnly(2024, 1, 31);
        var range = new DateRange(start, end);
        range.StartDate.Should().Be(start);
        range.EndDate.Should().Be(end);
    }

    [Fact]
    public void Constructor_SameDates_IsValid()
    {
        var date = new DateOnly(2024, 6, 15);
        var range = new DateRange(date, date);
        range.DurationDays.Should().Be(1);
    }

    [Fact]
    public void Constructor_StartAfterEnd_ThrowsArgumentException()
    {
        var start = new DateOnly(2024, 2, 1);
        var end = new DateOnly(2024, 1, 1);
        var act = () => new DateRange(start, end);
        act.Should().Throw<ArgumentException>().WithMessage("*StartDate*");
    }

    [Fact]
    public void Overlaps_OverlappingRanges_ReturnsTrue()
    {
        var a = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        var b = new DateRange(new DateOnly(2024, 1, 15), new DateOnly(2024, 2, 15));
        a.Overlaps(b).Should().BeTrue();
    }

    [Fact]
    public void Overlaps_NonOverlappingRanges_ReturnsFalse()
    {
        var a = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 31));
        var b = new DateRange(new DateOnly(2024, 2, 1), new DateOnly(2024, 2, 28));
        a.Overlaps(b).Should().BeFalse();
    }

    [Fact]
    public void DurationDays_MultiDay_ReturnsCorrectCount()
    {
        var range = new DateRange(new DateOnly(2024, 1, 1), new DateOnly(2024, 1, 7));
        range.DurationDays.Should().Be(7);
    }
}
