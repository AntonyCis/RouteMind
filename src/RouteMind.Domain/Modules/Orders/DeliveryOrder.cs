using RouteMind.Domain.Common;
using RouteMind.Domain.Enums;
using RouteMind.Domain.ValueObjects;

namespace RouteMind.Domain.Modules.Orders;

public class DeliveryOrder : BaseEntity, IMultiTenantEntity
{
    public Guid TenantId { get; set; }
    public string OrderCode { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string CustomerPhone { get; private set; } = string.Empty;
    public string DeliveryAddress { get; private set; } = string.Empty;
    public Coordinates Location { get; private set; } = default!;
    
    public double WeightKg { get; private set; }
    public double VolumeM3 { get; private set; }
    
    public DateTime? PreferredDeliveryTimeStartUtc { get; private set; }
    public DateTime? PreferredDeliveryTimeEndUtc { get; private set; }

    public OrderStatus Status { get; private set; } = OrderStatus.Pending;

    private DeliveryOrder() { }

    public DeliveryOrder(
        Guid tenantId,
        string orderCode,
        string customerName,
        string customerPhone,
        string deliveryAddress,
        Coordinates location,
        double weightKg,
        double volumeM3,
        DateTime? timeStartUtc = null,
        DateTime? timeEndUtc = null)
    {
        TenantId = tenantId;
        OrderCode = orderCode;
        CustomerName = customerName;
        CustomerPhone = customerPhone;
        DeliveryAddress = deliveryAddress;
        Location = location;
        WeightKg = weightKg;
        VolumeM3 = volumeM3;
        PreferredDeliveryTimeStartUtc = timeStartUtc;
        PreferredDeliveryTimeEndUtc = timeEndUtc;
    }

    public void UpdateStatus(OrderStatus status)
    {
        Status = status;
        MarkAsUpdated();
    }
}
