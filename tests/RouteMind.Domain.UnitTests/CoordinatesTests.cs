using RouteMind.Domain.ValueObjects;
using Xunit;

namespace RouteMind.Domain.UnitTests;

public class CoordinatesTests
{
    [Fact]
    public void Coordinates_WithValidLatAndLong_ShouldBeCreated()
    {
        // Arrange & Act
        var coords = new Coordinates(-12.0464, -77.0428);

        // Assert
        Assert.Equal(-12.0464, coords.Latitude);
        Assert.Equal(-77.0428, coords.Longitude);
    }

    [Theory]
    [InlineData(-91.0, 0)]
    [InlineData(91.0, 0)]
    public void Coordinates_WithInvalidLatitude_ShouldThrowException(double lat, double lon)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Coordinates(lat, lon));
    }

    [Theory]
    [InlineData(0, -181.0)]
    [InlineData(0, 181.0)]
    public void Coordinates_WithInvalidLongitude_ShouldThrowException(double lat, double lon)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Coordinates(lat, lon));
    }
}
