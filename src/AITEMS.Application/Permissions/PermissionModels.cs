using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;

namespace AITEMS.Application.Permissions;

/// <summary>What a person fills in to ask for, or change, a permission.</summary>
public sealed record PermissionInput(DateOnly Date, TimeOnly From, TimeOnly To, string? Reason);

/// <summary>One permission request, as shown in a list or loaded into the form.</summary>
public sealed record PermissionItem(
    Guid Id, Guid EmployeeId, string EmployeeName, string EmployeeCode, DateOnly Date, TimeOnly From, TimeOnly To, int DurationMinutes,
    string? Reason, RequestStatus Status, string? DeclineReason, string? DecidedByName, DateTime AppliedAt, bool EnteredByAdmin)
{
    public bool IsLive => Status is RequestStatus.Pending or RequestStatus.Approved;
}

/// <summary>How much of the monthly permission time an employee has used.</summary>
public sealed record PermissionUsage(int Year, int Month, int ApprovedMinutes, int PendingMinutes)
{
    public int LimitMinutes => PermissionRequest.MonthlyLimitMinutes;
    public int RemainingMinutes => Math.Max(0, LimitMinutes - ApprovedMinutes - PendingMinutes);
}
