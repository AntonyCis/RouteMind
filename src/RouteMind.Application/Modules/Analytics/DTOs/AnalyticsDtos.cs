using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Analytics.DTOs;

public record DriverPerformanceDto(
    Guid DriverId,
    string DriverName,
    DriverStatus Status,
    int TotalRoutes,
    int CompletedRoutes,
    int TotalDeliveriesCompleted,
    double TotalDistanceKm,
    double CompletionRatePercent
);

public record VehicleUtilizationDto(
    Guid VehicleId,
    string PlateNumber,
    string Model,
    VehicleStatus Status,
    double MaxWeightKg,
    double MaxVolumeM3,
    int AssignedRoutesCount,
    double TotalDistanceKm,
    double AverageWeightUtilizationPercent
);

public record DashboardMetricsDto(
    int TotalOrders,
    int PendingOrders,
    int AssignedOrders,
    int DeliveredOrders,
    int FailedOrders,
    double DeliveryCompletionRatePercent,
    int TotalRoutes,
    int ScheduledRoutes,
    int InProgressRoutes,
    int CompletedRoutes,
    int CancelledRoutes,
    double TotalEstimatedDistanceKm,
    double TotalEstimatedDurationMinutes,
    double TotalWeightKg,
    double TotalVolumeM3,
    double AverageWeightUtilizationPercent,
    double AverageVolumeUtilizationPercent,
    IReadOnlyList<DriverPerformanceDto> DriverPerformance,
    IReadOnlyList<VehicleUtilizationDto> VehicleUtilization
);
