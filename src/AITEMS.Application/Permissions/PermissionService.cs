using AITEMS.Application.Abstractions;
using AITEMS.Application.Requests;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Permissions;

public class PermissionService(IAppDbContext db, ICurrentUser currentUser, IClock clock, IRequestNotifier notifier) : IPermissionService
{
    private const NotificationKind Kind = NotificationKind.PermissionRequest;

    private Guid Me => currentUser.EmployeeId ?? throw new DomainException("You are not signed in.");

    // ---------- reading ----------

    public Task<IReadOnlyList<PermissionItem>> MyRequestsAsync(CancellationToken cancellationToken = default)
    {
        var me = Me;
        return ListAsync(db.PermissionRequests.Where(r => r.EmployeeId == me), cancellationToken);
    }

    public Task<IReadOnlyList<PermissionItem>> ForApprovalAsync(RequestStatus? status, CancellationToken cancellationToken = default)
    {
        var me = Me;
        var query = db.PermissionRequests.AsQueryable();
        if (!currentUser.IsAdmin) query = query.Where(r => r.Employee!.ManagerId == me);
        if (status is { } wanted) query = query.Where(r => r.Status == wanted);
        return ListAsync(query, cancellationToken);
    }

    public Task<IReadOnlyList<PermissionItem>> AllAsync(CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        return ListAsync(db.PermissionRequests, cancellationToken);
    }

    public async Task<PermissionItem> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = (await ListAsync(db.PermissionRequests.Where(r => r.Id == id), cancellationToken)).FirstOrDefault()
                   ?? throw new NotFoundException("The permission request");
        if (item.EmployeeId == Me || currentUser.IsAdmin) return item;
        if (await db.Employees.AnyAsync(e => e.Id == item.EmployeeId && e.ManagerId == Me, cancellationToken)) return item;
        throw new NotFoundException("The permission request");
    }

    public async Task<PermissionUsage> UsageAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var today = clock.Today;
        var taken = await LiveMinutesInMonthAsync(employeeId, today, null, cancellationToken);
        return new PermissionUsage(today.Year, today.Month,
            taken.Where(t => t.Status == RequestStatus.Approved).Sum(t => t.Minutes),
            taken.Where(t => t.Status == RequestStatus.Pending).Sum(t => t.Minutes));
    }

    // ---------- applying and changing ----------

    public async Task<Guid> ApplyAsync(PermissionInput input, CancellationToken cancellationToken = default)
    {
        var employee = await FindEmployeeAsync(Me, cancellationToken);
        var request = new PermissionRequest(employee.Id, input.Date, input.From, input.To, input.Reason);
        await EnsureAllowedAsync(employee, request, selfService: true, cancellationToken);

        db.PermissionRequests.Add(request);
        await notifier.NotifyApproversAsync(employee, Kind, request.Id, $"{employee.FullName} asked for a permission on {Describe(request)}.", input.Reason, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendEmailsAsync(cancellationToken);
        return request.Id;
    }

    public async Task EditAsync(Guid id, PermissionInput input, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        if (request.EmployeeId != Me) throw new NotFoundException("The permission request");

        request.Edit(input.Date, input.From, input.To, input.Reason);
        await EnsureAllowedAsync(request.Employee!, request, selfService: true, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> EnterForEmployeeAsync(Guid employeeId, PermissionInput input, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var employee = await FindEmployeeAsync(employeeId, cancellationToken);
        if (!employee.IsActive) throw new DomainException("A permission cannot be entered for an inactive employee.");

        var request = PermissionRequest.EnteredByAdmin(employee.Id, input.Date, input.From, input.To, input.Reason, Me, clock.Now);
        await EnsureAllowedAsync(employee, request, selfService: false, cancellationToken);
        db.PermissionRequests.Add(request);
        notifier.NotifyEmployee(employee.Id, Kind, request.Id, $"A permission on {Describe(request)} was entered for you.");
        await db.SaveChangesAsync(cancellationToken);
        return request.Id;
    }

    public async Task CorrectAsync(Guid id, PermissionInput input, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var request = await FindAsync(id, cancellationToken);
        request.CorrectByAdmin(input.Date, input.From, input.To, input.Reason);
        await EnsureAllowedAsync(request.Employee!, request, selfService: false, cancellationToken);
        notifier.NotifyEmployee(request.EmployeeId, Kind, request.Id, $"Your permission was changed to {Describe(request)}.");
        await db.SaveChangesAsync(cancellationToken);
    }

    // ---------- deciding ----------

    public async Task ApproveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        EnsureMayDecide(request);
        request.Approve(Me, clock.Now);
        notifier.NotifyDecision(request.Employee!, Kind, request.Id, approved: true, $"Your permission on {Describe(request)} was approved.");
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendEmailsAsync(cancellationToken);
    }

    public async Task DeclineAsync(Guid id, string? reason, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        EnsureMayDecide(request);
        request.Decline(Me, clock.Now, reason, currentUser.IsAdmin);
        notifier.NotifyDecision(request.Employee!, Kind, request.Id, approved: false, $"Your permission on {Describe(request)} was declined.", reason);
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendEmailsAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        var own = request.EmployeeId == Me;
        if (!own && !currentUser.IsAdmin) throw new NotFoundException("The permission request");
        if (!currentUser.IsAdmin && request.Status == RequestStatus.Approved && request.Date.ToDateTime(request.FromTime) <= clock.Now)
            throw new DomainException("An approved permission that has already started cannot be cancelled. Ask an admin.");

        request.Cancel(Me, clock.Now);
        notifier.NotifyEmployee(request.EmployeeId, Kind, request.Id, $"Your permission on {Describe(request)} was cancelled.");
        await db.SaveChangesAsync(cancellationToken);
    }

    // ---------- rules ----------

    /// <summary>
    /// Checks everything that depends on other data: the date, overlaps and the monthly limit.
    /// A leave on the same date is not checked on purpose: leave and permission may share a date.
    /// </summary>
    private async Task EnsureAllowedAsync(Employee employee, PermissionRequest request, bool selfService, CancellationToken cancellationToken)
    {
        // Employees cannot ask for a time that has already begun. An admin entering a permission may use any date.
        if (selfService && request.Date.ToDateTime(request.FromTime) <= clock.Now)
            throw new DomainException("A permission can only be asked for a time that has not started yet.");
        if (request.Date < employee.DateOfJoining)
            throw new DomainException("The permission cannot be before the date of joining.");
        if (!WorkCalendar.IsWorkingDay(request.Date))
            throw new DomainException($"{request.Date:dd MMM yyyy} is not a working day.");

        var sameDay = await db.PermissionRequests.AsNoTracking()
            .Where(r => r.EmployeeId == employee.Id && r.Id != request.Id && r.Date == request.Date
                        && (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Approved))
            .ToListAsync(cancellationToken);
        if (sameDay.FirstOrDefault(r => r.Overlaps(request.Date, request.FromTime, request.ToTime)) is { } clash)
            throw new DomainException($"There is already a {clash.Status.ToString().ToLowerInvariant()} permission on {Describe(clash)}.");

        var taken = await LiveMinutesInMonthAsync(employee.Id, request.Date, request.Id, cancellationToken);
        var left = PermissionRequest.MonthlyLimitMinutes - taken.Sum(t => t.Minutes);
        if (request.DurationMinutes > left)
        {
            var limit = $"the limit is {Duration(PermissionRequest.MonthlyLimitMinutes)} a month";
            throw new DomainException(left <= 0
                ? $"No permission time is left for {request.Date:MMMM yyyy} ({limit})."
                : $"Only {Duration(left)} of permission is left for {request.Date:MMMM yyyy} ({limit}), and this needs {Duration(request.DurationMinutes)}.");
        }
    }

    private void EnsureAdmin()
    {
        if (!currentUser.IsAdmin) throw new DomainException("Only an admin can do this.");
    }

    /// <summary>An admin may decide any request; a manager only their own team's, never their own.</summary>
    private void EnsureMayDecide(PermissionRequest request)
    {
        if (currentUser.IsAdmin) return;
        if (request.Employee!.ManagerId != Me) throw new NotFoundException("The permission request");
    }

    // ---------- helpers ----------

    private sealed record TakenMinutes(RequestStatus Status, int Minutes);

    /// <summary>Pending and approved minutes in the calendar month of the given date.</summary>
    private async Task<List<TakenMinutes>> LiveMinutesInMonthAsync(Guid employeeId, DateOnly inMonth, Guid? exceptRequestId, CancellationToken cancellationToken)
    {
        var first = new DateOnly(inMonth.Year, inMonth.Month, 1);
        var last = first.AddMonths(1).AddDays(-1);
        return await db.PermissionRequests.AsNoTracking()
            .Where(r => r.EmployeeId == employeeId && r.Id != exceptRequestId
                        && (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Approved)
                        && r.Date >= first && r.Date <= last)
            .Select(r => new TakenMinutes(r.Status, r.DurationMinutes))
            .ToListAsync(cancellationToken);
    }

    private async Task<PermissionRequest> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.PermissionRequests.Include(r => r.Employee).FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
        ?? throw new NotFoundException("The permission request");

    private async Task<Employee> FindEmployeeAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw new NotFoundException("The employee");

    private async Task<IReadOnlyList<PermissionItem>> ListAsync(IQueryable<PermissionRequest> query, CancellationToken cancellationToken) =>
        await query.AsNoTracking()
            .OrderByDescending(r => r.Date).ThenByDescending(r => r.FromTime)
            .Select(r => new PermissionItem(
                r.Id, r.EmployeeId, r.Employee!.FirstName + " " + r.Employee.LastName, r.Employee.EmployeeCode,
                r.Date, r.FromTime, r.ToTime, r.DurationMinutes, r.Reason, r.Status, r.DeclineReason,
                db.Employees.Where(e => e.Id == r.DecidedBy).Select(e => e.FirstName + " " + e.LastName).FirstOrDefault(),
                r.CreatedAt, r.CreatedBy != r.EmployeeId))
            .ToListAsync(cancellationToken);

    private static string Describe(PermissionRequest request) =>
        $"{request.Date:dd MMM yyyy}, {request.FromTime:hh\\:mm tt} to {request.ToTime:hh\\:mm tt} ({Duration(request.DurationMinutes)})";

    private static string Duration(int minutes) =>
        minutes < 60 ? $"{minutes} min" : minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
}
