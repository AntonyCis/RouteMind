using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Routing.DTOs;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.Modules.Routing;
using RouteMind.Domain.ValueObjects;

namespace RouteMind.Application.Modules.Routing.Services;

public class RoutingService : IRoutingService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IRouteOptimizer _optimizer;
    private readonly IValidator<OptimizeRouteRequest> _validator;

    public RoutingService(
        IApplicationDbContext context,
        ICurrentTenantService tenantService,
        IRouteOptimizer optimizer,
        IValidator<OptimizeRouteRequest> validator)
    {
        _context = context;
        _tenantService = tenantService;
        _optimizer = optimizer;
        _validator = validator;
    }

    public async Task<Result<RoutePlanDto>> CreateOptimizedRouteAsync(OptimizeRouteRequest request, CancellationToken ct = default)
    {
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<RoutePlanDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tenantId = _tenantService.TenantId;
        if (!tenantId.HasValue)
        {
            return Result<RoutePlanDto>.Failure("Inquilino no identificado. Proporcione el header 'X-Tenant-Id'.");
        }

        // 1. Validar vehículo
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == request.VehicleId, ct);
        if (vehicle == null)
        {
            return Result<RoutePlanDto>.Failure($"Vehículo con ID '{request.VehicleId}' no encontrado.");
        }

        // 2. Validar conductor
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == request.DriverId, ct);
        if (driver == null)
        {
            return Result<RoutePlanDto>.Failure($"Conductor con ID '{request.DriverId}' no encontrado.");
        }

        // 3. Obtener y validar pedidos
        var orders = await _context.Orders
            .Where(o => request.OrderIds.Contains(o.Id))
            .ToListAsync(ct);

        if (orders.Count != request.OrderIds.Count)
        {
            return Result<RoutePlanDto>.Failure("Uno o más pedidos seleccionados no existen o no pertenecen a su organización.");
        }

        var nonPendingOrders = orders.Where(o => o.Status != OrderStatus.Pending).ToList();
        if (nonPendingOrders.Count > 0)
        {
            return Result<RoutePlanDto>.Failure($"Los pedidos [{string.Join(", ", nonPendingOrders.Select(o => o.OrderCode))}] no están en estado Pendiente.");
        }

        // 4. Validar restricciones de capacidad del vehículo (Peso y Volumen)
        var totalWeight = orders.Sum(o => o.WeightKg);
        var totalVolume = orders.Sum(o => o.VolumeM3);

        if (totalWeight > vehicle.MaxWeightKg)
        {
            return Result<RoutePlanDto>.Failure($"El peso total de los pedidos ({totalWeight:N1} kg) excede la capacidad máxima del vehículo ({vehicle.MaxWeightKg:N1} kg).");
        }

        if (totalVolume > vehicle.MaxVolumeM3)
        {
            return Result<RoutePlanDto>.Failure($"El volumen total de los pedidos ({totalVolume:N2} m3) excede la capacidad máxima del vehículo ({vehicle.MaxVolumeM3:N2} m3).");
        }

        // 5. Ejecutar Algoritmo de Optimización de Ruta (TSP 2-Opt)
        var depotCoords = new Coordinates(request.DepotCoordinates.Latitude, request.DepotCoordinates.Longitude);
        var targets = orders.Select(o => new DeliveryTarget(o.Id, o.Location, o.WeightKg, o.VolumeM3)).ToList();

        var optimizationResult = _optimizer.Optimize(depotCoords, targets);

        // 6. Construir el Plan de Ruta y Paradas secuenciadas
        var routePlan = new RoutePlan(tenantId.Value, request.Name.Trim(), request.ScheduledDateUtc);
        routePlan.AssignResources(vehicle.Id, driver.Id);
        routePlan.SetEstimations(optimizationResult.TotalDistanceKm, optimizationResult.EstimatedDurationMinutes);

        int sequence = 1;
        foreach (var target in optimizationResult.OrderedTargets)
        {
            var stop = new RouteStop(tenantId.Value, routePlan.Id, target.OrderId, sequence++, target.Location);
            routePlan.AddStop(stop);
        }

        // 7. Actualizar estados de pedidos y recursos
        foreach (var order in orders)
        {
            order.UpdateStatus(OrderStatus.Assigned);
        }

        vehicle.UpdateStatus(VehicleStatus.InRoute);
        driver.UpdateStatus(DriverStatus.OnDuty);

        _context.RoutePlans.Add(routePlan);
        await _context.SaveChangesAsync(ct);

        var orderLookup = orders.ToDictionary(o => o.Id);
        return Result<RoutePlanDto>.Success(MapToDto(
            routePlan,
            vehicle.PlateNumber,
            $"{driver.FirstName} {driver.LastName}",
            orderLookup));
    }

    public async Task<Result<IReadOnlyList<RoutePlanDto>>> GetRoutePlansAsync(
        RouteStatus? statusFilter = null,
        Guid? driverId = null,
        Guid? vehicleId = null,
        CancellationToken ct = default)
    {
        var query = _context.RoutePlans
            .Include(r => r.Stops)
            .AsNoTracking();

        if (statusFilter.HasValue)
        {
            query = query.Where(r => r.Status == statusFilter.Value);
        }

        if (driverId.HasValue)
        {
            query = query.Where(r => r.DriverId == driverId.Value);
        }

        if (vehicleId.HasValue)
        {
            query = query.Where(r => r.VehicleId == vehicleId.Value);
        }

        var plans = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(ct);

        var enriched = await EnrichRoutePlansAsync(plans, ct);
        return Result<IReadOnlyList<RoutePlanDto>>.Success(enriched);
    }

    public async Task<Result<RoutePlanDto>> GetRoutePlanByIdAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _context.RoutePlans
            .Include(r => r.Stops)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (plan == null)
        {
            return Result<RoutePlanDto>.Failure($"Plan de ruta con ID '{id}' no encontrado.");
        }

        var enriched = await EnrichRoutePlansAsync(new[] { plan }, ct);
        return Result<RoutePlanDto>.Success(enriched[0]);
    }

    public async Task<Result<RoutePlanDto>> UpdateRouteStatusAsync(Guid routePlanId, RouteStatus newStatus, CancellationToken ct = default)
    {
        var plan = await _context.RoutePlans
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == routePlanId, ct);

        if (plan == null)
        {
            return Result<RoutePlanDto>.Failure($"Plan de ruta con ID '{routePlanId}' no encontrado.");
        }

        plan.UpdateStatus(newStatus);

        if (newStatus == RouteStatus.Completed || newStatus == RouteStatus.Cancelled)
        {
            await ReleaseResourcesAsync(plan, ct);
        }

        if (newStatus == RouteStatus.Cancelled)
        {
            var pendingStopOrderIds = plan.Stops
                .Where(s => s.Status != OrderStatus.Delivered)
                .Select(s => s.DeliveryOrderId)
                .ToList();

            if (pendingStopOrderIds.Count > 0)
            {
                var orders = await _context.Orders
                    .Where(o => pendingStopOrderIds.Contains(o.Id))
                    .ToListAsync(ct);

                foreach (var order in orders)
                {
                    order.UpdateStatus(OrderStatus.Pending);
                }
            }
        }

        await _context.SaveChangesAsync(ct);

        var enriched = await EnrichRoutePlansAsync(new[] { plan }, ct);
        return Result<RoutePlanDto>.Success(enriched[0]);
    }

    public async Task<Result<RouteStopDto>> CompleteStopDeliveryAsync(
        Guid routePlanId,
        Guid stopId,
        CompleteDeliveryStopRequest request,
        CancellationToken ct = default)
    {
        var plan = await _context.RoutePlans
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.Id == routePlanId, ct);

        if (plan == null)
        {
            return Result<RouteStopDto>.Failure($"Plan de ruta con ID '{routePlanId}' no encontrado.");
        }

        var stop = plan.Stops.FirstOrDefault(s => s.Id == stopId);
        if (stop == null)
        {
            return Result<RouteStopDto>.Failure($"Parada con ID '{stopId}' no encontrada en esta ruta.");
        }

        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == stop.DeliveryOrderId, ct);
        if (order == null)
        {
            return Result<RouteStopDto>.Failure($"Pedido asociado con ID '{stop.DeliveryOrderId}' no encontrado.");
        }

        var proof = new DeliveryProof(request.SignatureUrl, request.PhotoUrl, request.Notes, DateTime.UtcNow);
        stop.CompleteDelivery(proof);
        order.UpdateStatus(OrderStatus.Delivered);

        // Actualizar estado del plan de ruta y liberar recursos cuando se complete
        bool allCompleted = plan.Stops.All(s => s.Status == OrderStatus.Delivered);
        if (allCompleted)
        {
            plan.UpdateStatus(RouteStatus.Completed);
            await ReleaseResourcesAsync(plan, ct);
        }
        else if (plan.Status == RouteStatus.Scheduled || plan.Status == RouteStatus.Draft)
        {
            plan.UpdateStatus(RouteStatus.InProgress);
        }

        await _context.SaveChangesAsync(ct);

        return Result<RouteStopDto>.Success(MapStopToDto(stop, order));
    }

    private async Task ReleaseResourcesAsync(RoutePlan plan, CancellationToken ct)
    {
        if (plan.VehicleId.HasValue)
        {
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == plan.VehicleId.Value, ct);
            vehicle?.UpdateStatus(VehicleStatus.Available);
        }

        if (plan.DriverId.HasValue)
        {
            var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == plan.DriverId.Value, ct);
            driver?.UpdateStatus(DriverStatus.Available);
        }
    }

    private async Task<List<RoutePlanDto>> EnrichRoutePlansAsync(IReadOnlyCollection<RoutePlan> plans, CancellationToken ct)
    {
        if (plans.Count == 0)
        {
            return new List<RoutePlanDto>();
        }

        var vehicleIds = plans.Where(p => p.VehicleId.HasValue).Select(p => p.VehicleId!.Value).Distinct().ToList();
        var driverIds = plans.Where(p => p.DriverId.HasValue).Select(p => p.DriverId!.Value).Distinct().ToList();
        var orderIds = plans.SelectMany(p => p.Stops).Select(s => s.DeliveryOrderId).Distinct().ToList();

        var vehicles = await _context.Vehicles
            .AsNoTracking()
            .Where(v => vehicleIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => v.PlateNumber, ct);

        var drivers = await _context.Drivers
            .AsNoTracking()
            .Where(d => driverIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => $"{d.FirstName} {d.LastName}", ct);

        var orders = await _context.Orders
            .AsNoTracking()
            .Where(o => orderIds.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, ct);

        return plans.Select(plan =>
        {
            var plate = plan.VehicleId.HasValue && vehicles.TryGetValue(plan.VehicleId.Value, out var p) ? p : null;
            var driverName = plan.DriverId.HasValue && drivers.TryGetValue(plan.DriverId.Value, out var dn) ? dn : null;
            return MapToDto(plan, plate, driverName, orders);
        }).ToList();
    }

    private static RoutePlanDto MapToDto(
        RoutePlan r,
        string? vehiclePlate,
        string? driverName,
        IReadOnlyDictionary<Guid, DeliveryOrder> ordersLookup) =>
        new(
            r.Id,
            r.TenantId,
            r.Name,
            r.VehicleId,
            r.DriverId,
            r.ScheduledDateUtc,
            r.Status,
            r.TotalEstimatedDistanceKm,
            r.TotalEstimatedDurationMinutes,
            r.Stops.OrderBy(s => s.Sequence).Select(s =>
            {
                ordersLookup.TryGetValue(s.DeliveryOrderId, out var order);
                return MapStopToDto(s, order);
            }).ToList(),
            r.CreatedAtUtc,
            vehiclePlate,
            driverName
        );

    private static RouteStopDto MapStopToDto(RouteStop s, DeliveryOrder? order = null) =>
        new(
            s.Id,
            s.RoutePlanId,
            s.DeliveryOrderId,
            s.Sequence,
            s.Location.Latitude,
            s.Location.Longitude,
            s.Status,
            s.Proof?.SignatureUrl,
            s.Proof?.PhotoUrl,
            s.Proof?.Notes,
            order?.OrderCode,
            order?.CustomerName,
            order?.DeliveryAddress
        );
}
