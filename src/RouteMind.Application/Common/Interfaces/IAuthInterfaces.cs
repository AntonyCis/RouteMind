using RouteMind.Domain.Modules.Tenancy;

namespace RouteMind.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateToken(Tenant tenant, TenantUser user, out DateTime expiresAtUtc);
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}
