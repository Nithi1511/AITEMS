using AITEMS.Domain.Common;

namespace AITEMS.Domain.Entities;

public class PasswordHistory : BaseEntity
{
    private PasswordHistory() { }

    internal PasswordHistory(Guid userAccountId, string passwordHash)
    {
        UserAccountId = userAccountId;
        PasswordHash = passwordHash;
    }

    public Guid UserAccountId { get; private set; }
    public string PasswordHash { get; private set; } = string.Empty;
}
