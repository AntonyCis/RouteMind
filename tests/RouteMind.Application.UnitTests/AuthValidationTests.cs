using RouteMind.Application.Modules.Auth.DTOs;
using RouteMind.Application.Modules.Auth.Validators;
using Xunit;

namespace RouteMind.Application.UnitTests;

public class AuthValidationTests
{
    private readonly RegisterTenantRequestValidator _registerValidator = new();
    private readonly LoginRequestValidator _loginValidator = new();

    [Fact]
    public void RegisterTenant_WithValidData_ShouldPassValidation()
    {
        var request = new RegisterTenantRequest(
            CompanyName: "Transportes Lima Express SAC",
            TaxId: "20601234567",
            ContactEmail: "admin@limaexpress.pe",
            AdminFullName: "Roberto Benavides",
            Password: "SecurePassword123!"
        );

        var result = _registerValidator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "20601234567", "admin@test.pe", "Admin", "pass1234")] // Empresa vacía
    [InlineData("Empresa", "", "admin@test.pe", "Admin", "pass1234")] // RUC vacío
    [InlineData("Empresa", "123", "admin@test.pe", "Admin", "pass1234")] // RUC muy corto (<8)
    [InlineData("Empresa", "20601234567", "invalid-email", "Admin", "pass1234")] // Email inválido
    [InlineData("Empresa", "20601234567", "admin@test.pe", "", "pass1234")] // Nombre admin vacío
    [InlineData("Empresa", "20601234567", "admin@test.pe", "Admin", "123")] // Contraseña muy corta (<8)
    public void RegisterTenant_WithInvalidFields_ShouldFailValidation(
        string company, string taxId, string email, string admin, string pass)
    {
        var request = new RegisterTenantRequest(company, taxId, email, admin, pass);
        var result = _registerValidator.Validate(request);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Login_WithValidData_ShouldPassValidation()
    {
        var request = new LoginRequest("admin@limaexpress.pe", "SecurePassword123!");
        var result = _loginValidator.Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "password")]
    [InlineData("invalid-email", "password")]
    [InlineData("admin@test.pe", "")]
    public void Login_WithInvalidData_ShouldFailValidation(string email, string pass)
    {
        var request = new LoginRequest(email, pass);
        var result = _loginValidator.Validate(request);

        Assert.False(result.IsValid);
    }
}
