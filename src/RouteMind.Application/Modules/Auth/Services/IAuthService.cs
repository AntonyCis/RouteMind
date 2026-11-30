using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Auth.DTOs;

namespace RouteMind.Application.Modules.Auth.Services;

public interface IAuthService
{
    Task<Result<AuthResponse>> RegisterTenantAsync(RegisterTenantRequest request, CancellationToken ct = default);
    Task<Result<AuthResponse>> LoginAsync(LoginRequest request, CancellationToken ct = default);
}
