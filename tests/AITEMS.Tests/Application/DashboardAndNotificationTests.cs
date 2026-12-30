using AITEMS.Application.Dashboard;
using AITEMS.Application.Leave;
using AITEMS.Application.Notifications;
using AITEMS.Application.Permissions;
using AITEMS.Application.Requests;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence;
using AITEMS.Tests.Support;

namespace AITEMS.Tests.Application;

/// <summary>"Now" in these tests is Monday 4 January 2027, 10:00.</summary>
public sealed class DashboardAndNotificationTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _database = new();
    private Employee _admin = null!, _manager = null!, _employee = null!, _other = null!;
    private LeaveType _casual = null!;

    public async Task InitializeAsync()
    {
        _admin = await _database.AddEmployeeAsync("A001", "admin@example.com", isAdmin: true);
        _manager = await _database.AddEmployeeAsync("M001", "manager@example.com", isManager: true);
        _employee = await _database.AddEmployeeAsync("E001", "employee@example.com", managerId: _manager.Id);
        _other = await _database.AddEmployeeAsync("E002", "other@example.com"); // reports to nobody

        await using var db = _database.NewContext();
        _casual = db.LeaveTypes.Add(new LeaveType("Casual Leave", 12, LeavePeriod.Yearly)).Entity;
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _database.Dispose();

    private void SignIn(Employee who)
    {
        _database.CurrentUser.EmployeeId = who.Id;
        _database.CurrentUser.IsAdmin = who.IsAdmin;
        _database.CurrentUser.IsManager = who.IsManager;
    }

    private LeaveService Leave(Employee who, AppDbContext db) { SignIn(who); return new(db, _database.CurrentUser, _database.Clock, new RequestNotifier(db, _database.CurrentUser)); }
    private PermissionService Permissions(Employee who, AppDbContext db) { SignIn(who); return new(db, _database.CurrentUser, _database.Clock, new RequestNotifier(db, _database.CurrentUser)); }
    private NotificationService Notifications(Employee who, AppDbContext db) { SignIn(who); return new(db, _database.CurrentUser); }

    private DashboardService Dashboard(Employee who, AppDbContext db)
    {
        var leave = Leave(who, db);
        return new DashboardService(db, _database.CurrentUser, _database.Clock, leave, Permissions(who, db));
    }

    private LeaveInput LeaveOn(int from, int to) => new(_casual.Id, new DateOnly(2027, 1, from), DayPortion.FullDay, new DateOnly(2027, 1, to), DayPortion.FullDay, "Trip");
    private static PermissionInput PermissionOn(int day) => new(new DateOnly(2027, 1, day), new TimeOnly(15, 0), new TimeOnly(16, 30), "Bank");

    /// <summary>The employee has an approved leave today-ish, one coming up, one pending; the other employee has leave too.</summary>
    private async Task SeedRequestsAsync(AppDbContext db)
    {
        await Leave(_admin, db).EnterForEmployeeAsync(_employee.Id, LeaveOn(4, 5));       // on leave today, 2 days
        var soon = await Leave(_employee, db).ApplyAsync(LeaveOn(11, 12));                // coming up once approved, 2 days
        await Leave(_manager, db).ApproveAsync(soon);
        await Leave(_employee, db).ApplyAsync(LeaveOn(25, 25));                           // pending
        await Leave(_admin, db).EnterForEmployeeAsync(_other.Id, LeaveOn(6, 6));          // someone outside the manager's team
        var permission = await Permissions(_employee, db).ApplyAsync(PermissionOn(5));    // 90 min, approved
        await Permissions(_manager, db).ApproveAsync(permission);
        await Permissions(_employee, db).ApplyAsync(new PermissionInput(new DateOnly(2027, 1, 7), new TimeOnly(10, 0), new TimeOnly(10, 30), "Bank")); // pending
    }

    [Fact]
    public async Task An_employee_sees_only_their_own_figures()
    {
        await using var db = _database.NewContext();
        await SeedRequestsAsync(db);

        var data = await Dashboard(_employee, db).GetAsync();

        Assert.Equal(DashboardScope.Mine, data.Scope);
        Assert.Null(data.Team);
        Assert.Equal(2, data.MyPendingRequests);
        Assert.Equal(new DateOnly(2027, 1, 4), data.NextLeave!.From);
        Assert.Equal(4, data.LeaveDaysByMonth[0]);
        Assert.Equal(90, data.PermissionMinutesByMonth[0]);
        Assert.Equal(0, data.LeaveDaysByMonth.Skip(1).Sum());
        Assert.Equal((90, 30), (data.PermissionUsage.ApprovedMinutes, data.PermissionUsage.PendingMinutes));
        Assert.Equal(4, data.LeaveBalances.Single().Approved);
    }

    [Fact]
    public async Task A_manager_sees_their_team_and_what_waits_for_them()
    {
        await using var db = _database.NewContext();
        await SeedRequestsAsync(db);

        var data = await Dashboard(_manager, db).GetAsync();

        Assert.Equal(DashboardScope.MyTeam, data.Scope);
        Assert.Equal((1, 1, 1), (data.Team!.ActiveEmployees, data.Team.PendingLeaveApprovals, data.Team.PendingPermissionApprovals));
        Assert.Equal("Test E001", Assert.Single(data.Team.OnLeaveToday).EmployeeName);
        Assert.Equal(new DateOnly(2027, 1, 11), Assert.Single(data.Team.ComingUp).From);
        Assert.Equal(4, data.LeaveDaysByMonth[0]); // the other employee's day is not the manager's business
        Assert.Equal(0, data.MyPendingRequests);
        Assert.Null(data.NextLeave);
    }

    [Fact]
    public async Task An_admin_sees_the_whole_company()
    {
        await using var db = _database.NewContext();
        await SeedRequestsAsync(db);

        var data = await Dashboard(_admin, db).GetAsync();

        Assert.Equal(DashboardScope.Company, data.Scope);
        Assert.Equal(4, data.Team!.ActiveEmployees);
        Assert.Equal(5, data.LeaveDaysByMonth[0]);
        Assert.Equal(["Test E002", "Test E001"], data.Team.ComingUp.Select(a => a.EmployeeName));
    }

    [Fact]
    public async Task The_bell_counts_unread_messages_and_shows_the_newest_first()
    {
        await using var db = _database.NewContext();
        await Leave(_employee, db).ApplyAsync(LeaveOn(11, 11));
        _database.Clock.Now = _database.Clock.Now.AddMinutes(5);
        await Permissions(_employee, db).ApplyAsync(PermissionOn(5));

        var summary = await Notifications(_manager, db).SummaryAsync(10);

        Assert.Equal(2, summary.UnreadCount);
        Assert.Equal([NotificationKind.PermissionRequest, NotificationKind.LeaveRequest], summary.Latest.Select(n => n.Kind));
        Assert.All(summary.Latest, n => Assert.Equal("Test E001", n.SenderName));
        Assert.Equal(0, (await Notifications(_employee, db).SummaryAsync(10)).UnreadCount);
    }

    [Fact]
    public async Task Opening_a_message_marks_it_read_and_points_to_the_right_screen()
    {
        await using var db = _database.NewContext();
        var id = await Leave(_employee, db).ApplyAsync(LeaveOn(11, 11));

        var forManager = (await Notifications(_manager, db).ListAsync(10)).Single();
        Assert.Equal(new NotificationTarget(NotificationKind.LeaveRequest, OwnRequest: false, Pending: true), await Notifications(_manager, db).OpenAsync(forManager.Id));
        Assert.Equal(0, (await Notifications(_manager, db).SummaryAsync(10)).UnreadCount);

        await Leave(_manager, db).ApproveAsync(id);
        var forEmployee = (await Notifications(_employee, db).ListAsync(10)).Single();
        Assert.Equal(new NotificationTarget(NotificationKind.LeaveRequest, OwnRequest: true, Pending: false), await Notifications(_employee, db).OpenAsync(forEmployee.Id));
    }

    [Fact]
    public async Task Nobody_can_open_someone_elses_message_and_mark_all_read_touches_only_your_own()
    {
        await using var db = _database.NewContext();
        var id = await Leave(_employee, db).ApplyAsync(LeaveOn(11, 11));
        await Leave(_manager, db).ApproveAsync(id);
        await Leave(_employee, db).ApplyAsync(LeaveOn(12, 12));
        var managers = (await Notifications(_manager, db).ListAsync(10)).First();

        await Assert.ThrowsAsync<NotFoundException>(() => Notifications(_employee, db).OpenAsync(managers.Id));

        await Notifications(_employee, db).MarkAllReadAsync();
        Assert.Equal(0, (await Notifications(_employee, db).SummaryAsync(10)).UnreadCount);
        Assert.Equal(2, (await Notifications(_manager, db).SummaryAsync(10)).UnreadCount);
    }
}
