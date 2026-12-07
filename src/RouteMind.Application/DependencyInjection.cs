using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RouteMind.Application.Modules.Analytics.Services;
using RouteMind.Application.Modules.Auth.Services;
using RouteMind.Application.Modules.Fleet.Services;
using RouteMind.Application.Modules.Orders.Services;
using RouteMind.Application.Modules.Routing.Services;

namespace RouteMind.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IFleetService, FleetService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddSingleton<IRouteOptimizer, NearestNeighbor2OptOptimizer>();
        services.AddScoped<IRoutingService, RoutingService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();

        return services;
    }
}
