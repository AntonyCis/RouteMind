namespace RouteMind.Domain.Common;

public interface IMultiTenantEntity
{
    public Guid TenantId { get; set; }
}
