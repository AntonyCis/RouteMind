using System.Security.Claims;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Modules.Auth.DTOs;
using RouteMind.Application.Modules.Auth.Services;

namespace RouteMind.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth")
                       .WithTags("Authentication & Tenancy");

        group.MapPost("/register-tenant", async (
            RegisterTenantRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var result = await authService.RegisterTenantAsync(request, ct);
            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Count > 0
                    ? Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()))
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Created($"/api/v1/tenants/{result.Value!.TenantId}", result.Value);
        })
        .WithName("RegisterTenant")
        .WithSummary("Registrar una nueva empresa logística (Tenant) y su usuario administrador inicial");

        group.MapPost("/login", async (
            LoginRequest request,
            IAuthService authService,
            CancellationToken ct) =>
        {
            var result = await authService.LoginAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Results.BadRequest(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("Login")
        .WithSummary("Autenticar usuario de empresa y obtener token JWT");

        group.MapGet("/me", (ClaimsPrincipal user, ICurrentTenantService tenantService) =>
        {
            if (!user.Identity?.IsAuthenticated ?? true)
            {
                return Results.Ok(new
                {
                    IsAuthenticated = false,
                    Message = "Sesión no autenticada o token ausente",
                    ActiveTenantId = tenantService.TenantId?.ToString() ?? "None",
                    ActiveTenantSlug = tenantService.TenantSlug ?? "None"
                });
            }

            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? user.FindFirst("sub")?.Value;
            var email = user.FindFirst(ClaimTypes.Email)?.Value
                        ?? user.FindFirst("email")?.Value;
            var fullName = user.FindFirst("full_name")?.Value;
            var role = user.FindFirst(ClaimTypes.Role)?.Value;
            var tenantName = user.FindFirst("tenant_name")?.Value;

            return Results.Ok(new
            {
                IsAuthenticated = true,
                UserId = userId,
                Email = email,
                FullName = fullName,
                Role = role,
                TenantId = tenantService.TenantId?.ToString(),
                TenantSlug = tenantService.TenantSlug,
                TenantName = tenantName
            });
        })
        .WithName("GetCurrentUser")
        .WithSummary("Obtener información de la sesión y empresa activa");

        return app;
    }
}
