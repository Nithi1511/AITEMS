using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using AITEMS.Domain.Services;

namespace AITEMS.Tests.Domain;

public class RequestLifecycleTests
{
    private static readonly Guid Employee = Guid.NewGuid();
    private static readonly Guid Manager = Guid.NewGuid();
    private static readonly DateTime Now = new(2027, 1, 4, 10, 0, 0);

    private static LeaveRequest NewLeave() =>
        new(Employee, Guid.NewGuid(), LeaveSpan.SingleDay(new DateOnly(2027, 1, 12)), "Family function");

    [Fact]
    public void A_new_request_is_pending_and_counts_its_days()
    {
        var leave = NewLeave();
        Assert.Equal(RequestStatus.Pending, leave.Status);
        Assert.Equal(1m, leave.NumberOfDays);
    }

    [Fact]
    public void Approving_records_who_and_when()
    {
        var leave = NewLeave();
        leave.Approve(Manager, Now);
        Assert.Equal(RequestStatus.Approved, leave.Status);
        Assert.Equal(Manager, leave.DecidedBy);
        Assert.Equal(Now, leave.DecidedAt);
    }

    [Fact]
    public void Declining_needs_a_reason() =>
        Assert.Throws<DomainException>(() => NewLeave().Decline(Manager, Now, "  ", byAdmin: false));

    [Fact]
    public void Only_an_admin_can_decline_an_approved_request()
    {
        var leave = NewLeave();
        leave.Approve(Manager, Now);
        Assert.Throws<DomainException>(() => leave.Decline(Manager, Now, "Changed plans", byAdmin: false));
        leave.Decline(Manager, Now, "Changed plans", byAdmin: true);
        Assert.Equal(RequestStatus.Declined, leave.Status);
    }

    [Fact]
    public void A_declined_request_cannot_be_approved_or_cancelled()
    {
        var leave = NewLeave();
        leave.Decline(Manager, Now, "Not possible", byAdmin: false);
        Assert.Throws<DomainException>(() => leave.Approve(Manager, Now));
        Assert.Throws<DomainException>(() => leave.Cancel(Employee, Now));
    }

    [Fact]
    public void Only_a_pending_request_can_be_edited_by_the_employee()
    {
        var leave = NewLeave();
        leave.Approve(Manager, Now);
        Assert.Throws<DomainException>(() => leave.Edit(leave.LeaveTypeId, leave.Span, "New reason"));
    }

    [Fact]
    public void A_leave_on_an_off_day_is_rejected() =>
        Assert.Throws<DomainException>(() =>
            new LeaveRequest(Employee, Guid.NewGuid(), LeaveSpan.SingleDay(new DateOnly(2027, 1, 17)), "Sunday"));

    [Fact]
    public void A_leave_entered_by_an_admin_is_already_approved()
    {
        var leave = LeaveRequest.EnteredByAdmin(Employee, Guid.NewGuid(), LeaveSpan.SingleDay(new DateOnly(2027, 1, 12)), "Sick", Manager, Now);
        Assert.Equal(RequestStatus.Approved, leave.Status);
    }

    [Fact]
    public void A_permission_stores_its_length_in_minutes()
    {
        var permission = new PermissionRequest(Employee, new DateOnly(2027, 1, 12), new TimeOnly(10, 0), new TimeOnly(11, 30), "Bank work");
        Assert.Equal(90, permission.DurationMinutes);
    }

    [Fact]
    public void A_permission_longer_than_two_hours_is_rejected() =>
        Assert.Throws<DomainException>(() =>
            new PermissionRequest(Employee, new DateOnly(2027, 1, 12), new TimeOnly(10, 0), new TimeOnly(12, 1), "Too long"));
}
