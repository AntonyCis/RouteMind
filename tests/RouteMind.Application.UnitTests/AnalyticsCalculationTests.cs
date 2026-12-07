using RouteMind.Application.Modules.Analytics.Services;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Fleet;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.Modules.Routing;
using RouteMind.Domain.ValueObjects;
using Xunit;

namespace RouteMind.Application.UnitTests;

public class AnalyticsCalculationTests
{
    [Fact]
    public void ComputeMetrics_WithEmptyCollections_ShouldReturnZeroMetrics()
    {
        var metrics = AnalyticsService.ComputeMetrics(
            Array.Empty<DeliveryOrder>(),
            Array.Empty<RoutePlan>(),
            Array.Empty<Vehicle>(),
            Array.Empty<Driver>()
        );

        Assert.Equal(0, metrics.TotalOrders);
        Assert.Equal(0.0, metrics.DeliveryCompletionRatePercent);
        Assert.Equal(0, metrics.TotalRoutes);
        Assert.Equal(0.0, metrics.AverageWeightUtilizationPercent);
    }

    [Fact]
    public void ComputeMetrics_ShouldCalculateCompletionRateCapacityAndDriverPerformance()
    {
        var tenantId = Guid.NewGuid();
        var vehicle = new Vehicle(tenantId, "ABC-123", "Sprinter", 1000, 10);
        var driver = new Driver(tenantId, "Carlos", "Gómez", "+51999999999", "Q-12345");

        var ord1 = new DeliveryOrder(tenantId, "ORD-1", "Cliente 1", "111", "Dir 1", new Coordinates(-12.05, -77.04), 300, 3);
        ord1.UpdateStatus(OrderStatus.Delivered);

        var ord2 = new DeliveryOrder(tenantId, "ORD-2", "Cliente 2", "222", "Dir 2", new Coordinates(-12.06, -77.05), 200, 2);
        ord2.UpdateStatus(OrderStatus.Assigned);

        var route = new RoutePlan(tenantId, "Ruta Centro", DateTime.UtcNow);
        route.AssignResources(vehicle.Id, driver.Id);
        route.SetEstimations(15.5, 45);
        route.UpdateStatus(RouteStatus.InProgress);

        var stop1 = new RouteStop(tenantId, route.Id, ord1.Id, 1, ord1.Location);
        stop1.CompleteDelivery(new DeliveryProof(null, null, "OK", DateTime.UtcNow));
        var stop2 = new RouteStop(tenantId, route.Id, ord2.Id, 2, ord2.Location);

        route.AddStop(stop1);
        route.AddStop(stop2);

        var metrics = AnalyticsService.ComputeMetrics(
            new[] { ord1, ord2 },
            new[] { route },
            new[] { vehicle },
            new[] { driver }
        );

        Assert.Equal(2, metrics.TotalOrders);
        Assert.Equal(1, metrics.DeliveredOrders);
        Assert.Equal(50.0, metrics.DeliveryCompletionRatePercent);
        Assert.Equal(15.5, metrics.TotalEstimatedDistanceKm);
        Assert.Equal(50.0, metrics.AverageWeightUtilizationPercent); // 500kg / 1000kg = 50%
        Assert.Equal(50.0, metrics.AverageVolumeUtilizationPercent); // 5m3 / 10m3 = 50%

        Assert.Single(metrics.DriverPerformance);
        Assert.Equal(1, metrics.DriverPerformance[0].TotalDeliveriesCompleted);
        Assert.Equal(50.0, metrics.DriverPerformance[0].CompletionRatePercent);

        Assert.Single(metrics.VehicleUtilization);
        Assert.Equal(50.0, metrics.VehicleUtilization[0].AverageWeightUtilizationPercent);
    }
}
