using RouteMind.Domain.Common;
using RouteMind.Domain.Enums;

namespace RouteMind.Domain.Modules.Tenancy;

public class TenantUser : BaseEntity, IMultiTenantEntity
{
    public Guid TenantId { get; set; }
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public UserRole Role { get; private set; } = UserRole.Admin;
    public bool IsActive { get; private set; } = true;

    private TenantUser() { }

    public TenantUser(Guid tenantId, string email, string passwordHash, string fullName, UserRole role = UserRole.Admin)
    {
        TenantId = tenantId;
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        FullName = fullName.Trim();
        Role = role;
    }

    public void UpdatePassword(string newPasswordHash)
    {
        PasswordHash = newPasswordHash;
        MarkAsUpdated();
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        MarkAsUpdated();
    }
}
