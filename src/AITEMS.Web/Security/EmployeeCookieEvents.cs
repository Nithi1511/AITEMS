using System.Globalization;
using AITEMS.Application.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AITEMS.Web.Security;

/// <summary>
/// Keeps a long-lived sign-in honest: every few minutes the cookie is checked against the database,
/// so a deactivated employee is signed out and a role change takes effect without signing in again.
/// </summary>
public class EmployeeCookieEvents(IAuthService authService, TimeProvider timeProvider) : CookieAuthenticationEvents
{
    private static readonly TimeSpan RecheckAfter = TimeSpan.FromMinutes(5);

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var now = timeProvider.GetUtcNow();
        if (IsFresh(context, now)) return;

        var employeeId = Guid.TryParse(context.Principal?.FindFirst(AppClaims.EmployeeId)?.Value, out var id) ? id : Guid.Empty;
        var user = employeeId == Guid.Empty ? null : await authService.FindActiveUserAsync(employeeId, context.HttpContext.RequestAborted);
        if (user is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        // The bell's background check proves nobody is at the keyboard, so it must not extend the session.
        if (IsBackgroundPoll(context.HttpContext)) return;

        context.ReplacePrincipal(PrincipalFactory.Create(user, now));
        context.ShouldRenew = true;
    }

    /// <summary>The sign-in lasts while the person is active; the bell asking for news does not count as activity.</summary>
    public override Task CheckSlidingExpiration(CookieSlidingExpirationContext context)
    {
        if (IsBackgroundPoll(context.HttpContext)) context.ShouldRenew = false;
        return Task.CompletedTask;
    }

    private static bool IsBackgroundPoll(HttpContext http) =>
        http.Request.Path.Equals(Controllers.NotificationsController.SummaryPath, StringComparison.OrdinalIgnoreCase) ||
        http.Request.Path.Equals(Controllers.NotificationsController.StreamPath, StringComparison.OrdinalIgnoreCase);

    private static bool IsFresh(CookieValidatePrincipalContext context, DateTimeOffset now)
    {
        var raw = context.Principal?.FindFirst(AppClaims.CheckedAt)?.Value;
        return long.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            && now - DateTimeOffset.FromUnixTimeSeconds(seconds) < RecheckAfter;
    }
}
