using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Entities;

/// <summary>Approval life cycle shared by leave and permission requests.</summary>
public abstract class RequestBase : BaseEntity
{
    public const int ReasonMaxLength = 500;
    public const int DeclineReasonMaxLength = 250;

    public Guid EmployeeId { get; protected set; }
    public Employee? Employee { get; protected set; }
    public string? Reason { get; protected set; }
    public RequestStatus Status { get; protected set; } = RequestStatus.Pending;
    public string? DeclineReason { get; private set; }
    public Guid? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }

    /// <summary>Requests that still occupy their dates (they block overlaps and count towards limits).</summary>
    public bool IsLive => Status is RequestStatus.Pending or RequestStatus.Approved;

    public void Approve(Guid decidedBy, DateTime at)
    {
        if (Status != RequestStatus.Pending) throw new DomainException($"Only a pending request can be approved. This one is {Status}.");
        Decide(RequestStatus.Approved, decidedBy, at, null);
    }

    /// <summary>Declines a pending request; an admin may also decline one that was already approved.</summary>
    public void Decline(Guid decidedBy, DateTime at, string? reason, bool byAdmin)
    {
        var allowed = Status == RequestStatus.Pending || (Status == RequestStatus.Approved && byAdmin);
        if (!allowed) throw new DomainException($"This request is {Status} and cannot be declined.");
        Decide(RequestStatus.Declined, decidedBy, at, Guard.Required(reason, "Decline reason", DeclineReasonMaxLength));
    }

    public void Cancel(Guid cancelledBy, DateTime at)
    {
        if (!IsLive) throw new DomainException($"This request is {Status} and cannot be cancelled.");
        Decide(RequestStatus.Cancelled, cancelledBy, at, null);
    }

    /// <summary>Entered by an admin on the employee's behalf, so it needs no further approval.</summary>
    protected void MarkPreApproved(Guid adminId, DateTime at) => Decide(RequestStatus.Approved, adminId, at, null);

    protected void EnsureEditable()
    {
        if (Status != RequestStatus.Pending) throw new DomainException($"Only a pending request can be edited. This one is {Status}.");
    }

    private void Decide(RequestStatus status, Guid by, DateTime at, string? declineReason)
    {
        Status = status;
        DecidedBy = by;
        DecidedAt = at;
        DeclineReason = declineReason;
    }
}
