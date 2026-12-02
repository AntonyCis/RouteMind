using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Routing;
using RouteMind.Domain.ValueObjects;
using Xunit;

namespace RouteMind.Domain.UnitTests;

public class RoutePlanTests
{
    [Fact]
    public void AssignResources_ShouldSetVehicleDriverAndScheduledStatus()
    {
        var tenantId = Guid.NewGuid();
        var vehicleId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var plan = new RoutePlan(tenantId, "Ruta Norte", DateTime.UtcNow);

        plan.AssignResources(vehicleId, driverId);

        Assert.Equal(vehicleId, plan.VehicleId);
        Assert.Equal(driverId, plan.DriverId);
        Assert.Equal(RouteStatus.Scheduled, plan.Status);
    }

    [Theory]
    [InlineData(RouteStatus.InProgress)]
    [InlineData(RouteStatus.Completed)]
    [InlineData(RouteStatus.Cancelled)]
    public void UpdateStatus_ShouldChangeStatusAndUpdateTimestamp(RouteStatus nextStatus)
    {
        var plan = new RoutePlan(Guid.NewGuid(), "Ruta Sur", DateTime.UtcNow);

        plan.UpdateStatus(nextStatus);

        Assert.Equal(nextStatus, plan.Status);
        Assert.NotNull(plan.UpdatedAtUtc);
    }

    [Fact]
    public void RouteStop_CompleteDelivery_ShouldSetDeliveredStatusAndProof()
    {
        var tenantId = Guid.NewGuid();
        var planId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var stop = new RouteStop(tenantId, planId, orderId, 1, new Coordinates(-12.0464, -77.0428));
        var proof = new DeliveryProof("https://s3/sig.png", "https://s3/photo.jpg", "Entregado en portería", DateTime.UtcNow);

        stop.CompleteDelivery(proof);

        Assert.Equal(OrderStatus.Delivered, stop.Status);
        Assert.NotNull(stop.Proof);
        Assert.Equal("Entregado en portería", stop.Proof!.Notes);
    }
}
