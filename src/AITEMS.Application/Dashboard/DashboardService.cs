using AITEMS.Application.Abstractions;
using AITEMS.Application.Leave;
using AITEMS.Application.Permissions;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Dashboard;

public interface IDashboardService
{
    /// <summary>Everything the dashboard shows the signed-in person, according to their role.</summary>
    Task<DashboardData> GetAsync(CancellationToken cancellationToken = default);
}

public class DashboardService(
    IAppDbContext db, ICurrentUser currentUser, IClock clock, ILeaveService leave, IPermissionService permissions) : IDashboardService
{
    /// <summary>How far ahead the "coming up" panel looks.</summary>
    public const int ComingUpDays = 14;

    public async Task<DashboardData> GetAsync(CancellationToken cancellationToken = default)
    {
        var me = currentUser.EmployeeId ?? throw new DomainException("You are not signed in.");
        var today = clock.Today;
        var scope = currentUser.IsAdmin ? DashboardScope.Company : currentUser.IsManager ? DashboardScope.MyTeam : DashboardScope.Mine;

        var leaves = Scoped(db.LeaveRequests, scope, me);
        var permissionRequests = Scoped(db.PermissionRequests, scope, me);

        var myLeave = await leave.MyRequestsAsync(cancellationToken);
        var myPermissions = await permissions.MyRequestsAsync(cancellationToken);

        return new DashboardData(
            today,
            scope,
            await leave.BalanceAsync(me, cancellationToken),
            await permissions.UsageAsync(me, cancellationToken),
            myLeave.Count(r => r.Status == RequestStatus.Pending) + myPermissions.Count(r => r.Status == RequestStatus.Pending),
            myLeave.Where(r => r.Status == RequestStatus.Approved && r.To >= today).OrderBy(r => r.From).FirstOrDefault(),
            await LeaveDaysByMonthAsync(leaves, today.Year, cancellationToken),
            await PermissionMinutesByMonthAsync(permissionRequests, today.Year, cancellationToken),
            scope == DashboardScope.Mine ? null : await TeamAsync(scope, me, leaves, permissionRequests, today, cancellationToken));
    }

    /// <summary>Narrows requests to the employee's own, their team's, or leaves the whole company.</summary>
    private static IQueryable<T> Scoped<T>(IQueryable<T> requests, DashboardScope scope, Guid me) where T : RequestBase => scope switch
    {
        DashboardScope.Company => requests,
        DashboardScope.MyTeam => requests.Where(r => r.Employee!.ManagerId == me),
        _ => requests.Where(r => r.EmployeeId == me),
    };

    private async Task<TeamOverview> TeamAsync(DashboardScope scope, Guid me, IQueryable<LeaveRequest> leaves,
        IQueryable<PermissionRequest> permissionRequests, DateOnly today, CancellationToken cancellationToken)
    {
        var people = scope == DashboardScope.Company ? db.Employees : db.Employees.Where(e => e.ManagerId == me);
        var until = today.AddDays(ComingUpDays);
        var approved = leaves.AsNoTracking().Where(r => r.Status == RequestStatus.Approved);

        return new TeamOverview(
            await people.CountAsync(e => e.Status == EmployeeStatus.Active, cancellationToken),
            await leaves.CountAsync(r => r.Status == RequestStatus.Pending, cancellationToken),
            await permissionRequests.CountAsync(r => r.Status == RequestStatus.Pending, cancellationToken),
            await ToAbsences(approved.Where(r => r.FromDate <= today && r.ToDate >= today).OrderBy(r => r.Employee!.FirstName)).ToListAsync(cancellationToken),
            await ToAbsences(approved.Where(r => r.FromDate > today && r.FromDate <= until).OrderBy(r => r.FromDate)).Take(8).ToListAsync(cancellationToken));
    }

    private static IQueryable<Absence> ToAbsences(IQueryable<LeaveRequest> requests) =>
        requests.Select(r => new Absence(r.Employee!.FirstName + " " + r.Employee.LastName, r.LeaveType!.Name, r.FromDate, r.FromPortion, r.ToDate, r.ToPortion));

    /// <summary>Approved leave days, counted in the month the leave starts.</summary>
    private static async Task<IReadOnlyList<decimal>> LeaveDaysByMonthAsync(IQueryable<LeaveRequest> leaves, int year, CancellationToken cancellationToken)
    {
        var (first, last) = (new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        var rows = await leaves.AsNoTracking()
            .Where(r => r.Status == RequestStatus.Approved && r.FromDate >= first && r.FromDate <= last)
            .Select(r => new { r.FromDate, r.NumberOfDays })
            .ToListAsync(cancellationToken);
        return Enumerable.Range(1, 12).Select(month => rows.Where(r => r.FromDate.Month == month).Sum(r => r.NumberOfDays)).ToList();
    }

    private static async Task<IReadOnlyList<int>> PermissionMinutesByMonthAsync(IQueryable<PermissionRequest> requests, int year, CancellationToken cancellationToken)
    {
        var (first, last) = (new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
        var rows = await requests.AsNoTracking()
            .Where(r => r.Status == RequestStatus.Approved && r.Date >= first && r.Date <= last)
            .Select(r => new { r.Date, r.DurationMinutes })
            .ToListAsync(cancellationToken);
        return Enumerable.Range(1, 12).Select(month => rows.Where(r => r.Date.Month == month).Sum(r => r.DurationMinutes)).ToList();
    }
}
