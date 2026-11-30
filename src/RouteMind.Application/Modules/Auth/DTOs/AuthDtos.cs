namespace RouteMind.Application.Modules.Auth.DTOs;

public record RegisterTenantRequest(
    string CompanyName,
    string TaxId,
    string ContactEmail,
    string AdminFullName,
    string Password
);

public record LoginRequest(
    string Email,
    string Password
);

public record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    Guid UserId,
    string UserEmail,
    string FullName,
    string Role
);
