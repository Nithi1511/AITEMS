using System.Security.Claims;
using AITEMS.Application.Abstractions;

namespace AITEMS.Web.Security;

/// <summary>Reads the signed-in employee from the cookie claims of the current request.</summary>
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? EmployeeId =>
        Guid.TryParse(Principal?.FindFirstValue(AppClaims.EmployeeId), out var id) ? id : null;

    public bool IsAdmin => Principal?.IsInRole(AppRoles.Admin) == true;

    public bool IsManager => Principal?.IsInRole(AppRoles.Manager) == true;
}
