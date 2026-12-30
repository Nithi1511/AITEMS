using AITEMS.Domain.Enums;

namespace AITEMS.Application.Abstractions;

/// <summary>Full web addresses of application pages, for links placed in emails.</summary>
public interface IAppLinks
{
    /// <summary>The page where a request of this kind is approved, or null when no address is known.</summary>
    string? ApprovalsPage(NotificationKind kind);

    /// <summary>The page where an employee sees their own requests of this kind, or null when no address is known.</summary>
    string? MyRequestsPage(NotificationKind kind);
}
