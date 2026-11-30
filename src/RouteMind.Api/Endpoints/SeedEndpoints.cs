using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Fleet;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.Modules.Tenancy;
using RouteMind.Domain.ValueObjects;

namespace RouteMind.Api.Endpoints;

public static class SeedEndpoints
{
    public static readonly Guid DefaultTenantId = Guid.Parse("a0eebc99-9c0b-4ef8-bb6d-6bb9bd380a11");

    public static IEndpointRouteBuilder MapSeedEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/seed")
                       .WithTags("Database Seeding");

        group.MapPost("/", async (IApplicationDbContext context, CancellationToken ct) =>
        {
            // 1. Asegurar Tenant por defecto
            var tenant = await context.Tenants.FirstOrDefaultAsync(t => t.Id == DefaultTenantId, ct);
            if (tenant == null)
            {
                tenant = new Tenant("Logística Express Perú SAC", "logistica-express", "20601234567", "operaciones@logisticaexpress.pe");
                // Forzar el Id conocido
                typeof(RouteMind.Domain.Common.BaseEntity)
                    .GetProperty("Id")?
                    .SetValue(tenant, DefaultTenantId);

                context.Tenants.Add(tenant);
                await context.SaveChangesAsync(ct);
            }

            // 2. Sembrar Vehículos si no existen
            if (!await context.Vehicles.AnyAsync(ct))
            {
                var vehicles = new[]
                {
                    new Vehicle(DefaultTenantId, "ABC-123", "Mercedes-Benz Sprinter", 2500, 14.0),
                    new Vehicle(DefaultTenantId, "XYZ-789", "Hyundai H100", 1500, 8.5),
                    new Vehicle(DefaultTenantId, "FOR-456", "Ford Transit", 2000, 11.0)
                };
                context.Vehicles.AddRange(vehicles);
            }

            // 3. Sembrar Conductores si no existen
            if (!await context.Drivers.AnyAsync(ct))
            {
                var drivers = new[]
                {
                    new Driver(DefaultTenantId, "Carlos", "Gómez", "+51 987 654 321", "Q-981241"),
                    new Driver(DefaultTenantId, "Mateo", "Vargas", "+51 912 345 678", "Q-451239"),
                    new Driver(DefaultTenantId, "Alejandro", "Ríos", "+51 976 543 210", "Q-783210")
                };
                context.Drivers.AddRange(drivers);
            }

            // 4. Sembrar Pedidos de Entrega iniciales si no existen
            if (!await context.Orders.AnyAsync(ct))
            {
                var orders = new[]
                {
                    new DeliveryOrder(
                        DefaultTenantId,
                        "ORD-101",
                        "Supermercados Metro Miraflores",
                        "+51 999 111 222",
                        "Av. Alfredo Benavides 415, Miraflores",
                        new Coordinates(-12.1265, -77.0278),
                        180,
                        1.2
                    ),
                    new DeliveryOrder(
                        DefaultTenantId,
                        "ORD-102",
                        "Farmacia Universal San Isidro",
                        "+51 988 222 333",
                        "Av. Las Begonias 320, San Isidro",
                        new Coordinates(-12.0950, -77.0320),
                        45,
                        0.3
                    ),
                    new DeliveryOrder(
                        DefaultTenantId,
                        "ORD-103",
                        "Restaurante El Rincón Surquillo",
                        "+51 977 333 444",
                        "Calle Lizardo Montero 240, Surquillo",
                        new Coordinates(-12.1150, -77.0180),
                        120,
                        0.8
                    ),
                    new DeliveryOrder(
                        DefaultTenantId,
                        "ORD-104",
                        "Librería Crisol San Borja",
                        "+51 966 444 555",
                        "Av. Aviación 2500, San Borja",
                        new Coordinates(-12.0880, -77.0010),
                        65,
                        0.4
                    ),
                    new DeliveryOrder(
                        DefaultTenantId,
                        "ORD-105",
                        "Café Cultural Barranco",
                        "+51 955 555 666",
                        "Av. Pedro de Osma 135, Barranco",
                        new Coordinates(-12.1510, -77.0210),
                        85,
                        0.6
                    )
                };

                context.Orders.AddRange(orders);
            }

            await context.SaveChangesAsync(ct);

            return Results.Ok(new
            {
                Message = "Base de datos poblada exitosamente con datos de prueba",
                TenantId = DefaultTenantId,
                TenantName = tenant.Name
            });
        })
        .WithName("SeedDatabase")
        .WithSummary("Poblar la base de datos PostgreSQL con datos de demostración para pruebas");

        return app;
    }
}
