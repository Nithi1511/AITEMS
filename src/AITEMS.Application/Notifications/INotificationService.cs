namespace AITEMS.Application.Notifications;

/// <summary>The signed-in employee's in-app notifications.</summary>
public interface INotificationService
{
    Task<NotificationSummary> SummaryAsync(int take, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationItem>> ListAsync(int take, CancellationToken cancellationToken = default);

    /// <summary>Marks one notification as read and says which screen it belongs to.</summary>
    Task<NotificationTarget> OpenAsync(Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(CancellationToken cancellationToken = default);
}
