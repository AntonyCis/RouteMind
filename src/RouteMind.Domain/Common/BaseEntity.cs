namespace RouteMind.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; protected set; }
    public bool IsDeleted { get; protected set; } = false;

    public void MarkAsUpdated() => UpdatedAtUtc = DateTime.UtcNow;
    public void SoftDelete() => IsDeleted = true;
}
