using AITEMS.Application.Leave;
using AITEMS.Application.Requests;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Infrastructure.Persistence;
using AITEMS.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Tests.Application;

/// <summary>"Today" in these tests is Monday 4 January 2027.</summary>
public sealed class LeaveServiceTests : IAsyncLifetime, IDisposable
{
    private readonly TestDatabase _database = new();
    private Employee _admin = null!, _manager = null!, _employee = null!, _outsider = null!;
    private LeaveType _casual = null!, _unlimited = null!;
    private readonly RecordingEmailSender _emails = new();

    public async Task InitializeAsync()
    {
        _admin = await _database.AddEmployeeAsync("A001", "admin@example.com", isAdmin: true);
        _manager = await _database.AddEmployeeAsync("M001", "manager@example.com", isManager: true);
        _employee = await _database.AddEmployeeAsync("E001", "employee@example.com", managerId: _manager.Id);
        _outsider = await _database.AddEmployeeAsync("M002", "other.manager@example.com", isManager: true);

        await using var db = _database.NewContext();
        _casual = db.LeaveTypes.Add(new LeaveType("Casual Leave", 12, LeavePeriod.Yearly)).Entity;
        _unlimited = db.LeaveTypes.Add(new LeaveType("Loss of Pay", 0, LeavePeriod.Yearly)).Entity;
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
    public void Dispose() => _database.Dispose();

    private LeaveService As(Employee who, AppDbContext db)
    {
        _database.CurrentUser.EmployeeId = who.Id;
        _database.CurrentUser.IsAdmin = who.IsAdmin;
        _database.CurrentUser.IsManager = who.IsManager;
        return new LeaveService(db, _database.CurrentUser, _database.Clock, new RequestNotifier(db, _database.CurrentUser, _emails, new FixedAppLinks()));
    }

    [Fact]
    public async Task Applying_emails_the_manager_and_the_admins_with_a_link_to_the_approvals_page()
    {
        await using var db = _database.NewContext();

        await As(_employee, db).ApplyAsync(Input(11, 12));

        Assert.Equal(new[] { _admin.Email, _manager.Email }, _emails.Sent.Select(e => e.To).Order());
        var email = _emails.Sent.First();
        Assert.Contains("new leave request from Test E001", email.Subject);
        Assert.Contains("Test E001 applied for Casual Leave for 11 Jan 2027 to 12 Jan 2027 (2 days).", email.HtmlBody);
        Assert.Contains("Family function", email.HtmlBody);
        Assert.Contains("href=\"https://ems.test/LeaveApprovals\"", email.HtmlBody);
    }

    [Fact]
    public async Task Approving_emails_the_employee_with_a_link_to_their_leave()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));
        _emails.Sent.Clear();

        await As(_manager, db).ApproveAsync(id);

        var email = Assert.Single(_emails.Sent);
        Assert.Equal(_employee.Email, email.To);
        Assert.Contains("your leave request was approved", email.Subject);
        Assert.Contains("Your Casual Leave for 11 Jan 2027 (1 day) was approved.", email.HtmlBody);
        Assert.Contains("href=\"https://ems.test/Leave\"", email.HtmlBody);
    }

    [Fact]
    public async Task Declining_emails_the_employee_with_the_reason()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));
        _emails.Sent.Clear();

        await As(_manager, db).DeclineAsync(id, "Release week");

        var email = Assert.Single(_emails.Sent);
        Assert.Equal(_employee.Email, email.To);
        Assert.Contains("your leave request was declined", email.Subject);
        Assert.Contains("Release week", email.HtmlBody);
    }

    [Fact]
    public async Task An_admin_who_approves_their_own_leave_is_not_emailed_about_it()
    {
        await using var db = _database.NewContext();
        var id = await As(_admin, db).ApplyAsync(Input(11, 11));
        _emails.Sent.Clear();

        await As(_admin, db).ApproveAsync(id);

        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task A_refused_application_emails_nobody()
    {
        await using var db = _database.NewContext();

        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(3, 3))); // a day in the past

        Assert.Empty(_emails.Sent);
    }

    [Fact]
    public async Task Leave_entered_by_an_admin_emails_nobody()
    {
        await using var db = _database.NewContext();

        await As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(11, 12));

        Assert.Empty(_emails.Sent);
    }

    private static DateOnly Jan(int day) => new(2027, 1, day);

    private LeaveInput Input(int from, int to, DayPortion portion = DayPortion.FullDay, LeaveType? type = null) =>
        new((type ?? _casual).Id, Jan(from), portion, Jan(to), portion, "Family function");

    private async Task<List<Notification>> NotificationsForAsync(Employee who)
    {
        await using var db = _database.NewContext();
        return await db.Notifications.Where(n => n.RecipientId == who.Id).ToListAsync();
    }

    [Fact]
    public async Task Applying_creates_a_pending_request_and_tells_the_manager_and_the_admins()
    {
        await using var db = _database.NewContext();

        var id = await As(_employee, db).ApplyAsync(Input(11, 12));

        var mine = Assert.Single(await As(_employee, db).MyRequestsAsync());
        Assert.Equal((id, RequestStatus.Pending, 2m, "Casual Leave", false), (mine.Id, mine.Status, mine.NumberOfDays, mine.LeaveTypeName, mine.EnteredByAdmin));
        var note = Assert.Single(await NotificationsForAsync(_manager));
        Assert.Equal("Test E001 applied for Casual Leave for 11 Jan 2027 to 12 Jan 2027 (2 days).", note.Message);
        Assert.Equal(note.Message, Assert.Single(await NotificationsForAsync(_admin)).Message);
    }

    [Fact]
    public async Task Someone_without_a_manager_is_approved_by_the_admins()
    {
        await using var db = _database.NewContext();

        await As(_manager, db).ApplyAsync(Input(11, 11));

        Assert.Single(await NotificationsForAsync(_admin));
        Assert.Single(await As(_admin, db).ForApprovalAsync(RequestStatus.Pending));
    }

    [Theory]
    [InlineData(4)] // today
    [InlineData(2)] // a past day
    public async Task An_employee_cannot_apply_for_today_or_the_past(int day)
    {
        await using var db = _database.NewContext();
        var error = await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(day, 5)));
        Assert.Equal("Leave can only be applied for dates after today.", error.Message);
    }

    [Fact]
    public async Task Tomorrow_is_the_first_day_an_employee_can_apply_for()
    {
        await using var db = _database.NewContext();
        await As(_employee, db).ApplyAsync(Input(5, 5));
    }

    [Fact]
    public async Task The_days_skip_sundays_and_off_saturdays_but_count_working_saturdays()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);

        // Fri 8, Sat 9 (working), Sun 10, Mon 11  -> 3 days
        var first = await service.ApplyAsync(Input(8, 11));
        // Fri 15, Sat 16 (off), Sun 17, Mon 18 -> 2 days
        var second = await service.ApplyAsync(Input(15, 18));

        Assert.Equal(3, (await service.GetAsync(first)).NumberOfDays);
        Assert.Equal(2, (await service.GetAsync(second)).NumberOfDays);
    }

    [Fact]
    public async Task A_leave_made_only_of_days_off_is_refused()
    {
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(16, 17)));
    }

    [Fact]
    public async Task Leaves_cannot_overlap_but_two_halves_of_one_day_can_be_taken_separately()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);
        await service.ApplyAsync(Input(11, 13));
        await service.ApplyAsync(Input(14, 14, DayPortion.FirstHalf));

        await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(13, 14)));
        await Assert.ThrowsAsync<DomainException>(() => service.ApplyAsync(Input(14, 14, DayPortion.FirstHalf)));
        await service.ApplyAsync(Input(14, 14, DayPortion.SecondHalf));
    }

    [Fact]
    public async Task A_declined_or_cancelled_leave_frees_its_dates()
    {
        await using var db = _database.NewContext();
        var declined = await As(_employee, db).ApplyAsync(Input(11, 11));
        var cancelled = await As(_employee, db).ApplyAsync(Input(12, 12));
        await As(_manager, db).DeclineAsync(declined, "Release week");
        await As(_employee, db).CancelAsync(cancelled);

        await As(_employee, db).ApplyAsync(Input(11, 12));
    }

    [Fact]
    public async Task The_balance_counts_pending_and_approved_days_and_cannot_be_exceeded()
    {
        await using var db = _database.NewContext();
        var service = As(_employee, db);
        var approved = await service.ApplyAsync(Input(5, 8));       // 4 days
        await service.ApplyAsync(Input(11, 15));                    // 5 days, stays pending
        await As(_manager, db).ApproveAsync(approved);

        var balance = (await As(_employee, db).BalanceAsync(_employee.Id)).Single(b => b.LeaveTypeId == _casual.Id);
        Assert.Equal((12m, 4m, 5m, 3m), (balance.Allowed, balance.Approved, balance.Pending, balance.Remaining));

        var error = await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).ApplyAsync(Input(18, 21))); // 4 days, 3 left
        Assert.Equal("Only 3 days of Casual Leave are left, and these dates need 4 days.", error.Message);
        await As(_employee, db).ApplyAsync(Input(18, 20));
    }

    [Fact]
    public async Task A_leave_type_with_zero_days_has_no_limit()
    {
        await using var db = _database.NewContext();
        await As(_employee, db).ApplyAsync(new LeaveInput(_unlimited.Id, Jan(5), DayPortion.FullDay, new DateOnly(2027, 2, 26), DayPortion.FullDay, "Long break"));

        var balance = (await As(_employee, db).BalanceAsync(_employee.Id)).Single(b => b.LeaveTypeId == _unlimited.Id);
        Assert.Null(balance.Allowed);
        Assert.Null(balance.Remaining);
    }

    [Fact]
    public async Task An_employee_can_edit_only_their_own_pending_request()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));

        await As(_employee, db).EditAsync(id, Input(12, 13));
        Assert.Equal(2, (await As(_employee, db).GetAsync(id)).NumberOfDays);

        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).EditAsync(id, Input(14, 14)));
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).EditAsync(id, Input(4, 4))); // today
        await As(_manager, db).ApproveAsync(id);
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).EditAsync(id, Input(14, 14)));
    }

    [Fact]
    public async Task The_manager_approves_and_the_employee_is_told()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));

        await As(_manager, db).ApproveAsync(id);

        var item = await As(_employee, db).GetAsync(id);
        Assert.Equal((RequestStatus.Approved, "Test M001"), (item.Status, item.DecidedByName));
        Assert.Equal("Your Casual Leave for 11 Jan 2027 (1 day) was approved.", Assert.Single(await NotificationsForAsync(_employee)).Message);
    }

    [Fact]
    public async Task Declining_needs_a_reason_and_the_employee_sees_it()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));

        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).DeclineAsync(id, " "));
        await As(_manager, db).DeclineAsync(id, "Release week");

        var item = await As(_employee, db).GetAsync(id);
        Assert.Equal((RequestStatus.Declined, "Release week"), (item.Status, item.DeclineReason));
        Assert.Single(await NotificationsForAsync(_employee));
    }

    [Fact]
    public async Task Only_the_employees_manager_or_an_admin_can_see_and_decide_a_request()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));

        Assert.Empty(await As(_outsider, db).ForApprovalAsync(null));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).ApproveAsync(id));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).GetAsync(id));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_employee, db).ApproveAsync(id)); // not their own either

        Assert.Single(await As(_manager, db).ForApprovalAsync(RequestStatus.Pending));
        Assert.Single(await As(_admin, db).ForApprovalAsync(null));
        await As(_admin, db).ApproveAsync(id);
    }

    [Fact]
    public async Task Only_an_admin_can_decline_a_leave_that_is_already_approved()
    {
        await using var db = _database.NewContext();
        var id = await As(_employee, db).ApplyAsync(Input(11, 11));
        await As(_manager, db).ApproveAsync(id);

        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).DeclineAsync(id, "Changed my mind"));
        await As(_admin, db).DeclineAsync(id, "Audit week");

        Assert.Equal(RequestStatus.Declined, (await As(_employee, db).GetAsync(id)).Status);
    }

    [Fact]
    public async Task An_admin_can_enter_a_leave_for_an_employee_even_for_past_dates_and_it_is_approved_at_once()
    {
        _database.Clock.Now = new DateTime(2027, 1, 20, 10, 0, 0);
        await using var db = _database.NewContext();

        var id = await As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(11, 12));

        var item = await As(_admin, db).GetAsync(id);
        Assert.Equal((RequestStatus.Approved, true, "Test A001"), (item.Status, item.EnteredByAdmin, item.DecidedByName));
        Assert.Equal("Casual Leave for 11 Jan 2027 to 12 Jan 2027 (2 days) was entered for you.", Assert.Single(await NotificationsForAsync(_employee)).Message);
        Assert.Empty(await NotificationsForAsync(_manager));
        Assert.Single(await As(_admin, db).AllAsync());
    }

    [Fact]
    public async Task Entering_and_correcting_leave_for_others_is_for_admins_only_and_still_respects_overlaps_and_balance()
    {
        await using var db = _database.NewContext();
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).EnterForEmployeeAsync(_employee.Id, Input(11, 11)));
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).AllAsync());

        var id = await As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(11, 12));
        await Assert.ThrowsAsync<DomainException>(() => As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(12, 13)));
        await Assert.ThrowsAsync<DomainException>(() => As(_admin, db).EnterForEmployeeAsync(_employee.Id, Input(18, 30))); // 11 days, 10 left

        await As(_admin, db).CorrectAsync(id, Input(11, 13));
        Assert.Equal(3, (await As(_admin, db).GetAsync(id)).NumberOfDays);
        await Assert.ThrowsAsync<DomainException>(() => As(_manager, db).CorrectAsync(id, Input(11, 11)));
    }

    [Fact]
    public async Task An_employee_can_cancel_a_pending_or_future_leave_but_not_one_that_has_started()
    {
        await using var db = _database.NewContext();
        var pending = await As(_employee, db).ApplyAsync(Input(5, 5));
        var future = await As(_employee, db).ApplyAsync(Input(11, 11));
        var started = await As(_employee, db).ApplyAsync(Input(6, 8));
        await As(_manager, db).ApproveAsync(future);
        await As(_manager, db).ApproveAsync(started);

        _database.Clock.Now = new DateTime(2027, 1, 7, 9, 0, 0);
        await As(_employee, db).CancelAsync(pending);
        await As(_employee, db).CancelAsync(future);
        await Assert.ThrowsAsync<DomainException>(() => As(_employee, db).CancelAsync(started));
        await Assert.ThrowsAsync<NotFoundException>(() => As(_outsider, db).CancelAsync(started));

        await As(_admin, db).CancelAsync(started);
        Assert.All(await As(_employee, db).MyRequestsAsync(), r => Assert.Equal(RequestStatus.Cancelled, r.Status));
    }

    [Fact]
    public async Task Leave_cannot_start_before_the_date_of_joining()
    {
        await using var db = _database.NewContext();
        var input = new LeaveInput(_casual.Id, new DateOnly(2024, 12, 30), DayPortion.FullDay, new DateOnly(2024, 12, 31), DayPortion.FullDay, "Old leave");
        await Assert.ThrowsAsync<DomainException>(() => As(_admin, db).EnterForEmployeeAsync(_employee.Id, input));
    }
}
