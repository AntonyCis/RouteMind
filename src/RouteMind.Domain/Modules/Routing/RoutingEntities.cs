using RouteMind.Domain.Common;
using RouteMind.Domain.Enums;
using RouteMind.Domain.ValueObjects;

namespace RouteMind.Domain.Modules.Routing;

public class RoutePlan : BaseEntity, IMultiTenantEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; private set; } = string.Empty;
    public Guid? VehicleId { get; private set; }
    public Guid? DriverId { get; private set; }
    public DateTime ScheduledDateUtc { get; private set; }
    public RouteStatus Status { get; private set; } = RouteStatus.Draft;
    
    public double TotalEstimatedDistanceKm { get; private set; }
    public double TotalEstimatedDurationMinutes { get; private set; }

    private readonly List<RouteStop> _stops = new();
    public IReadOnlyCollection<RouteStop> Stops => _stops.AsReadOnly();

    private RoutePlan() { }

    public RoutePlan(Guid tenantId, string name, DateTime scheduledDateUtc)
    {
        TenantId = tenantId;
        Name = name;
        ScheduledDateUtc = scheduledDateUtc;
    }

    public void AssignResources(Guid vehicleId, Guid driverId)
    {
        VehicleId = vehicleId;
        DriverId = driverId;
        Status = RouteStatus.Scheduled;
        MarkAsUpdated();
    }

    public void SetEstimations(double distanceKm, double durationMinutes)
    {
        TotalEstimatedDistanceKm = distanceKm;
        TotalEstimatedDurationMinutes = durationMinutes;
        MarkAsUpdated();
    }

    public void UpdateStatus(RouteStatus newStatus)
    {
        Status = newStatus;
        MarkAsUpdated();
    }

    public void AddStop(RouteStop stop)
    {
        _stops.Add(stop);
    }
}

public class RouteStop : BaseEntity, IMultiTenantEntity
{
    public Guid TenantId { get; set; }
    public Guid RoutePlanId { get; private set; }
    public Guid DeliveryOrderId { get; private set; }
    public int Sequence { get; private set; }
    public Coordinates Location { get; private set; } = default!;
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;
    public DeliveryProof? Proof { get; private set; }

    private RouteStop() { }

    public RouteStop(Guid tenantId, Guid routePlanId, Guid deliveryOrderId, int sequence, Coordinates location)
    {
        TenantId = tenantId;
        RoutePlanId = routePlanId;
        DeliveryOrderId = deliveryOrderId;
        Sequence = sequence;
        Location = location;
    }

    public void CompleteDelivery(DeliveryProof proof)
    {
        Status = OrderStatus.Delivered;
        Proof = proof;
        MarkAsUpdated();
    }
}
