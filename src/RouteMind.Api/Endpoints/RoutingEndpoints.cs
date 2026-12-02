using RouteMind.Application.Modules.Routing.DTOs;
using RouteMind.Application.Modules.Routing.Services;
using RouteMind.Domain.Enums;

namespace RouteMind.Api.Endpoints;

public static class RoutingEndpoints
{
    public static IEndpointRouteBuilder MapRoutingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/routes")
                       .WithTags("Route Planning & Optimization");

        group.MapPost("/optimize", async (OptimizeRouteRequest request, IRoutingService service, CancellationToken ct) =>
        {
            var result = await service.CreateOptimizedRouteAsync(request, ct);
            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Count > 0
                    ? Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()))
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Created($"/api/v1/routes/{result.Value!.Id}", result.Value);
        })
        .WithName("OptimizeRoute")
        .WithSummary("Generar y optimizar una ruta secuenciada con cálculo TSP y restricciones de carga");

        group.MapGet("/", async (
            RouteStatus? status,
            Guid? driverId,
            Guid? vehicleId,
            IRoutingService service,
            CancellationToken ct) =>
        {
            var result = await service.GetRoutePlansAsync(status, driverId, vehicleId, ct);
            return Results.Ok(result.Value);
        })
        .WithName("GetRoutes")
        .WithSummary("Listar planes de ruta con filtros por estado, conductor o vehículo");

        group.MapGet("/{id:guid}", async (Guid id, IRoutingService service, CancellationToken ct) =>
        {
            var result = await service.GetRoutePlanByIdAsync(id, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("GetRouteById")
        .WithSummary("Obtener detalle de un plan de ruta y sus paradas ordenadas");

        group.MapPatch("/{id:guid}/status", async (
            Guid id,
            UpdateRouteStatusRequest request,
            IRoutingService service,
            CancellationToken ct) =>
        {
            var result = await service.UpdateRouteStatusAsync(id, request.Status, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("UpdateRouteStatus")
        .WithSummary("Actualizar el estado de un plan de ruta");

        group.MapPost("/{routeId:guid}/stops/{stopId:guid}/complete", async (
            Guid routeId,
            Guid stopId,
            CompleteDeliveryStopRequest request,
            IRoutingService service,
            CancellationToken ct) =>
        {
            var result = await service.CompleteStopDeliveryAsync(routeId, stopId, request, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("CompleteStopDelivery")
        .WithSummary("Confirmar entrega en parada con prueba PoD (firma y/o foto)");

        return app;
    }
}
