using AITEMS.Domain.Common;
using AITEMS.Domain.Enums;

namespace AITEMS.Domain.Entities;

/// <summary>An in-app message shown in the recipient's notification bell.</summary>
public class Notification : BaseEntity
{
    public const int MessageMaxLength = 255;

    private Notification() { }

    public Notification(Guid recipientId, Guid? senderId, NotificationKind kind, Guid requestId, string message)
    {
        if (recipientId == Guid.Empty) throw new DomainException("Recipient is required.");
        RecipientId = recipientId;
        SenderId = senderId;
        Kind = kind;
        RequestId = requestId;
        Message = Guard.Required(message, "Message", MessageMaxLength);
    }

    public Guid RecipientId { get; private set; }
    public Guid? SenderId { get; private set; }
    public Employee? Sender { get; private set; }
    public NotificationKind Kind { get; private set; }

    /// <summary>The leave or permission request this message is about.</summary>
    public Guid RequestId { get; private set; }

    public string Message { get; private set; } = string.Empty;
    public bool IsRead { get; private set; }

    public void MarkRead() => IsRead = true;
}
