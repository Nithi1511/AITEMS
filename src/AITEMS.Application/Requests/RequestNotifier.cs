using AITEMS.Application.Abstractions;
using AITEMS.Application.Emails;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Requests;

/// <summary>Queues in-app notifications about leave and permission requests. The caller saves them with its own changes.</summary>
public interface IRequestNotifier
{
    /// <summary>Tells everyone who can approve the employee's requests: their manager and every admin.</summary>
    /// The same people are emailed once <see cref="SendEmailsAsync"/> is called.
    Task NotifyApproversAsync(Employee requester, NotificationKind kind, Guid requestId, string message, string? reason = null, CancellationToken cancellationToken = default);

    /// <summary>Sends the emails queued so far. Call it after the request has been saved, so nobody is emailed about a request that failed.</summary>
    Task SendEmailsAsync(CancellationToken cancellationToken = default);

    void NotifyEmployee(Guid employeeId, NotificationKind kind, Guid requestId, string message);

    /// <summary>
    /// Tells an employee that their request was approved or declined: a bell notification, and an email once
    /// <see cref="SendEmailsAsync"/> is called. Nothing is sent to someone who decided their own request.
    /// </summary>
    void NotifyDecision(Employee employee, NotificationKind kind, Guid requestId, bool approved, string message, string? declineReason = null);
}

/// <param name="emails">Leave out to send no emails (sample data does this).</param>
/// <param name="links">Leave out to send emails without a link to the approvals page.</param>
public class RequestNotifier(IAppDbContext db, ICurrentUser currentUser, IEmailSender? emails = null, IAppLinks? links = null) : IRequestNotifier
{
    private readonly List<EmailMessage> _queued = [];

    public async Task NotifyApproversAsync(Employee requester, NotificationKind kind, Guid requestId, string message, string? reason = null, CancellationToken cancellationToken = default)
    {
        // The manager decides the request; the admins are told as well, so they always know what is waiting.
        // The Where clause already leaves out a manager who is no longer active.
        var approvers = await db.Employees.AsNoTracking()
            .Where(e => e.Status == EmployeeStatus.Active && e.Id != requester.Id)
            .Where(e => e.Id == requester.ManagerId || e.IsAdmin)
            .Select(e => new { e.Id, e.Email, e.FirstName })
            .ToListAsync(cancellationToken);

        var what = What(kind);
        foreach (var approver in approvers)
        {
            db.Notifications.Add(new Notification(approver.Id, requester.Id, kind, requestId, message));
            if (emails is not null)
                _queued.Add(RequestEmails.NewRequest(approver.Email, approver.FirstName, what, requester.FullName, message, reason, links?.ApprovalsPage(kind)));
        }
    }

    public void NotifyDecision(Employee employee, NotificationKind kind, Guid requestId, bool approved, string message, string? declineReason = null)
    {
        if (employee.Id == currentUser.EmployeeId) return;

        NotifyEmployee(employee.Id, kind, requestId, message);
        if (emails is not null)
            _queued.Add(RequestEmails.Decision(employee.Email, employee.FirstName, What(kind), approved, message, declineReason, links?.MyRequestsPage(kind)));
    }

    private static string What(NotificationKind kind) => kind == NotificationKind.PermissionRequest ? "permission" : "leave";

    public async Task SendEmailsAsync(CancellationToken cancellationToken = default)
    {
        if (emails is null || _queued.Count == 0) return;

        var batch = _queued.ToList();
        _queued.Clear();
        // Sent together so several approvers do not add up to a long wait. The sender logs failures and never throws.
        await Task.WhenAll(batch.Select(message => emails.SendAsync(message, cancellationToken)));
    }

    public void NotifyEmployee(Guid employeeId, NotificationKind kind, Guid requestId, string message)
    {
        if (employeeId == currentUser.EmployeeId) return; // no need to tell people about their own action
        db.Notifications.Add(new Notification(employeeId, currentUser.EmployeeId, kind, requestId, message));
    }
}
