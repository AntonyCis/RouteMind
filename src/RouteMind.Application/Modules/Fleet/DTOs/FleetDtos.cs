using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Fleet.DTOs;

public record CreateVehicleRequest(
    string PlateNumber,
    string Model,
    double MaxWeightKg,
    double MaxVolumeM3
);

public record UpdateVehicleRequest(
    string PlateNumber,
    string Model,
    double MaxWeightKg,
    double MaxVolumeM3
);

public record VehicleDto(
    Guid Id,
    Guid TenantId,
    string PlateNumber,
    string Model,
    double MaxWeightKg,
    double MaxVolumeM3,
    VehicleStatus Status,
    DateTime CreatedAtUtc
);

public record UpdateVehicleStatusRequest(VehicleStatus Status);

public record CreateDriverRequest(
    string FirstName,
    string LastName,
    string Phone,
    string LicenseNumber
);

public record UpdateDriverRequest(
    string FirstName,
    string LastName,
    string Phone,
    string LicenseNumber
);

public record DriverDto(
    Guid Id,
    Guid TenantId,
    string FirstName,
    string LastName,
    string Phone,
    string LicenseNumber,
    DriverStatus Status,
    DateTime CreatedAtUtc
);

public record UpdateDriverStatusRequest(DriverStatus Status);
