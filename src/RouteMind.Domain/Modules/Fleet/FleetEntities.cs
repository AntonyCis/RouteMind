using RouteMind.Domain.Common;
using RouteMind.Domain.Enums;

namespace RouteMind.Domain.Modules.Fleet;

public class Vehicle : BaseEntity, IMultiTenantEntity
{
    public Guid TenantId { get; set; }
    public string PlateNumber { get; private set; } = string.Empty;
    public string Model { get; private set; } = string.Empty;
    public double MaxWeightKg { get; private set; }
    public double MaxVolumeM3 { get; private set; }
    public VehicleStatus Status { get; private set; } = VehicleStatus.Available;

    private Vehicle() { }

    public Vehicle(Guid tenantId, string plateNumber, string model, double maxWeightKg, double maxVolumeM3)
    {
        TenantId = tenantId;
        PlateNumber = plateNumber.ToUpperInvariant().Trim();
        Model = model;
        MaxWeightKg = maxWeightKg;
        MaxVolumeM3 = maxVolumeM3;
    }

    public void UpdateDetails(string plateNumber, string model, double maxWeightKg, double maxVolumeM3)
    {
        PlateNumber = plateNumber.ToUpperInvariant().Trim();
        Model = model.Trim();
        MaxWeightKg = maxWeightKg;
        MaxVolumeM3 = maxVolumeM3;
        MarkAsUpdated();
    }

    public void UpdateStatus(VehicleStatus newStatus)
    {
        Status = newStatus;
        MarkAsUpdated();
    }
}

public class Driver : BaseEntity, IMultiTenantEntity
{
    public Guid TenantId { get; set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string LicenseNumber { get; private set; } = string.Empty;
    public DriverStatus Status { get; private set; } = DriverStatus.Available;

    private Driver() { }

    public Driver(Guid tenantId, string firstName, string lastName, string phone, string licenseNumber)
    {
        TenantId = tenantId;
        FirstName = firstName;
        LastName = lastName;
        Phone = phone;
        LicenseNumber = licenseNumber;
    }

    public void UpdateDetails(string firstName, string lastName, string phone, string licenseNumber)
    {
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Phone = phone.Trim();
        LicenseNumber = licenseNumber.Trim();
        MarkAsUpdated();
    }

    public void UpdateStatus(DriverStatus newStatus)
    {
        Status = newStatus;
        MarkAsUpdated();
    }
}
