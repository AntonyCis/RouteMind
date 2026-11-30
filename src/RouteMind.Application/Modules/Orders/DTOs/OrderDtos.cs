using RouteMind.Domain.Enums;

namespace RouteMind.Application.Modules.Orders.DTOs;

public record CreateOrderRequest(
    string OrderCode,
    string CustomerName,
    string CustomerPhone,
    string DeliveryAddress,
    double Latitude,
    double Longitude,
    double WeightKg,
    double VolumeM3,
    DateTime? PreferredDeliveryTimeStartUtc = null,
    DateTime? PreferredDeliveryTimeEndUtc = null
);

public record OrderDto(
    Guid Id,
    Guid TenantId,
    string OrderCode,
    string CustomerName,
    string CustomerPhone,
    string DeliveryAddress,
    double Latitude,
    double Longitude,
    double WeightKg,
    double VolumeM3,
    DateTime? PreferredDeliveryTimeStartUtc,
    DateTime? PreferredDeliveryTimeEndUtc,
    OrderStatus Status,
    DateTime CreatedAtUtc
);

public record BulkCreateOrdersRequest(List<CreateOrderRequest> Orders);

public record BulkCreateOrdersResponse(
    int TotalReceived,
    int TotalImported,
    int TotalFailed,
    IReadOnlyList<string> Errors
);

public record UpdateOrderStatusRequest(OrderStatus Status);
