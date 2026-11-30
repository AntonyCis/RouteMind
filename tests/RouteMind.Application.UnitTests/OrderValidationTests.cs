using RouteMind.Application.Modules.Orders.DTOs;
using RouteMind.Application.Modules.Orders.Validators;
using Xunit;

namespace RouteMind.Application.UnitTests;

public class OrderValidationTests
{
    private readonly CreateOrderRequestValidator _validator = new();

    [Fact]
    public void Order_WithValidData_ShouldPassValidation()
    {
        var request = new CreateOrderRequest(
            OrderCode: "ORD-1001",
            CustomerName: "Juan Pérez",
            CustomerPhone: "+51999888777",
            DeliveryAddress: "Av. Larco 123, Miraflores, Lima",
            Latitude: -12.1215,
            Longitude: -77.0298,
            WeightKg: 5.2,
            VolumeM3: 0.04,
            PreferredDeliveryTimeStartUtc: DateTime.UtcNow.AddHours(2),
            PreferredDeliveryTimeEndUtc: DateTime.UtcNow.AddHours(4)
        );

        var result = _validator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Juan", "Av 123", -12.0, -77.0)]
    [InlineData("ORD-1", "", "Av 123", -12.0, -77.0)]
    [InlineData("ORD-1", "Juan", "", -12.0, -77.0)]
    [InlineData("ORD-1", "Juan", "Av 123", -95.0, -77.0)]
    [InlineData("ORD-1", "Juan", "Av 123", -12.0, 185.0)]
    public void Order_WithMissingOrInvalidFields_ShouldFailValidation(
        string code, string customer, string address, double lat, double lon)
    {
        var request = new CreateOrderRequest(
            OrderCode: code,
            CustomerName: customer,
            CustomerPhone: "123",
            DeliveryAddress: address,
            Latitude: lat,
            Longitude: lon,
            WeightKg: 1,
            VolumeM3: 0.1
        );

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Order_WithEndWindowBeforeStartWindow_ShouldFailValidation()
    {
        var now = DateTime.UtcNow;
        var request = new CreateOrderRequest(
            OrderCode: "ORD-2002",
            CustomerName: "María López",
            CustomerPhone: "123456",
            DeliveryAddress: "Calle Los Pinos 456",
            Latitude: -12.0464,
            Longitude: -77.0428,
            WeightKg: 10,
            VolumeM3: 0.5,
            PreferredDeliveryTimeStartUtc: now.AddHours(4),
            PreferredDeliveryTimeEndUtc: now.AddHours(2) // Inválido: fin antes de inicio
        );

        var result = _validator.Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("ventana horaria", StringComparison.OrdinalIgnoreCase));
    }
}
