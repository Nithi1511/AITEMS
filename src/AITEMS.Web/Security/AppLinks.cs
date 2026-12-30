using AITEMS.Application.Abstractions;
using AITEMS.Domain.Enums;

namespace AITEMS.Web.Security;

/// <summary>Builds page addresses from the address the current visitor is using, so links also work behind a tunnel or proxy.</summary>
public class AppLinks(IHttpContextAccessor accessor) : IAppLinks
{
    public string? ApprovalsPage(NotificationKind kind) => Page(kind == NotificationKind.PermissionRequest ? "PermissionApprovals" : "LeaveApprovals");

    public string? MyRequestsPage(NotificationKind kind) => Page(kind == NotificationKind.PermissionRequest ? "Permission" : "Leave");

    private string? Page(string page)
    {
        var request = accessor.HttpContext?.Request;
        return request is null ? null : $"{request.Scheme}://{request.Host}{request.PathBase}/{page}";
    }
}
