namespace AITEMS.Application.Auth;

/// <summary>What the web layer needs to know about someone who just signed in.</summary>
public sealed record SignedInUser(Guid EmployeeId, string UserName, string FullName, bool IsAdmin, bool IsManager, string? PhotoPath);

public class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public int CodeLength { get; set; } = 6;
    public int CodeLifetimeMinutes { get; set; } = 10;
}
