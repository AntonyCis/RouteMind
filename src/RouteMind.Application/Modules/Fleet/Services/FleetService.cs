using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Fleet.DTOs;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Fleet;

namespace RouteMind.Application.Modules.Fleet.Services;

public class FleetService : IFleetService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IValidator<CreateVehicleRequest> _vehicleValidator;
    private readonly IValidator<UpdateVehicleRequest> _updateVehicleValidator;
    private readonly IValidator<CreateDriverRequest> _driverValidator;
    private readonly IValidator<UpdateDriverRequest> _updateDriverValidator;

    public FleetService(
        IApplicationDbContext context,
        ICurrentTenantService tenantService,
        IValidator<CreateVehicleRequest> vehicleValidator,
        IValidator<UpdateVehicleRequest> updateVehicleValidator,
        IValidator<CreateDriverRequest> driverValidator,
        IValidator<UpdateDriverRequest> updateDriverValidator)
    {
        _context = context;
        _tenantService = tenantService;
        _vehicleValidator = vehicleValidator;
        _updateVehicleValidator = updateVehicleValidator;
        _driverValidator = driverValidator;
        _updateDriverValidator = updateDriverValidator;
    }

    public async Task<Result<VehicleDto>> RegisterVehicleAsync(CreateVehicleRequest request, CancellationToken ct = default)
    {
        var validation = await _vehicleValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<VehicleDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tenantId = _tenantService.TenantId;
        if (!tenantId.HasValue)
        {
            return Result<VehicleDto>.Failure("Inquilino no identificado. Proporcione el header 'X-Tenant-Id'.");
        }

        var normalizedPlate = request.PlateNumber.ToUpperInvariant().Trim();
        var exists = await _context.Vehicles.AnyAsync(v => !v.IsDeleted && v.PlateNumber == normalizedPlate, ct);
        if (exists)
        {
            return Result<VehicleDto>.Failure($"Ya existe un vehículo registrado con la placa '{normalizedPlate}'.");
        }

        var vehicle = new Vehicle(
            tenantId.Value,
            normalizedPlate,
            request.Model.Trim(),
            request.MaxWeightKg,
            request.MaxVolumeM3
        );

        _context.Vehicles.Add(vehicle);
        await _context.SaveChangesAsync(ct);

        return Result<VehicleDto>.Success(MapToDto(vehicle));
    }

    public async Task<Result<IReadOnlyList<VehicleDto>>> GetVehiclesAsync(VehicleStatus? statusFilter = null, CancellationToken ct = default)
    {
        var query = _context.Vehicles.AsNoTracking().Where(v => !v.IsDeleted);

        if (statusFilter.HasValue)
        {
            query = query.Where(v => v.Status == statusFilter.Value);
        }

        var vehicles = await query
            .OrderByDescending(v => v.CreatedAtUtc)
            .Select(v => MapToDto(v))
            .ToListAsync(ct);

        return Result<IReadOnlyList<VehicleDto>>.Success(vehicles);
    }

    public async Task<Result<VehicleDto>> UpdateVehicleAsync(Guid vehicleId, UpdateVehicleRequest request, CancellationToken ct = default)
    {
        var validation = await _updateVehicleValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<VehicleDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted, ct);
        if (vehicle == null)
        {
            return Result<VehicleDto>.Failure($"Vehículo con ID '{vehicleId}' no encontrado.");
        }

        var normalizedPlate = request.PlateNumber.ToUpperInvariant().Trim();
        var duplicatePlate = await _context.Vehicles.AnyAsync(
            v => !v.IsDeleted && v.Id != vehicleId && v.PlateNumber == normalizedPlate, ct);
        if (duplicatePlate)
        {
            return Result<VehicleDto>.Failure($"Ya existe otro vehículo registrado con la placa '{normalizedPlate}'.");
        }

        vehicle.UpdateDetails(normalizedPlate, request.Model, request.MaxWeightKg, request.MaxVolumeM3);
        await _context.SaveChangesAsync(ct);

        return Result<VehicleDto>.Success(MapToDto(vehicle));
    }

    public async Task<Result<VehicleDto>> UpdateVehicleStatusAsync(Guid vehicleId, VehicleStatus newStatus, CancellationToken ct = default)
    {
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted, ct);
        if (vehicle == null)
        {
            return Result<VehicleDto>.Failure($"Vehículo con ID '{vehicleId}' no encontrado.");
        }

        vehicle.UpdateStatus(newStatus);
        await _context.SaveChangesAsync(ct);

        return Result<VehicleDto>.Success(MapToDto(vehicle));
    }

    public async Task<Result> DeleteVehicleAsync(Guid vehicleId, CancellationToken ct = default)
    {
        var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && !v.IsDeleted, ct);
        if (vehicle == null)
        {
            return Result.Failure($"Vehículo con ID '{vehicleId}' no encontrado.");
        }

        vehicle.SoftDelete();
        vehicle.MarkAsUpdated();
        await _context.SaveChangesAsync(ct);

        return Result.Success();
    }

    public async Task<Result<DriverDto>> RegisterDriverAsync(CreateDriverRequest request, CancellationToken ct = default)
    {
        var validation = await _driverValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<DriverDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tenantId = _tenantService.TenantId;
        if (!tenantId.HasValue)
        {
            return Result<DriverDto>.Failure("Inquilino no identificado. Proporcione el header 'X-Tenant-Id'.");
        }

        var driver = new Driver(
            tenantId.Value,
            request.FirstName.Trim(),
            request.LastName.Trim(),
            request.Phone.Trim(),
            request.LicenseNumber.Trim()
        );

        _context.Drivers.Add(driver);
        await _context.SaveChangesAsync(ct);

        return Result<DriverDto>.Success(MapToDto(driver));
    }

    public async Task<Result<IReadOnlyList<DriverDto>>> GetDriversAsync(DriverStatus? statusFilter = null, CancellationToken ct = default)
    {
        var query = _context.Drivers.AsNoTracking().Where(d => !d.IsDeleted);

        if (statusFilter.HasValue)
        {
            query = query.Where(d => d.Status == statusFilter.Value);
        }

        var drivers = await query
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => MapToDto(d))
            .ToListAsync(ct);

        return Result<IReadOnlyList<DriverDto>>.Success(drivers);
    }

    public async Task<Result<DriverDto>> UpdateDriverAsync(Guid driverId, UpdateDriverRequest request, CancellationToken ct = default)
    {
        var validation = await _updateDriverValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<DriverDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == driverId && !d.IsDeleted, ct);
        if (driver == null)
        {
            return Result<DriverDto>.Failure($"Conductor con ID '{driverId}' no encontrado.");
        }

        driver.UpdateDetails(request.FirstName, request.LastName, request.Phone, request.LicenseNumber);
        await _context.SaveChangesAsync(ct);

        return Result<DriverDto>.Success(MapToDto(driver));
    }

    public async Task<Result<DriverDto>> UpdateDriverStatusAsync(Guid driverId, DriverStatus newStatus, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == driverId && !d.IsDeleted, ct);
        if (driver == null)
        {
            return Result<DriverDto>.Failure($"Conductor con ID '{driverId}' no encontrado.");
        }

        driver.UpdateStatus(newStatus);
        await _context.SaveChangesAsync(ct);

        return Result<DriverDto>.Success(MapToDto(driver));
    }

    public async Task<Result> DeleteDriverAsync(Guid driverId, CancellationToken ct = default)
    {
        var driver = await _context.Drivers.FirstOrDefaultAsync(d => d.Id == driverId && !d.IsDeleted, ct);
        if (driver == null)
        {
            return Result.Failure($"Conductor con ID '{driverId}' no encontrado.");
        }

        driver.SoftDelete();
        driver.MarkAsUpdated();
        await _context.SaveChangesAsync(ct);

        return Result.Success();
    }

    private static VehicleDto MapToDto(Vehicle v) =>
        new(v.Id, v.TenantId, v.PlateNumber, v.Model, v.MaxWeightKg, v.MaxVolumeM3, v.Status, v.CreatedAtUtc);

    private static DriverDto MapToDto(Driver d) =>
        new(d.Id, d.TenantId, d.FirstName, d.LastName, d.Phone, d.LicenseNumber, d.Status, d.CreatedAtUtc);
}
