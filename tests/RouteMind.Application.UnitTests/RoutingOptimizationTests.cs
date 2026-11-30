using RouteMind.Application.Modules.Routing.Services;
using RouteMind.Domain.ValueObjects;
using Xunit;

namespace RouteMind.Application.UnitTests;

public class RoutingOptimizationTests
{
    private readonly NearestNeighbor2OptOptimizer _optimizer = new();

    [Fact]
    public void CalculateDistanceKm_ShouldReturnAccurateDistance()
    {
        // Plaza Mayor Lima -> Parque Kennedy Miraflores (~ 8.5 a 9.5 km en línea recta)
        var limaCentro = new Coordinates(-12.0464, -77.0428);
        var miraflores = new Coordinates(-12.1215, -77.0298);

        var distance = NearestNeighbor2OptOptimizer.CalculateDistanceKm(limaCentro, miraflores);

        Assert.InRange(distance, 8.0, 9.5);
    }

    [Fact]
    public void Optimize_WithSingleTarget_ShouldReturnValidRoundTrip()
    {
        var depot = new Coordinates(-12.0464, -77.0428);
        var targets = new List<DeliveryTarget>
        {
            new(Guid.NewGuid(), new Coordinates(-12.0800, -77.0500), 5.0, 0.1)
        };

        var result = _optimizer.Optimize(depot, targets);

        Assert.Single(result.OrderedTargets);
        Assert.True(result.TotalDistanceKm > 0);
        Assert.True(result.EstimatedDurationMinutes > 0);
    }

    [Fact]
    public void Optimize_WithMultipleTargets_ShouldOrderStopsSequentially()
    {
        var depot = new Coordinates(-12.0464, -77.0428); // Centro
        var stop1 = new DeliveryTarget(Guid.NewGuid(), new Coordinates(-12.0600, -77.0450), 10, 0.1); // Cerca del centro
        var stop2 = new DeliveryTarget(Guid.NewGuid(), new Coordinates(-12.0900, -77.0350), 10, 0.1); // San Isidro
        var stop3 = new DeliveryTarget(Guid.NewGuid(), new Coordinates(-12.1215, -77.0298), 10, 0.1); // Miraflores (más lejos)

        // Enviamos las paradas en orden invertido (la más lejana primero)
        var targets = new List<DeliveryTarget> { stop3, stop2, stop1 };

        var result = _optimizer.Optimize(depot, targets);

        Assert.Equal(3, result.OrderedTargets.Count);
        // Debe ordenar la más cercana primero: stop1
        Assert.Equal(stop1.OrderId, result.OrderedTargets[0].OrderId);
        Assert.True(result.TotalDistanceKm > 0);
    }
}
