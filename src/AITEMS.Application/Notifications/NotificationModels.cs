using AITEMS.Domain.Enums;

namespace AITEMS.Application.Notifications;

/// <summary>One message in the notification bell.</summary>
public sealed record NotificationItem(Guid Id, string Message, NotificationKind Kind, bool IsRead, DateTime CreatedAt, string? SenderName);

/// <summary>What the bell shows: how many are unread, and the newest few.</summary>
public sealed record NotificationSummary(int UnreadCount, IReadOnlyList<NotificationItem> Latest);

/// <summary>Where a notification leads when it is opened.</summary>
/// <param name="OwnRequest">True when it is about the reader's own request; false when it is one they approve.</param>
/// <param name="Pending">True while the request still waits for a decision.</param>
public sealed record NotificationTarget(NotificationKind Kind, bool OwnRequest, bool Pending);
