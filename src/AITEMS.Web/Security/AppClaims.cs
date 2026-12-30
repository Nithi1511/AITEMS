using System.Security.Claims;

namespace AITEMS.Web.Security;

/// <summary>Names of the claims stored in the sign-in cookie.</summary>
public static class AppClaims
{
    public const string EmployeeId = "employee_id";
    public const string FullName = "full_name";
    public const string PhotoPath = "photo_path";

    /// <summary>When the roles in the cookie were last checked against the database (Unix seconds).</summary>
    public const string CheckedAt = "checked_at";
}

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Employee = "Employee";

    public const string AdminOrManager = Admin + "," + Manager;
}

public static class ClaimsPrincipalExtensions
{
    public static string FullName(this ClaimsPrincipal user) => user.FindFirstValue(AppClaims.FullName) ?? user.Identity?.Name ?? string.Empty;

    public static string? PhotoPath(this ClaimsPrincipal user) => user.FindFirstValue(AppClaims.PhotoPath);

    /// <summary>The most senior role, shown under the name in the top bar.</summary>
    public static string RoleLabel(this ClaimsPrincipal user) =>
        user.IsInRole(AppRoles.Admin) ? AppRoles.Admin : user.IsInRole(AppRoles.Manager) ? AppRoles.Manager : AppRoles.Employee;

    public static string Initials(this ClaimsPrincipal user) =>
        string.Concat(user.FullName().Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));
}
