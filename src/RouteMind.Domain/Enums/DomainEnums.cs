namespace RouteMind.Domain.Enums;

public enum VehicleStatus
{
    Available = 0,
    InRoute = 1,
    Maintenance = 2,
    Inactive = 3
}

public enum DriverStatus
{
    Available = 0,
    OnDuty = 1,
    OnBreak = 2,
    OffDuty = 3
}

public enum OrderStatus
{
    Pending = 0,
    Assigned = 1,
    InTransit = 2,
    Delivered = 3,
    Failed = 4,
    Cancelled = 5
}

public enum RouteStatus
{
    Draft = 0,
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum UserRole
{
    Admin = 0,
    Dispatcher = 1,
    Driver = 2
}
