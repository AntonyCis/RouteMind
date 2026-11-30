using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Orders.DTOs;
using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Orders.Services;

public interface IOrderService
{
    Task<Result<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default);
    Task<Result<BulkCreateOrdersResponse>> BulkCreateOrdersAsync(BulkCreateOrdersRequest request, CancellationToken ct = default);
    Task<Result<IReadOnlyList<OrderDto>>> GetOrdersAsync(OrderStatus? statusFilter = null, CancellationToken ct = default);
    Task<Result<OrderDto>> GetOrderByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<OrderDto>> UpdateOrderStatusAsync(Guid id, OrderStatus newStatus, CancellationToken ct = default);
}
