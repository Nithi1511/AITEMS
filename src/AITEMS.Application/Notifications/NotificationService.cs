using AITEMS.Application.Abstractions;
using AITEMS.Domain.Common;
using AITEMS.Domain.Entities;
using AITEMS.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AITEMS.Application.Notifications;

public class NotificationService(IAppDbContext db, ICurrentUser currentUser) : INotificationService
{
    private Guid Me => currentUser.EmployeeId ?? throw new DomainException("You are not signed in.");

    private IQueryable<Notification> Mine
    {
        get
        {
            var me = Me;
            return db.Notifications.Where(n => n.RecipientId == me);
        }
    }

    public async Task<NotificationSummary> SummaryAsync(int take, CancellationToken cancellationToken = default) =>
        new(await Mine.CountAsync(n => !n.IsRead, cancellationToken), await ListAsync(take, cancellationToken));

    public async Task<IReadOnlyList<NotificationItem>> ListAsync(int take, CancellationToken cancellationToken = default) =>
        await Mine.AsNoTracking()
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .Select(n => new NotificationItem(n.Id, n.Message, n.Kind, n.IsRead, n.CreatedAt,
                n.Sender != null ? n.Sender.FirstName + " " + n.Sender.LastName : null))
            .ToListAsync(cancellationToken);

    public async Task<NotificationTarget> OpenAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await Mine.FirstOrDefaultAsync(n => n.Id == id, cancellationToken) ?? throw new NotFoundException("The notification");
        if (!notification.IsRead)
        {
            notification.MarkRead();
            await db.SaveChangesAsync(cancellationToken);
        }

        var request = notification.Kind == NotificationKind.LeaveRequest
            ? await db.LeaveRequests.Where(r => r.Id == notification.RequestId).Select(r => new { r.EmployeeId, r.Status }).FirstOrDefaultAsync(cancellationToken)
            : await db.PermissionRequests.Where(r => r.Id == notification.RequestId).Select(r => new { r.EmployeeId, r.Status }).FirstOrDefaultAsync(cancellationToken);

        return new NotificationTarget(notification.Kind, request is null || request.EmployeeId == Me, request?.Status == RequestStatus.Pending);
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        foreach (var notification in await Mine.Where(n => !n.IsRead).ToListAsync(cancellationToken)) notification.MarkRead();
        await db.SaveChangesAsync(cancellationToken);
    }
}
