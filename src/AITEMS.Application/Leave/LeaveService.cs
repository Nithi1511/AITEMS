using AITEMS.Application.Abstractions;
using AITEMS.Application.Masters;
using AITEMS.Application.Requests;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Leave;

public class LeaveService(IAppDbContext db, ICurrentUser currentUser, IClock clock, IRequestNotifier notifier) : ILeaveService
{
    private Guid Me => currentUser.EmployeeId ?? throw new DomainException("You are not signed in.");

    // ---------- reading ----------

    public async Task<IReadOnlyList<LookupItem>> LeaveTypeLookupAsync(CancellationToken cancellationToken = default) =>
        await db.LeaveTypes.AsNoTracking().OrderBy(t => t.Name).Select(t => new LookupItem(t.Id, t.Name)).ToListAsync(cancellationToken);

    public Task<IReadOnlyList<LeaveItem>> MyRequestsAsync(CancellationToken cancellationToken = default)
    {
        var me = Me;
        return ListAsync(db.LeaveRequests.Where(r => r.EmployeeId == me), cancellationToken);
    }

    public Task<IReadOnlyList<LeaveItem>> ForApprovalAsync(RequestStatus? status, CancellationToken cancellationToken = default)
    {
        var me = Me;
        var query = db.LeaveRequests.AsQueryable();
        if (!currentUser.IsAdmin) query = query.Where(r => r.Employee!.ManagerId == me);
        if (status is { } wanted) query = query.Where(r => r.Status == wanted);
        return ListAsync(query, cancellationToken);
    }

    public Task<IReadOnlyList<LeaveItem>> AllAsync(CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        return ListAsync(db.LeaveRequests, cancellationToken);
    }

    public async Task<LeaveItem> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = (await ListAsync(db.LeaveRequests.Where(r => r.Id == id), cancellationToken)).FirstOrDefault()
                   ?? throw new NotFoundException("The leave request");
        if (item.EmployeeId == Me || currentUser.IsAdmin) return item;
        if (await db.Employees.AnyAsync(e => e.Id == item.EmployeeId && e.ManagerId == Me, cancellationToken)) return item;
        throw new NotFoundException("The leave request");
    }

    public async Task<IReadOnlyList<LeaveBalance>> BalanceAsync(Guid employeeId, CancellationToken cancellationToken = default)
    {
        var joined = await db.Employees.Where(e => e.Id == employeeId).Select(e => (DateOnly?)e.DateOfJoining).FirstOrDefaultAsync(cancellationToken)
                     ?? throw new NotFoundException("The employee");
        var today = clock.Today;
        var types = await db.LeaveTypes.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);
        var taken = await LiveDaysInYearAsync(employeeId, today.Year, null, cancellationToken);

        return types.Select(type => new LeaveBalance(
            type.Id, type.Name, type.Period, LeaveAllowance.For(type, joined, today),
            taken.Where(t => t.LeaveTypeId == type.Id && t.Status == RequestStatus.Approved).Sum(t => t.NumberOfDays),
            taken.Where(t => t.LeaveTypeId == type.Id && t.Status == RequestStatus.Pending).Sum(t => t.NumberOfDays))).ToList();
    }

    // ---------- applying and changing ----------

    public async Task<Guid> ApplyAsync(LeaveInput input, CancellationToken cancellationToken = default)
    {
        var employee = await FindEmployeeAsync(Me, cancellationToken);
        var span = input.ToSpan();
        var type = await EnsureAllowedAsync(employee, input.LeaveTypeId, span, null, selfService: true, cancellationToken);

        var request = new LeaveRequest(employee.Id, type.Id, span, input.Reason);
        db.LeaveRequests.Add(request);
        await notifier.NotifyApproversAsync(employee, NotificationKind.LeaveRequest, request.Id,
            $"{employee.FullName} applied for {Describe(type, request)}.", input.Reason, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendEmailsAsync(cancellationToken);
        return request.Id;
    }

    public async Task EditAsync(Guid id, LeaveInput input, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        if (request.EmployeeId != Me) throw new NotFoundException("The leave request");

        var span = input.ToSpan();
        var type = await EnsureAllowedAsync(request.Employee!, input.LeaveTypeId, span, request.Id, selfService: true, cancellationToken);
        request.Edit(type.Id, span, input.Reason);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<Guid> EnterForEmployeeAsync(Guid employeeId, LeaveInput input, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var employee = await FindEmployeeAsync(employeeId, cancellationToken);
        if (!employee.IsActive) throw new DomainException("Leave cannot be entered for an inactive employee.");

        var span = input.ToSpan();
        var type = await EnsureAllowedAsync(employee, input.LeaveTypeId, span, null, selfService: false, cancellationToken);
        var request = LeaveRequest.EnteredByAdmin(employee.Id, type.Id, span, input.Reason, Me, clock.Now);
        db.LeaveRequests.Add(request);
        notifier.NotifyEmployee(employee.Id, NotificationKind.LeaveRequest, request.Id, $"{Describe(type, request)} was entered for you.");
        await db.SaveChangesAsync(cancellationToken);
        return request.Id;
    }

    public async Task CorrectAsync(Guid id, LeaveInput input, CancellationToken cancellationToken = default)
    {
        EnsureAdmin();
        var request = await FindAsync(id, cancellationToken);
        var span = input.ToSpan();
        var type = await EnsureAllowedAsync(request.Employee!, input.LeaveTypeId, span, request.Id, selfService: false, cancellationToken);
        request.CorrectByAdmin(type.Id, span, input.Reason);
        notifier.NotifyEmployee(request.EmployeeId, NotificationKind.LeaveRequest, request.Id, $"Your leave was changed to {Describe(type, request)}.");
        await db.SaveChangesAsync(cancellationToken);
    }

    // ---------- deciding ----------

    public async Task ApproveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        EnsureMayDecide(request);
        request.Approve(Me, clock.Now);
        notifier.NotifyDecision(request.Employee!, NotificationKind.LeaveRequest, request.Id, approved: true, $"Your {Describe(request.LeaveType!, request)} was approved.");
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendEmailsAsync(cancellationToken);
    }

    public async Task DeclineAsync(Guid id, string? reason, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        EnsureMayDecide(request);
        request.Decline(Me, clock.Now, reason, currentUser.IsAdmin);
        notifier.NotifyDecision(request.Employee!, NotificationKind.LeaveRequest, request.Id, approved: false, $"Your {Describe(request.LeaveType!, request)} was declined.", reason);
        await db.SaveChangesAsync(cancellationToken);
        await notifier.SendEmailsAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var request = await FindAsync(id, cancellationToken);
        var own = request.EmployeeId == Me;
        if (!own && !currentUser.IsAdmin) throw new NotFoundException("The leave request");
        if (!currentUser.IsAdmin && request.Status == RequestStatus.Approved && request.FromDate <= clock.Today)
            throw new DomainException("An approved leave that has already started cannot be cancelled. Ask an admin.");

        request.Cancel(Me, clock.Now);
        notifier.NotifyEmployee(request.EmployeeId, NotificationKind.LeaveRequest, request.Id, $"Your {Describe(request.LeaveType!, request)} was cancelled.");
        await db.SaveChangesAsync(cancellationToken);
    }

    // ---------- rules ----------

    /// <summary>Checks everything that depends on other data: the type, the dates, overlaps and the balance.</summary>
    private async Task<LeaveType> EnsureAllowedAsync(Employee employee, Guid leaveTypeId, LeaveSpan span, Guid? exceptRequestId,
        bool selfService, CancellationToken cancellationToken)
    {
        var type = await db.LeaveTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == leaveTypeId, cancellationToken)
                   ?? throw new DomainException("Choose a leave type.");

        // Employees plan ahead: today and past dates are closed. An admin entering a leave may use any date.
        if (selfService && span.From <= clock.Today)
            throw new DomainException("Leave can only be applied for dates after today.");
        if (span.From < employee.DateOfJoining)
            throw new DomainException("The leave cannot start before the date of joining.");

        var days = LeaveDayCalculator.CountDays(span);
        if (days <= 0) throw new DomainException("The selected dates contain no working days.");

        var nearby = await db.LeaveRequests.AsNoTracking()
            .Where(r => r.EmployeeId == employee.Id && r.Id != exceptRequestId
                        && (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Approved)
                        && r.FromDate <= span.To && r.ToDate >= span.From)
            .ToListAsync(cancellationToken);
        if (nearby.FirstOrDefault(r => r.Overlaps(span)) is { } clash)
            throw new DomainException($"There is already a {clash.Status.ToString().ToLowerInvariant()} leave for {DescribeDates(clash)}.");

        if (LeaveAllowance.For(type, employee.DateOfJoining, span.From) is { } allowed)
        {
            var taken = await LiveDaysInYearAsync(employee.Id, span.From.Year, exceptRequestId, cancellationToken);
            var left = allowed - taken.Where(t => t.LeaveTypeId == type.Id).Sum(t => t.NumberOfDays);
            if (days > left)
                throw new DomainException($"Only {Days(Math.Max(0, left))} of {type.Name} {(left == 1 ? "is" : "are")} left, and these dates need {Days(days)}.");
        }

        return type;
    }

    private void EnsureAdmin()
    {
        if (!currentUser.IsAdmin) throw new DomainException("Only an admin can do this.");
    }

    /// <summary>An admin may decide any request; a manager only their own team's, never their own.</summary>
    private void EnsureMayDecide(LeaveRequest request)
    {
        if (currentUser.IsAdmin) return;
        if (request.Employee!.ManagerId != Me) throw new NotFoundException("The leave request");
    }

    // ---------- helpers ----------

    private sealed record TakenDays(Guid LeaveTypeId, RequestStatus Status, decimal NumberOfDays);

    /// <summary>Pending and approved days whose leave starts in the given year.</summary>
    private async Task<List<TakenDays>> LiveDaysInYearAsync(Guid employeeId, int year, Guid? exceptRequestId, CancellationToken cancellationToken)
    {
        var first = new DateOnly(year, 1, 1);
        var last = new DateOnly(year, 12, 31);
        return await db.LeaveRequests.AsNoTracking()
            .Where(r => r.EmployeeId == employeeId && r.Id != exceptRequestId
                        && (r.Status == RequestStatus.Pending || r.Status == RequestStatus.Approved)
                        && r.FromDate >= first && r.FromDate <= last)
            .Select(r => new TakenDays(r.LeaveTypeId, r.Status, r.NumberOfDays))
            .ToListAsync(cancellationToken);
    }

    private async Task<LeaveRequest> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.LeaveRequests.Include(r => r.Employee).Include(r => r.LeaveType).FirstOrDefaultAsync(r => r.Id == id, cancellationToken)
        ?? throw new NotFoundException("The leave request");

    private async Task<Employee> FindEmployeeAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken) ?? throw new NotFoundException("The employee");

    private async Task<IReadOnlyList<LeaveItem>> ListAsync(IQueryable<LeaveRequest> query, CancellationToken cancellationToken) =>
        await query.AsNoTracking()
            .OrderByDescending(r => r.FromDate).ThenByDescending(r => r.CreatedAt)
            .Select(r => new LeaveItem(
                r.Id, r.EmployeeId, r.Employee!.FirstName + " " + r.Employee.LastName, r.Employee.EmployeeCode,
                r.LeaveTypeId, r.LeaveType!.Name, r.FromDate, r.FromPortion, r.ToDate, r.ToPortion, r.NumberOfDays,
                r.Reason, r.Status, r.DeclineReason,
                db.Employees.Where(e => e.Id == r.DecidedBy).Select(e => e.FirstName + " " + e.LastName).FirstOrDefault(),
                r.CreatedAt, r.CreatedBy != r.EmployeeId))
            .ToListAsync(cancellationToken);

    private static string Describe(LeaveType type, LeaveRequest request) =>
        $"{type.Name} for {DescribeDates(request)} ({Days(request.NumberOfDays)})";

    private static string DescribeDates(LeaveRequest request) =>
        request.FromDate == request.ToDate ? $"{request.FromDate:dd MMM yyyy}" : $"{request.FromDate:dd MMM yyyy} to {request.ToDate:dd MMM yyyy}";

    private static string Days(decimal days) => $"{days:0.#} {(days <= 1 ? "day" : "days")}";
}
