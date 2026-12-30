using AITEMS.Application.Leave;
using AITEMS.Application.Permissions;
using AITEMS.Application.Requests;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence;
using AITEMS.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Tests.Application;

/// <summary>"Now" in these tests is Monday 4 January 2027, 10:00.</summary>
public sealed class PermissionServiceTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _database = new();
    private Employee _admin = null!, _manager = null!, _employee = null!, _outsider = null!;
    private readonly RecordingEmailSender _emails = new();

    public async Task InitializeAsync()
    {
        _admin = await _database.AddEmployeeAsync("A001", "admin@example.com", isAdmin: true);
        _manager = await _database.AddEmployeeAsync("M001", "manager@example.com", isManager: true);
        _employee = await _database.AddEmployeeAsync("E001", "employee@example.com", managerId: _manager.Id);
        _outsider = await _database.AddEmployeeAsync("M002", "other.manager@example.com", isManager: true);
    }

    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _database.Dispose();

    private PermissionService As(Employee who, AppDbContext db)
    {
        _database.CurrentUser.EmployeeId = who.Id;
        _database.CurrentUser.IsAdmin = who.IsAdmin;
        _database.CurrentUser.IsManager = who.IsManager;
        return new PermissionService(db, _database.CurrentUser, _database.Clock, new RequestNotifier(db, _database.CurrentUser, _emails, new FixedAppLinks()));
    }

    [Fact]
    public async Task Approving_and_declining_email_the_employee()
    {
        await using var db = _database.NewContext();
        var approved = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:00"));
        var declined = await As(_employee, db).ApplyAsync(Input(6, "10:00", "11:00"));
        _emails.Sent.Clear();

        await As(_manager, db).ApproveAsync(approved);
        await As(_manager, db).DeclineAsync(declined, "Client call");

        Assert.All(_emails.Sent, email => Assert.Equal(_employee.Email, email.To));
        Assert.Equal(2, _emails.Sent.Count);
        Assert.Contains("your permission request was approved", _emails.Sent[0].Subject);
        Assert.Contains("href=\"https://ems.test/Permission\"", _emails.Sent[0].HtmlBody);
        Assert.Contains("your permission request was declined", _emails.Sent[1].Subject);
        Assert.Contains("Client call", _emails.Sent[1].HtmlBody);
    }

    [Fact]
    public async Task Asking_emails_the_manager_and_the_admins_with_a_link_to_the_approvals_page()
    {
        await using var db = _database.NewContext();

        await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:30"));

        Assert.Equal(new[] { _admin.Email, _manager.Email }, _emails.Sent.Select(e => e.To).Order());
        var email = _emails.Sent.First();
        Assert.Contains("new permission request from Test E001", email.Subject);
        Assert.Contains("Bank work", email.HtmlBody);
        Assert.Contains("href=\"https://ems.test/PermissionApprovals\"", email.HtmlBody);
    }

    private static PermissionInput Input(int januaryDay, string from, string to) =>
        new(new DateOnly(2027, 1, januaryDay), TimeOnly.Parse(from), TimeOnly.Parse(to), "Bank work");

    private async Task<List<string>> MessagesForAsync(Employee who)
    {
        await using var db = _database.NewContext();
        return await db.Notifications.Where(n => n.RecipientId == who.Id).Select(n => n.Message).ToListAsync();
    }

    [Fact]
    public async Task Asking_creates_a_pending_request_and_tells_the_manager()
    {
        await using var db = _database.NewContext();

        var id = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:30"));

        var mine = Assert.Single(await As(_employee, db).MyRequestsAsync());
        Assert.Equal((id, RequestStatus.Pending, 90, false), (mine.Id, mine.Status, mine.DurationMinutes, mine.EnteredByAdmin));
        Assert.Equal("Test E001 asked for a permission on 05 Jan 2027, 10:00 AM to 11:30 AM (1 h 30 min).", Assert.Single(await MessagesForAsync(_manager)));
    }

    [Fact]
    public async Task The_limit_is_two_hours_in_a_calendar_month_across_all_days()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);
        await service.ApplyAsync(Input(5, "10:00", "11:00"));
        await service.ApplyAsync(Input(12, "15:00", "15:30"));

        var usage = await service.UsageAsync(_employee.Id);
        Assert.Equal((2027, 1, 0, 90, 30), (usage.Year, usage.Month, usage.ApprovedMinutes, usage.PendingMinutes, usage.RemainingMinutes));

        var error = await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(20, "10:00", "10:45")));
        Assert.Equal("Only 30 min of permission is left for January 2027 (the limit is 2 h a month), and this needs 45 min.", error.Message);
        await service.ApplyAsync(Input(20, "10:00", "10:30"));
        var none = await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(21, "10:00", "10:01")));
        Assert.Equal("No permission time is left for January 2027 (the limit is 2 h a month).", none.Message);
    }

    [Fact]
    public async Task A_new_month_starts_with_the_full_two_hours()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);
        await service.ApplyAsync(Input(5, "10:00", "12:00"));

        await service.ApplyAsync(new PermissionInput(new DateOnly(2027, 2, 1), new TimeOnly(10, 0), new TimeOnly(12, 0), "Bank work"));
    }

    [Fact]
    public async Task Declined_and_cancelled_requests_give_their_time_back()
    {
        await using var db = _database.NewContext();
        var declined = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:00"));
        var cancelled = await As(_employee, db).ApplyAsync(Input(6, "10:00", "11:00"));
        await As(_manager, db).DeclineAsync(declined, "Client call");
        await As(_employee, db).CancelAsync(cancelled);

        await As(_employee, db).ApplyAsync(Input(7, "10:00", "12:00"));
    }

    [Fact]
    public async Task One_request_cannot_be_longer_than_two_hours_and_must_end_after_it_starts()
    {
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(5, "10:00", "12:01")));
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(5, "11:00", "11:00")));
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(5, "11:00", "10:00")));
    }

    [Fact]
    public async Task Permissions_on_the_same_day_cannot_overlap_but_can_follow_each_other()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);
        await service.ApplyAsync(Input(5, "10:00", "10:30"));

        await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(5, "10:15", "10:45")));
        await service.ApplyAsync(Input(5, "10:30", "11:00"));
    }

    [Fact]
    public async Task A_permission_and_a_leave_can_share_a_date()
    {
        await using var db = _database.NewContext();
        var type = db.LeaveTypes.Add(new LeaveType("Casual Leave", 12, LeavePeriod.Yearly)).Entity;
        await db.SaveChangesAsync();
        _database.CurrentUser.EmployeeId = _employee.Id;
        var leave = new LeaveService(db, _database.CurrentUser, _database.Clock, new RequestNotifier(db, _database.CurrentUser));
        await leave.ApplyAsync(new LeaveInput(type.Id, new DateOnly(2027, 1, 5), DayPortion.FirstHalf, new DateOnly(2027, 1, 5), DayPortion.FirstHalf, "Clinic"));

        await As(_employee, db).ApplyAsync(Input(5, "15:00", "16:00"));
    }

    [Fact]
    public async Task An_employee_can_ask_for_later_today_but_not_for_a_time_that_has_started_or_a_past_day()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);

        await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(4, "09:30", "10:30"))); // began at 09:30, now 10:00
        await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(2, "15:00", "16:00"))); // Saturday 2 January, past
        await service.ApplyAsync(Input(4, "15:00", "16:00"));
    }

    [Theory]
    [InlineData(10)] // Sunday
    [InlineData(16)] // off Saturday
    public async Task A_permission_must_be_on_a_working_day(int day)
    {
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(day, "10:00", "11:00")));
    }

    [Fact]
    public async Task A_working_saturday_is_allowed()
    {
        await using var db = _database.NewContext();
        await As(_employee, db).ApplyAsync(Input(9, "10:00", "11:00"));
    }

    [Fact]
    public async Task An_employee_can_edit_only_their_own_pending_request_and_the_limit_still_applies()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:00"));
        await As(_employee, db).ApplyAsync(Input(6, "10:00", "11:00"));

        await As(_employee, db).EditAsync(id, Input(5, "14:00", "15:00"));
        Assert.Equal(new TimeOnly(14, 0), (await As(_employee, db).GetAsync(id)).From);

        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).EditAsync(id, Input(5, "14:00", "15:30"))); // 90 + 60 > 120
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).EditAsync(id, Input(5, "14:00", "14:30")));
        await As(_manager, db).ApproveAsync(id);
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).EditAsync(id, Input(5, "14:00", "14:30")));
    }

    [Fact]
    public async Task A_failed_edit_changes_nothing()
    {
        var id = Guid.Empty;
        await using (var db = _database.NewContext())
        {
            id = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:00"));
            await As(_employee, db).ApplyAsync(Input(6, "10:00", "11:00"));
            await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).EditAsync(id, Input(5, "14:00", "15:30")));
        }

        await using var fresh = _database.NewContext();
        Assert.Equal((new TimeOnly(10, 0), 60), ((await As(_employee, fresh).GetAsync(id)).From, (await As(_employee, fresh).GetAsync(id)).DurationMinutes));
    }

    [Fact]
    public async Task The_manager_decides_and_the_employee_is_told()
    {
        await using var db = _database.NewContext();
        var approved = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:00"));
        var declined = await As(_employee, db).ApplyAsync(Input(6, "10:00", "11:00"));

        await As(_manager, db).ApproveAsync(approved);
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).DeclineAsync(declined, ""));
        await As(_manager, db).DeclineAsync(declined, "Client call");

        Assert.Equal((RequestStatus.Approved, "Test M001"), ((await As(_employee, db).GetAsync(approved)).Status, (await As(_employee, db).GetAsync(approved)).DecidedByName));
        Assert.Equal("Client call", (await As(_employee, db).GetAsync(declined)).DeclineReason);
        Assert.Equal(
            ["Your permission on 05 Jan 2027, 10:00 AM to 11:00 AM (1 h) was approved.", "Your permission on 06 Jan 2027, 10:00 AM to 11:00 AM (1 h) was declined."],
            (await MessagesForAsync(_employee)).Order());
    }

    [Fact]
    public async Task Only_the_employees_manager_or_an_admin_can_see_and_decide_a_request()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(5, "10:00", "11:00"));

        Assert.Empty(await As(_outsider, db).ForApprovalAsync(null));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).ApproveAsync(id));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).GetAsync(id));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_employee, db).ApproveAsync(id));

        Assert.Single(await As(_manager, db).ForApprovalAsync(RequestStatus.Pending));
        await As(_manager, db).ApproveAsync(id);
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).DeclineAsync(id, "Changed my mind"));
        await As(_admin, db).DeclineAsync(id, "Audit");
    }

    [Fact]
    public async Task An_admin_can_enter_and_correct_a_permission_for_an_employee_even_in_the_past_within_the_limit()
    {
        _database.Clock.Now = new DateTime(2027, 1, 20, 10, 0, 0);
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).EnterForEmployeeAsync(_employee.Id, Input(5, "10:00", "11:00")));
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).AllAsync());

        var id = await As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(5, "10:00", "11:30"));

        var item = await As(_admin, db).GetAsync(id);
        Assert.Equal((RequestStatus.Approved, true, "Test A001"), (item.Status, item.EnteredByAdmin, item.DecidedByName));
        Assert.Equal("A permission on 05 Jan 2027, 10:00 AM to 11:30 AM (1 h 30 min) was entered for you.", Assert.Single(await MessagesForAsync(_employee)));
        await Assert.ThrowsAsync<DomainException>(() => As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(6, "10:00", "11:00"))); // 90 + 60 > 120

        await As(_admin, db).CorrectAsync(id, Input(5, "10:00", "10:30"));
        Assert.Equal(30, (await As(_admin, db).GetAsync(id)).DurationMinutes);
        Assert.Single(await As(_admin, db).AllAsync());
    }

    [Fact]
    public async Task An_employee_can_cancel_a_pending_or_future_permission_but_not_one_that_has_started()
    {
        await using var db = _database.NewContext();
        var pending = await As(_employee, db).ApplyAsync(Input(5, "10:00", "10:30"));
        var future = await As(_employee, db).ApplyAsync(Input(8, "10:00", "10:30"));
        var started = await As(_employee, db).ApplyAsync(Input(6, "10:00", "10:30"));
        await As(_manager, db).ApproveAsync(future);
        await As(_manager, db).ApproveAsync(started);

        _database.Clock.Now = new DateTime(2027, 1, 6, 10, 15, 0);
        await As(_employee, db).CancelAsync(pending);
        await As(_employee, db).CancelAsync(future);
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).CancelAsync(started));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).CancelAsync(started));
        await As(_admin, db).CancelAsync(started);
    }
}
