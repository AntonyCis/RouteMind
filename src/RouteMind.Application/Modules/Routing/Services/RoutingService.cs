using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Routing.DTOs;
using RouteMind.Domain.Enums;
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

        return Result<RoutePlanDto>.Success(MapToDto(routePlan));
    }

    public async Task<Result<IReadOnlyList<RoutePlanDto>>> GetRoutePlansAsync(RouteStatus? statusFilter = null, CancellationToken ct = default)
    {
        var query = _context.RoutePlans
            .Include(r => r.Stops)
            .AsNoTracking();

        if (statusFilter.HasValue)
        {
            query = query.Where(r => r.Status == statusFilter.Value);
        }

        var plans = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(ct);

        return Result<IReadOnlyList<RoutePlanDto>>.Success(plans.Select(MapToDto).ToList());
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

        return Result<RoutePlanDto>.Success(MapToDto(plan));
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

        // Si todas las paradas fueron completadas, marcar la ruta como completada y liberar recursos
        bool allCompleted = plan.Stops.All(s => s.Status == OrderStatus.Delivered);
        if (allCompleted)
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

        await _context.SaveChangesAsync(ct);

        return Result<RouteStopDto>.Success(MapStopToDto(stop));
    }

    private static RoutePlanDto MapToDto(RoutePlan r) =>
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
            r.Stops.OrderBy(s => s.Sequence).Select(MapStopToDto).ToList(),
            r.CreatedAtUtc
        );

    private static RouteStopDto MapStopToDto(RouteStop s) =>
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
            s.Proof?.Notes
        );
}
