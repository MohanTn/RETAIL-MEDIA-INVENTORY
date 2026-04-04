using FluentAssertions;
using RetailMedia.AvailabilityEngine.Core.Domain.ValueObjects;

namespace RetailMedia.AvailabilityEngine.Tests.Unit.Domain;

public class GridPositionTests
{
    [Fact]
    public void Constructor_ValidValues_CreatesGridPosition()
    {
        var gp = new GridPosition(0, 0, 3, 2);
        gp.X.Should().Be(0);
        gp.Y.Should().Be(0);
        gp.Width.Should().Be(3);
        gp.Height.Should().Be(2);
    }

    [Theory]
    [InlineData(-1, 0, 1, 1, "x")]
    [InlineData(0, -1, 1, 1, "y")]
    [InlineData(0, 0, 0, 1, "width")]
    [InlineData(0, 0, 1, 0, "height")]
    [InlineData(0, 0, -1, 1, "width")]
    [InlineData(0, 0, 1, -1, "height")]
    public void Constructor_NegativeOrZeroValues_ThrowsArgumentOutOfRangeException(int x, int y, int w, int h, string param)
    {
        var act = () => new GridPosition(x, y, w, h);
        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName(param);
    }

    [Fact]
    public void Equality_SameValues_AreEqual()
    {
        var a = new GridPosition(1, 2, 3, 4);
        var b = new GridPosition(1, 2, 3, 4);
        a.Should().Be(b);
    }
}
