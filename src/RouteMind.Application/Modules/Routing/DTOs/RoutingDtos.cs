using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Routing.DTOs;

public record CoordinatesDto(double Latitude, double Longitude);

public record OptimizeRouteRequest(
    string Name,
    Guid VehicleId,
    Guid DriverId,
    DateTime ScheduledDateUtc,
    CoordinatesDto DepotCoordinates,
    List<Guid> OrderIds
);

public record RouteStopDto(
    Guid Id,
    Guid RoutePlanId,
    Guid DeliveryOrderId,
    int Sequence,
    double Latitude,
    double Longitude,
    OrderStatus Status,
    string? SignatureUrl,
    string? PhotoUrl,
    string? Notes,
    string? OrderCode = null,
    string? CustomerName = null,
    string? DeliveryAddress = null
);

public record RoutePlanDto(
    Guid Id,
    Guid TenantId,
    string Name,
    Guid? VehicleId,
    Guid? DriverId,
    DateTime ScheduledDateUtc,
    RouteStatus Status,
    double TotalEstimatedDistanceKm,
    double TotalEstimatedDurationMinutes,
    IReadOnlyList<RouteStopDto> Stops,
    DateTime CreatedAtUtc,
    string? VehiclePlate = null,
    string? DriverName = null
);

public record CompleteDeliveryStopRequest(
    string? SignatureUrl,
    string? PhotoUrl,
    string? Notes
);

public record UpdateRouteStatusRequest(RouteStatus Status);
