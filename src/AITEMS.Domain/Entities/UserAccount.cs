using AITEMS.Domain.Common;

namespace AITEMS.Domain.Entities;

/// <summary>The sign-in identity of one employee.</summary>
public class UserAccount : BaseEntity
{
    public const int UserNameMaxLength = 100;

    /// <summary>A new password may not repeat any of this many most recent ones.</summary>
    public const int PasswordHistoryDepth = 3;

    private readonly List<PasswordHistory> _passwordHistory = [];

    private UserAccount() { }

    public UserAccount(Guid employeeId, string userName, string passwordHash)
    {
        if (employeeId == Guid.Empty) throw new DomainException("Employee is required.");
        EmployeeId = employeeId;
        ChangeUserName(userName);
        SetPasswordHash(passwordHash);
    }

    public Guid EmployeeId { get; private set; }
    public Employee? Employee { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime? LastLoginAt { get; private set; }
    public IReadOnlyCollection<PasswordHistory> PasswordHistory => _passwordHistory;

    public void ChangeUserName(string userName) =>
        UserName = Guard.Required(userName, "User name", UserNameMaxLength).ToLowerInvariant();

    /// <summary>Hashes of the passwords a new one must differ from, newest first.</summary>
    public IEnumerable<string> RecentPasswordHashes() =>
        _passwordHistory.OrderByDescending(h => h.CreatedAt).Take(PasswordHistoryDepth).Select(h => h.PasswordHash);

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash)) throw new DomainException("Password is required.");
        PasswordHash = passwordHash;
        _passwordHistory.Add(new PasswordHistory(Id, passwordHash));
    }

    public void RecordLogin(DateTime at) => LastLoginAt = at;
}
