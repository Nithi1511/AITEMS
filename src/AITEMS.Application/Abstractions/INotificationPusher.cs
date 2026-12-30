namespace AITEMS.Application.Abstractions;

/// <summary>Tells the browsers of signed-in employees, straight away, that they have a new notification.</summary>
public interface INotificationPusher
{
    /// <summary>Called after new notifications have been saved. It must be quick and must not throw.</summary>
    void Push(IReadOnlyCollection<Guid> recipientIds);
}
