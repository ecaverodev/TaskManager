namespace TaskManager.Domain.Entities;

public abstract class AuditableEntity : BaseEntity
{
    public bool IsActive { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Guid UpdatedBy { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public Guid? DeletedBy { get; private set; }
    public DateTime? DeletedAtUtc { get; private set; }

    protected void MarkAsCreatedBy(Guid userId, DateTime nowUtc)
    {
        IsActive     = true;
        CreatedBy    = userId;
        CreatedAtUtc = nowUtc;
        MarkAsUpdatedBy(userId, nowUtc);
    }

    protected void MarkAsUpdatedBy(Guid userId, DateTime nowUtc)
    {
        UpdatedBy    = userId;
        UpdatedAtUtc = nowUtc;
    }

    protected void MarkAsDeletedBy(Guid userId, DateTime nowUtc)
    {
        IsActive     = false;
        DeletedBy    = userId;
        DeletedAtUtc = nowUtc;
    }
}
