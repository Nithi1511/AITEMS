using System.Globalization;
using System.Security.Claims;
using AITEMS.Application.Auth;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AITEMS.Web.Security;

/// <summary>Turns a signed-in user into the claims stored in the sign-in cookie.</summary>
public static class PrincipalFactory
{
    public static ClaimsPrincipal Create(SignedInUser user, DateTimeOffset checkedAt)
    {
        var claims = new List<Claim>
        {
            new(AppClaims.EmployeeId, user.EmployeeId.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(AppClaims.FullName, user.FullName),
            new(AppClaims.CheckedAt, checkedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Role, AppRoles.Employee),
        };
        if (user.IsAdmin) claims.Add(new Claim(ClaimTypes.Role, AppRoles.Admin));
        if (user.IsManager) claims.Add(new Claim(ClaimTypes.Role, AppRoles.Manager));
        if (!string.IsNullOrEmpty(user.PhotoPath)) claims.Add(new Claim(AppClaims.PhotoPath, user.PhotoPath));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
