using RouteMind.Application.Modules.Fleet.DTOs;
using RouteMind.Application.Modules.Fleet.Validators;
using Xunit;

namespace RouteMind.Application.UnitTests;

public class FleetValidationTests
{
    private readonly CreateVehicleRequestValidator _vehicleValidator = new();
    private readonly UpdateVehicleRequestValidator _updateVehicleValidator = new();
    private readonly CreateDriverRequestValidator _driverValidator = new();
    private readonly UpdateDriverRequestValidator _updateDriverValidator = new();

    [Fact]
    public void Vehicle_WithValidData_ShouldPassValidation()
    {
        var request = new CreateVehicleRequest("ABC-123", "Mercedes Sprinter", 2500, 15.5);
        var result = _vehicleValidator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateVehicle_WithValidData_ShouldPassValidation()
    {
        var request = new UpdateVehicleRequest("XYZ-999", "Ford Transit", 2000, 12.0);
        var result = _updateVehicleValidator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", 1000, 10)]
    [InlineData("ABC-123", 0, 10)]
    [InlineData("ABC-123", -50, 10)]
    [InlineData("ABC-123", 1000, 0)]
    [InlineData("ABC-123", 1000, -5)]
    public void Vehicle_WithInvalidData_ShouldFailValidation(string plate, double weight, double volume)
    {
        var request = new CreateVehicleRequest(plate, "Van", weight, volume);
        var result = _vehicleValidator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Driver_WithValidData_ShouldPassValidation()
    {
        var request = new CreateDriverRequest("Carlos", "Gómez", "+51987654321", "Q12345678");
        var result = _driverValidator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateDriver_WithValidData_ShouldPassValidation()
    {
        var request = new UpdateDriverRequest("Carlos", "Gómez", "+51987654321", "Q12345678");
        var result = _updateDriverValidator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Gómez", "987654321", "Q12345678")]
    [InlineData("Carlos", "", "987654321", "Q12345678")]
    [InlineData("Carlos", "Gómez", "", "Q12345678")]
    [InlineData("Carlos", "Gómez", "987654321", "")]
    public void Driver_WithMissingRequiredFields_ShouldFailValidation(string first, string last, string phone, string license)
    {
        var request = new CreateDriverRequest(first, last, phone, license);
        var result = _driverValidator.Validate(request);

        Assert.False(result.IsValid);
    }
}
