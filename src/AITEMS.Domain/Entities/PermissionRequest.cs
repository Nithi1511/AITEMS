using AITEMS.Domain.Common;

namespace AITEMS.Domain.Entities;

/// <summary>A short absence of a few hours within one working day.</summary>
public class PermissionRequest : RequestBase
{
    /// <summary>Total permission time an employee may take in one calendar month.</summary>
    public const int MonthlyLimitMinutes = 120;

    private PermissionRequest() { }

    public PermissionRequest(Guid employeeId, DateOnly date, TimeOnly from, TimeOnly to, string? reason)
    {
        if (employeeId == Guid.Empty) throw new DomainException("Employee is required.");
        EmployeeId = employeeId;
        Apply(date, from, to, reason);
    }

    public DateOnly Date { get; private set; }
    public TimeOnly FromTime { get; private set; }
    public TimeOnly ToTime { get; private set; }

    /// <summary>Length in whole minutes (stored as minutes so totals add up correctly).</summary>
    public int DurationMinutes { get; private set; }

    public static PermissionRequest EnteredByAdmin(Guid employeeId, DateOnly date, TimeOnly from, TimeOnly to, string? reason, Guid adminId, DateTime at)
    {
        var request = new PermissionRequest(employeeId, date, from, to, reason);
        request.MarkPreApproved(adminId, at);
        return request;
    }

    public void Edit(DateOnly date, TimeOnly from, TimeOnly to, string? reason)
    {
        EnsureEditable();
        Apply(date, from, to, reason);
    }

    public void CorrectByAdmin(DateOnly date, TimeOnly from, TimeOnly to, string? reason)
    {
        if (!IsLive) throw new DomainException($"This request is {Status} and cannot be edited.");
        Apply(date, from, to, reason);
    }

    public bool Overlaps(DateOnly date, TimeOnly from, TimeOnly to) =>
        IsLive && Date == date && from < ToTime && FromTime < to;

    private void Apply(DateOnly date, TimeOnly from, TimeOnly to, string? reason)
    {
        if (to <= from) throw new DomainException("The end time must be after the start time.");
        var minutes = (int)(to - from).TotalMinutes;
        if (minutes > MonthlyLimitMinutes)
            throw new DomainException($"A permission cannot be longer than {MonthlyLimitMinutes / 60} hours.");

        Date = date;
        FromTime = from;
        ToTime = to;
        DurationMinutes = minutes;
        Reason = Guard.Required(reason, "Reason", ReasonMaxLength);
    }
}
