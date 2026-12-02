using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Routing.DTOs;
using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Routing.Services;

public interface IRoutingService
{
    Task<Result<RoutePlanDto>> CreateOptimizedRouteAsync(OptimizeRouteRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<RoutePlanDto>>> GetRoutePlansAsync(
        RouteStatus? statusFilter = null,
        Guid? driverId = null,
        Guid? vehicleId = null,
        CancellationToken ct = default);
    Task<Result<RoutePlanDto>> GetRoutePlanByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<RoutePlanDto>> UpdateRouteStatusAsync(Guid routePlanId, RouteStatus newStatus, CancellationToken ct = default);
    Task<Result<RouteStopDto>> CompleteStopDeliveryAsync(Guid routePlanId, Guid stopId, CompleteDeliveryStopRequest request, CancellationToken ct = default);
}
