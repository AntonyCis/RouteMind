using Microsoft.EntityFrameworkCore;
using RouteMind.Domain.Modules.Fleet;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.Modules.Routing;
using RouteMind.Domain.Modules.Tenancy;

namespace RouteMind.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<TenantUser> Users { get; }
    DbSet<Vehicle> Vehicles { get; }
    DbSet<Driver> Drivers { get; }
    DbSet<DeliveryOrder> Orders { get; }
    DbSet<RoutePlan> RoutePlans { get; }
    DbSet<RouteStop> RouteStops { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
