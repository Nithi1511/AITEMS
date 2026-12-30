using AITEMS.Domain.Common;

namespace AITEMS.Domain.Entities;

/// <summary>A one-time, expiring code emailed for "forgot password". Only its hash is stored.</summary>
public class PasswordResetCode : BaseEntity
{
    public const int MaxAttempts = 5;

    private PasswordResetCode() { }

    public PasswordResetCode(Guid userAccountId, string codeHash, DateTime expiresAt)
    {
        UserAccountId = userAccountId;
        CodeHash = codeHash;
        ExpiresAt = expiresAt;
    }

    public Guid UserAccountId { get; private set; }
    public string CodeHash { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? UsedAt { get; private set; }
    public int FailedAttempts { get; private set; }

    public bool IsUsable(DateTime now) => UsedAt is null && now < ExpiresAt && FailedAttempts < MaxAttempts;

    public void RecordFailedAttempt() => FailedAttempts++;

    public void MarkUsed(DateTime now) => UsedAt = now;
}
