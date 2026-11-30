using RouteMind.Application.Modules.Orders.DTOs;
using RouteMind.Application.Modules.Orders.Services;
using RouteMind.Domain.Enums;

namespace RouteMind.Api.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/orders")
                       .WithTags("Orders & Deliveries");

        group.MapPost("/", async (CreateOrderRequest request, IOrderService service, CancellationToken ct) =>
        {
            var result = await service.CreateOrderAsync(request, ct);
            if (!result.IsSuccess)
            {
                return result.ValidationErrors.Count > 0
                    ? Results.ValidationProblem(result.ValidationErrors.ToDictionary(e => "Error", _ => result.ValidationErrors.ToArray()))
                    : Results.BadRequest(new { error = result.Error });
            }

            return Results.Created($"/api/v1/orders/{result.Value!.Id}", result.Value);
        })
        .WithName("CreateOrder")
        .WithSummary("Crear un nuevo pedido de entrega individual");

        group.MapPost("/bulk", async (BulkCreateOrdersRequest request, IOrderService service, CancellationToken ct) =>
        {
            var result = await service.BulkCreateOrdersAsync(request, ct);
            if (!result.IsSuccess)
            {
                return Results.BadRequest(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("BulkCreateOrders")
        .WithSummary("Carga masiva de pedidos de entrega");

        group.MapGet("/", async (OrderStatus? status, IOrderService service, CancellationToken ct) =>
        {
            var result = await service.GetOrdersAsync(status, ct);
            return Results.Ok(result.Value);
        })
        .WithName("GetOrders")
        .WithSummary("Listar pedidos del inquilino activo");

        group.MapGet("/{id:guid}", async (Guid id, IOrderService service, CancellationToken ct) =>
        {
            var result = await service.GetOrderByIdAsync(id, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("GetOrderById")
        .WithSummary("Obtener detalle de un pedido por ID");

        group.MapPatch("/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, IOrderService service, CancellationToken ct) =>
        {
            var result = await service.UpdateOrderStatusAsync(id, request.Status, ct);
            if (!result.IsSuccess)
            {
                return Results.NotFound(new { error = result.Error });
            }

            return Results.Ok(result.Value);
        })
        .WithName("UpdateOrderStatus")
        .WithSummary("Actualizar estado de un pedido");

        return app;
    }
}
