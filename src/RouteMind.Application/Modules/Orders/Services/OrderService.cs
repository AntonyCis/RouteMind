using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RouteMind.Application.Common.Interfaces;
using RouteMind.Application.Common.Models;
using RouteMind.Application.Modules.Orders.DTOs;
using RouteMind.Domain.Enums;
using RouteMind.Domain.Modules.Orders;
using RouteMind.Domain.ValueObjects;

namespace RouteMind.Application.Modules.Orders.Services;

public class OrderService : IOrderService
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IValidator<CreateOrderRequest> _orderValidator;

    public OrderService(
        IApplicationDbContext context,
        ICurrentTenantService tenantService,
        IValidator<CreateOrderRequest> orderValidator)
    {
        _context = context;
        _tenantService = tenantService;
        _orderValidator = orderValidator;
    }

    public async Task<Result<OrderDto>> CreateOrderAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        var validation = await _orderValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return Result<OrderDto>.ValidationFailure(validation.Errors.Select(e => e.ErrorMessage));
        }

        var tenantId = _tenantService.TenantId;
        if (!tenantId.HasValue)
        {
            return Result<OrderDto>.Failure("Inquilino no identificado. Proporcione el header 'X-Tenant-Id'.");
        }

        var code = request.OrderCode.Trim().ToUpperInvariant();
        var exists = await _context.Orders.AnyAsync(o => o.OrderCode == code, ct);
        if (exists)
        {
            return Result<OrderDto>.Failure($"Ya existe un pedido registrado con el código '{code}'.");
        }

        var order = new DeliveryOrder(
            tenantId.Value,
            code,
            request.CustomerName.Trim(),
            request.CustomerPhone.Trim(),
            request.DeliveryAddress.Trim(),
            new Coordinates(request.Latitude, request.Longitude),
            request.WeightKg,
            request.VolumeM3,
            request.PreferredDeliveryTimeStartUtc,
            request.PreferredDeliveryTimeEndUtc
        );

        _context.Orders.Add(order);
        await _context.SaveChangesAsync(ct);

        return Result<OrderDto>.Success(MapToDto(order));
    }

    public async Task<Result<BulkCreateOrdersResponse>> BulkCreateOrdersAsync(BulkCreateOrdersRequest request, CancellationToken ct = default)
    {
        var tenantId = _tenantService.TenantId;
        if (!tenantId.HasValue)
        {
            return Result<BulkCreateOrdersResponse>.Failure("Inquilino no identificado. Proporcione el header 'X-Tenant-Id'.");
        }

        var errors = new List<string>();
        var ordersToInsert = new List<DeliveryOrder>();
        var seenCodesInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Obtener códigos existentes para evitar duplicados
        var inputCodes = request.Orders
            .Select(o => (o.OrderCode ?? string.Empty).Trim().ToUpperInvariant())
            .Where(c => !string.IsNullOrEmpty(c))
            .ToList();
        var existingCodes = await _context.Orders
            .Where(o => inputCodes.Contains(o.OrderCode))
            .Select(o => o.OrderCode)
            .ToListAsync(ct);

        var existingCodesSet = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < request.Orders.Count; i++)
        {
            var item = request.Orders[i];
            var code = (item.OrderCode ?? string.Empty).Trim().ToUpperInvariant();

            var validation = await _orderValidator.ValidateAsync(item, ct);
            if (!validation.IsValid)
            {
                errors.Add($"Fila {i + 1} [{code}]: {string.Join(", ", validation.Errors.Select(e => e.ErrorMessage))}");
                continue;
            }

            if (existingCodesSet.Contains(code))
            {
                errors.Add($"Fila {i + 1} [{code}]: Ya existe un pedido con este código en la base de datos.");
                continue;
            }

            if (!seenCodesInBatch.Add(code))
            {
                errors.Add($"Fila {i + 1} [{code}]: Código duplicado dentro del mismo lote.");
                continue;
            }

            ordersToInsert.Add(new DeliveryOrder(
                tenantId.Value,
                code,
                item.CustomerName.Trim(),
                item.CustomerPhone.Trim(),
                item.DeliveryAddress.Trim(),
                new Coordinates(item.Latitude, item.Longitude),
                item.WeightKg,
                item.VolumeM3,
                item.PreferredDeliveryTimeStartUtc,
                item.PreferredDeliveryTimeEndUtc
            ));
        }

        if (ordersToInsert.Count > 0)
        {
            _context.Orders.AddRange(ordersToInsert);
            await _context.SaveChangesAsync(ct);
        }

        var response = new BulkCreateOrdersResponse(
            TotalReceived: request.Orders.Count,
            TotalImported: ordersToInsert.Count,
            TotalFailed: errors.Count,
            Errors: errors
        );

        return Result<BulkCreateOrdersResponse>.Success(response);
    }

    public async Task<Result<IReadOnlyList<OrderDto>>> GetOrdersAsync(OrderStatus? statusFilter = null, CancellationToken ct = default)
    {
        var query = _context.Orders.AsNoTracking();

        if (statusFilter.HasValue)
        {
            query = query.Where(o => o.Status == statusFilter.Value);
        }

        var orders = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Select(o => MapToDto(o))
            .ToListAsync(ct);

        return Result<IReadOnlyList<OrderDto>>.Success(orders);
    }

    public async Task<Result<OrderDto>> GetOrderByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await _context.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order == null)
        {
            return Result<OrderDto>.Failure($"Pedido con ID '{id}' no encontrado.");
        }

        return Result<OrderDto>.Success(MapToDto(order));
    }

    public async Task<Result<OrderDto>> UpdateOrderStatusAsync(Guid id, OrderStatus newStatus, CancellationToken ct = default)
    {
        var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order == null)
        {
            return Result<OrderDto>.Failure($"Pedido con ID '{id}' no encontrado.");
        }

        order.UpdateStatus(newStatus);
        await _context.SaveChangesAsync(ct);

        return Result<OrderDto>.Success(MapToDto(order));
    }

    private static OrderDto MapToDto(DeliveryOrder o) =>
        new(
            o.Id,
            o.TenantId,
            o.OrderCode,
            o.CustomerName,
            o.CustomerPhone,
            o.DeliveryAddress,
            o.Location.Latitude,
            o.Location.Longitude,
            o.WeightKg,
            o.VolumeM3,
            o.PreferredDeliveryTimeStartUtc,
            o.PreferredDeliveryTimeEndUtc,
            o.Status,
            o.CreatedAtUtc
        );
}
