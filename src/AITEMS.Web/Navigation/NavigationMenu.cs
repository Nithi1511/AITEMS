using System.Security.Claims;
using AITEMS.Web.Security;

namespace AITEMS.Web.Navigation;

/// <summary>One entry in the side menu.</summary>
/// <param name="Roles">Roles that may see the entry; empty means everyone who is signed in.</param>
public sealed record NavigationItem(string Label, string Icon, string Controller, string Action, params string[] Roles)
{
    /// <summary>Heading the entry is grouped under; null for entries at the top.</summary>
    public string? Section { get; init; }

    public bool IsVisibleTo(ClaimsPrincipal user) => Roles.Length == 0 || Roles.Any(user.IsInRole);
}

/// <summary>The side menu. Add an entry here when a new screen is built.</summary>
public static class NavigationMenu
{
    private const string LeaveSection = "Leave";
    private const string PermissionSection = "Permission";
    private const string MasterSetup = "Master Setup";

    private static readonly NavigationItem[] Items =
    [
        new("Dashboard", "dashboard", "Home", "Index"),
        new("Employees", "people", "Employees", "Index", AppRoles.Admin),
        new("My Leave", "calendar-check", "Leave", "Index") { Section = LeaveSection },
        new("Leave Approvals", "check-circle", "LeaveApprovals", "Index", AppRoles.Admin, AppRoles.Manager) { Section = LeaveSection },
        new("Leave Entry", "list", "LeaveEntry", "Index", AppRoles.Admin) { Section = LeaveSection },
        new("My Permissions", "clock", "Permission", "Index") { Section = PermissionSection },
        new("Permission Approvals", "check-circle", "PermissionApprovals", "Index", AppRoles.Admin, AppRoles.Manager) { Section = PermissionSection },
        new("Permission Entry", "list", "PermissionEntry", "Index", AppRoles.Admin) { Section = PermissionSection },
        new("Departments", "building", "Departments", "Index", AppRoles.Admin) { Section = MasterSetup },
        new("Designations", "briefcase", "Designations", "Index", AppRoles.Admin) { Section = MasterSetup },
        new("Leave Types", "calendar", "LeaveTypes", "Index", AppRoles.Admin) { Section = MasterSetup },
    ];

    public static IEnumerable<NavigationItem> For(ClaimsPrincipal user) => Items.Where(item => item.IsVisibleTo(user));
}
