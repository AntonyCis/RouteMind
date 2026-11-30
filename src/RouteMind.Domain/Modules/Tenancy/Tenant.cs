using RouteMind.Domain.Common;

namespace RouteMind.Domain.Modules.Tenancy;

public class Tenant : BaseEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? ContactEmail { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Tenant() { }

    public Tenant(string name, string slug, string? contactEmail = null)
    {
        Name = name;
        Slug = slug.ToLowerInvariant().Trim();
        ContactEmail = contactEmail;
    }
}
