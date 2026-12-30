using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;

namespace AITEMS.Application.Leave;

/// <summary>What a person fills in to apply for, or change, a leave.</summary>
public sealed record LeaveInput(Guid LeaveTypeId, DateOnly From, DayPortion FromPortion, DateOnly To, DayPortion ToPortion, string? Reason)
{
    public LeaveSpan ToSpan() => new(From, FromPortion, To, ToPortion);
}

/// <summary>One leave request, as shown in a list or loaded into the form.</summary>
public sealed record LeaveItem(
    Guid Id, Guid EmployeeId, string EmployeeName, string EmployeeCode, Guid LeaveTypeId, string LeaveTypeName,
    DateOnly From, DayPortion FromPortion, DateOnly To, DayPortion ToPortion, decimal NumberOfDays,
    string? Reason, RequestStatus Status, string? DeclineReason, string? DecidedByName, DateTime AppliedAt, bool EnteredByAdmin)
{
    public bool IsLive => Status is RequestStatus.Pending or RequestStatus.Approved;
}

/// <summary>An employee's position on one leave type for a year.</summary>
/// <param name="Allowed">Days entitled so far this year; null when the type has no limit.</param>
public sealed record LeaveBalance(Guid LeaveTypeId, string LeaveTypeName, LeavePeriod Period, decimal? Allowed, decimal Approved, decimal Pending)
{
    public decimal? Remaining => Allowed is { } allowed ? Math.Max(0, allowed - Approved - Pending) : null;
}
