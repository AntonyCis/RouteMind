using Microsoft.AspNetCore.Http;
using RouteMind.Application.Common.Interfaces;

namespace RouteMind.Infrastructure.Services;

public class CurrentTenantService : ICurrentTenantService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentTenantService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? TenantId
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return null;

            // 1. Check Header 'X-Tenant-Id'
            if (httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeader) &&
                Guid.TryParse(tenantHeader, out var tenantIdFromHeader))
            {
                return tenantIdFromHeader;
            }

            // 2. Check JWT Claims 'tenant_id'
            var claim = httpContext.User.FindFirst("tenant_id") ?? httpContext.User.FindFirst("tenantId");
            if (claim != null && Guid.TryParse(claim.Value, out var tenantIdFromClaim))
            {
                return tenantIdFromClaim;
            }

            return null;
        }
    }

    public string? TenantSlug
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return null;

            if (httpContext.Request.Headers.TryGetValue("X-Tenant-Slug", out var slugHeader))
            {
                return slugHeader.ToString();
            }

            return httpContext.User.FindFirst("tenant_slug")?.Value;
        }
    }
}
