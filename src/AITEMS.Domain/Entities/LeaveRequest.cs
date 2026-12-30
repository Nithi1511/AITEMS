using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;

namespace AITEMS.Domain.Entities;

public class LeaveRequest : RequestBase
{
    private LeaveRequest() { }

    public LeaveRequest(Guid employeeId, Guid leaveTypeId, LeaveSpan span, string? reason)
    {
        if (employeeId == Guid.Empty) throw new DomainException("Employee is required.");
        EmployeeId = employeeId;
        Apply(leaveTypeId, span, reason);
    }

    public Guid LeaveTypeId { get; private set; }
    public LeaveType? LeaveType { get; private set; }
    public DateOnly FromDate { get; private set; }
    public DayPortion FromPortion { get; private set; }
    public DateOnly ToDate { get; private set; }
    public DayPortion ToPortion { get; private set; }

    /// <summary>Working days covered, in half-day steps. Calculated by the server, never taken from the browser.</summary>
    public decimal NumberOfDays { get; private set; }

    public LeaveSpan Span => new(FromDate, FromPortion, ToDate, ToPortion);

    /// <summary>Creates a leave an admin enters for an employee; it is approved straight away.</summary>
    public static LeaveRequest EnteredByAdmin(Guid employeeId, Guid leaveTypeId, LeaveSpan span, string? reason, Guid adminId, DateTime at)
    {
        var request = new LeaveRequest(employeeId, leaveTypeId, span, reason);
        request.MarkPreApproved(adminId, at);
        return request;
    }

    public void Edit(Guid leaveTypeId, LeaveSpan span, string? reason)
    {
        EnsureEditable();
        Apply(leaveTypeId, span, reason);
    }

    /// <summary>An admin may correct a leave they entered even though it is already approved.</summary>
    public void CorrectByAdmin(Guid leaveTypeId, LeaveSpan span, string? reason)
    {
        if (!IsLive) throw new DomainException($"This request is {Status} and cannot be edited.");
        Apply(leaveTypeId, span, reason);
    }

    public bool Overlaps(LeaveSpan other) => IsLive && Span.Overlaps(other);

    private void Apply(Guid leaveTypeId, LeaveSpan span, string? reason)
    {
        if (leaveTypeId == Guid.Empty) throw new DomainException("Leave type is required.");
        var days = LeaveDayCalculator.CountDays(span);
        if (days <= 0) throw new DomainException("The selected dates contain no working days.");

        LeaveTypeId = leaveTypeId;
        FromDate = span.From;
        FromPortion = span.FromPortion;
        ToDate = span.To;
        ToPortion = span.ToPortion;
        NumberOfDays = days;
        Reason = Guard.Required(reason, "Reason", ReasonMaxLength);
    }
}
