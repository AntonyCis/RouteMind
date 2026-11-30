namespace RouteMind.Domain.ValueObjects;

public record DeliveryProof(
    string? SignatureUrl,
    string? PhotoUrl,
    string? Notes,
    DateTime TimestampUtc
);
