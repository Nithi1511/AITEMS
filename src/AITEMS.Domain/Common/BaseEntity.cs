namespace AITEMS.Domain.Common;

/// <summary>Base for every persisted entity: identity, audit trail and soft delete.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public bool IsDeleted { get; private set; }

    /// <summary>Called by the persistence layer when the entity is first saved.</summary>
    public void StampCreated(DateTime at, Guid? by)
    {
        CreatedAt = at;
        CreatedBy = by;
    }

    /// <summary>Called by the persistence layer whenever the entity is changed.</summary>
    public void StampUpdated(DateTime at, Guid? by)
    {
        UpdatedAt = at;
        UpdatedBy = by;
    }

    public void MarkDeleted() => IsDeleted = true;
}
