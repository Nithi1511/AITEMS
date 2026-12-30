using AITEMS.Application.Leave;
using AITEMS.Application.Permissions;
using AITEMS.Domain.Enums;

namespace AITEMS.Application.Dashboard;

/// <summary>Whose figures the dashboard charts and team panels cover.</summary>
public enum DashboardScope { Mine, MyTeam, Company }

/// <summary>Someone who is, or will be, on approved leave.</summary>
public sealed record Absence(string EmployeeName, string LeaveTypeName, DateOnly From, DayPortion FromPortion, DateOnly To, DayPortion ToPortion);

/// <summary>Figures only an approver (manager or admin) sees.</summary>
public sealed record TeamOverview(
    int ActiveEmployees, int PendingLeaveApprovals, int PendingPermissionApprovals,
    IReadOnlyList<Absence> OnLeaveToday, IReadOnlyList<Absence> ComingUp);

public sealed record DashboardData(
    DateOnly Today,
    DashboardScope Scope,
    // The signed-in employee's own position.
    IReadOnlyList<LeaveBalance> LeaveBalances,
    PermissionUsage PermissionUsage,
    int MyPendingRequests,
    LeaveItem? NextLeave,
    // Approved leave days and permission minutes per month of the current year, January first, for the scope.
    IReadOnlyList<decimal> LeaveDaysByMonth,
    IReadOnlyList<int> PermissionMinutesByMonth,
    TeamOverview? Team);
