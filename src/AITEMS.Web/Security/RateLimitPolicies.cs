using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace AITEMS.Web.Security;

public static class RateLimitPolicies
{
    /// <summary>Limits sign-in and password-reset attempts from one address, to slow down guessing.</summary>
    public const string Credentials = "credentials";

    public static IServiceCollection AddAppRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(Credentials, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
        });
}
