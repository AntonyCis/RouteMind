using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Analytics.DTOs;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Fleet;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.Modules.Routing;

namespace RouteMind.Application.Modules.Analytics.Services;

public class AnalyticsService : IAnalyticsService
{
    private readonly IApplicationDbContext _context;

    public AnalyticsService(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<DashboardMetricsDto>> GetOverviewAsync(
        DateTime? fromUtc = null,
        DateTime? toUtc = null,
        CancellationToken ct = default)
    {
        var ordersQuery = _context.Orders.AsNoTracking().Where(o => !o.IsDeleted);
        var routesQuery = _context.RoutePlans.Include(r => r.Stops).AsNoTracking().Where(r => !r.IsDeleted);

        if (fromUtc.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.CreatedAtUtc >= fromUtc.Value);
            routesQuery = routesQuery.Where(r => r.ScheduledDateUtc >= fromUtc.Value);
        }

        if (toUtc.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.CreatedAtUtc <= toUtc.Value);
            routesQuery = routesQuery.Where(r => r.ScheduledDateUtc <= toUtc.Value);
        }

        var orders = await ordersQuery.ToListAsync(ct);
        var routes = await routesQuery.ToListAsync(ct);
        var vehicles = await _context.Vehicles.AsNoTracking().Where(v => !v.IsDeleted).ToListAsync(ct);
        var drivers = await _context.Drivers.AsNoTracking().Where(d => !d.IsDeleted).ToListAsync(ct);

        var metrics = ComputeMetrics(orders, routes, vehicles, drivers);
        return Result<DashboardMetricsDto>.Success(metrics);
    }

    public static DashboardMetricsDto ComputeMetrics(
        IReadOnlyCollection<DeliveryOrder> orders,
        IReadOnlyCollection<RoutePlan> routes,
        IReadOnlyCollection<Vehicle> vehicles,
        IReadOnlyCollection<Driver> drivers)
    {
        var activeOrders = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
        int totalOrders = activeOrders.Count;
        int pendingOrders = activeOrders.Count(o => o.Status == OrderStatus.Pending);
        int assignedOrders = activeOrders.Count(o => o.Status == OrderStatus.Assigned || o.Status == OrderStatus.InTransit);
        int deliveredOrders = activeOrders.Count(o => o.Status == OrderStatus.Delivered);
        int failedOrders = activeOrders.Count(o => o.Status == OrderStatus.Failed);

        double completionRate = totalOrders > 0
            ? Math.Round((double)deliveredOrders / totalOrders * 100.0, 1)
            : 0.0;

        int totalRoutes = routes.Count;
        int scheduledRoutes = routes.Count(r => r.Status == RouteStatus.Scheduled);
        int inProgressRoutes = routes.Count(r => r.Status == RouteStatus.InProgress);
        int completedRoutes = routes.Count(r => r.Status == RouteStatus.Completed);
        int cancelledRoutes = routes.Count(r => r.Status == RouteStatus.Cancelled);

        var nonCancelledRoutes = routes.Where(r => r.Status != RouteStatus.Cancelled).ToList();
        double totalDistanceKm = Math.Round(nonCancelledRoutes.Sum(r => r.TotalEstimatedDistanceKm), 2);
        double totalDurationMin = Math.Round(nonCancelledRoutes.Sum(r => r.TotalEstimatedDurationMinutes), 0);

        double totalWeightKg = Math.Round(activeOrders.Sum(o => o.WeightKg), 2);
        double totalVolumeM3 = Math.Round(activeOrders.Sum(o => o.VolumeM3), 2);

        var orderById = orders.ToDictionary(o => o.Id);
        var vehicleById = vehicles.ToDictionary(v => v.Id);

        // Utilización promedio de capacidad por ruta asignada a vehículo
        var weightUtilizations = new List<double>();
        var volumeUtilizations = new List<double>();

        foreach (var route in nonCancelledRoutes)
        {
            if (!route.VehicleId.HasValue || !vehicleById.TryGetValue(route.VehicleId.Value, out var vehicle))
                continue;

            double routeWeight = 0;
            double routeVolume = 0;
            foreach (var stop in route.Stops)
            {
                if (orderById.TryGetValue(stop.DeliveryOrderId, out var ord))
                {
                    routeWeight += ord.WeightKg;
                    routeVolume += ord.VolumeM3;
                }
            }

            if (vehicle.MaxWeightKg > 0)
            {
                weightUtilizations.Add(Math.Min(100.0, routeWeight / vehicle.MaxWeightKg * 100.0));
            }
            if (vehicle.MaxVolumeM3 > 0)
            {
                volumeUtilizations.Add(Math.Min(100.0, routeVolume / vehicle.MaxVolumeM3 * 100.0));
            }
        }

        double avgWeightUtil = weightUtilizations.Count > 0 ? Math.Round(weightUtilizations.Average(), 1) : 0.0;
        double avgVolumeUtil = volumeUtilizations.Count > 0 ? Math.Round(volumeUtilizations.Average(), 1) : 0.0;

        // Rendimiento por Conductor
        var driverPerformance = drivers.Select(driver =>
        {
            var driverRoutes = nonCancelledRoutes.Where(r => r.DriverId == driver.Id).ToList();
            int totalStops = driverRoutes.Sum(r => r.Stops.Count);
            int deliveredStops = driverRoutes.Sum(r => r.Stops.Count(s => s.Status == OrderStatus.Delivered));
            double driverCompletion = totalStops > 0
                ? Math.Round((double)deliveredStops / totalStops * 100.0, 1)
                : 0.0;

            return new DriverPerformanceDto(
                DriverId: driver.Id,
                DriverName: $"{driver.FirstName} {driver.LastName}",
                Status: driver.Status,
                TotalRoutes: driverRoutes.Count,
                CompletedRoutes: driverRoutes.Count(r => r.Status == RouteStatus.Completed),
                TotalDeliveriesCompleted: deliveredStops,
                TotalDistanceKm: Math.Round(driverRoutes.Sum(r => r.TotalEstimatedDistanceKm), 2),
                CompletionRatePercent: driverCompletion
            );
        })
        .OrderByDescending(d => d.TotalDeliveriesCompleted)
        .ThenByDescending(d => d.TotalRoutes)
        .ToList();

        // Utilización por Vehículo
        var vehicleUtilization = vehicles.Select(vehicle =>
        {
            var vehicleRoutes = nonCancelledRoutes.Where(r => r.VehicleId == vehicle.Id).ToList();
            var routeWeights = vehicleRoutes.Select(r =>
            {
                double w = r.Stops.Sum(s => orderById.TryGetValue(s.DeliveryOrderId, out var ord) ? ord.WeightKg : 0);
                return vehicle.MaxWeightKg > 0 ? Math.Min(100.0, w / vehicle.MaxWeightKg * 100.0) : 0;
            }).ToList();

            return new VehicleUtilizationDto(
                VehicleId: vehicle.Id,
                PlateNumber: vehicle.PlateNumber,
                Model: vehicle.Model,
                Status: vehicle.Status,
                MaxWeightKg: vehicle.MaxWeightKg,
                MaxVolumeM3: vehicle.MaxVolumeM3,
                AssignedRoutesCount: vehicleRoutes.Count,
                TotalDistanceKm: Math.Round(vehicleRoutes.Sum(r => r.TotalEstimatedDistanceKm), 2),
                AverageWeightUtilizationPercent: routeWeights.Count > 0 ? Math.Round(routeWeights.Average(), 1) : 0.0
            );
        })
        .OrderByDescending(v => v.AssignedRoutesCount)
        .ThenByDescending(v => v.TotalDistanceKm)
        .ToList();

        return new DashboardMetricsDto(
            TotalOrders: totalOrders,
            PendingOrders: pendingOrders,
            AssignedOrders: assignedOrders,
            DeliveredOrders: deliveredOrders,
            FailedOrders: failedOrders,
            DeliveryCompletionRatePercent: completionRate,
            TotalRoutes: totalRoutes,
            ScheduledRoutes: scheduledRoutes,
            InProgressRoutes: inProgressRoutes,
            CompletedRoutes: completedRoutes,
            CancelledRoutes: cancelledRoutes,
            TotalEstimatedDistanceKm: totalDistanceKm,
            TotalEstimatedDurationMinutes: totalDurationMin,
            TotalWeightKg: totalWeightKg,
            TotalVolumeM3: totalVolumeM3,
            AverageWeightUtilizationPercent: avgWeightUtil,
            AverageVolumeUtilizationPercent: avgVolumeUtil,
            DriverPerformance: driverPerformance,
            VehicleUtilization: vehicleUtilization
        );
    }
}
