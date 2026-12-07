using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Fleet.DTOs;
using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Fleet.Services;

public interface IFleetService
{
    Task<Result<VehicleDto>> RegisterVehicleAsync(CreateVehicleRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<VehicleDto>>> GetVehiclesAsync(VehicleStatus? statusFilter = null, CancellationToken ct = default);
    Task<Result<VehicleDto>> UpdateVehicleAsync(Guid vehicleId, UpdateVehicleRequest request, CancellationToken ct = default);
    Task<Result<VehicleDto>> UpdateVehicleStatusAsync(Guid vehicleId, VehicleStatus newStatus, CancellationToken ct = default);
    Task<Result> DeleteVehicleAsync(Guid vehicleId, CancellationToken ct = default);

    Task<Result<DriverDto>> RegisterDriverAsync(CreateDriverRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<DriverDto>>> GetDriversAsync(DriverStatus? statusFilter = null, CancellationToken ct = default);
    Task<Result<DriverDto>> UpdateDriverAsync(Guid driverId, UpdateDriverRequest request, CancellationToken ct = default);
    Task<Result<DriverDto>> UpdateDriverStatusAsync(Guid driverId, DriverStatus newStatus, CancellationToken ct = default);
    Task<Result> DeleteDriverAsync(Guid driverId, CancellationToken ct = default);
}
