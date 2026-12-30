using AITEMS.Application.Permissions;
using AITEMS.Domain.Enums;
using AITEMS.Web.Models.Permissions;
using AITEMS.Web.Models.Requests;
using AITEMS.Web.Extensions;
using AITEMS.Web.Security;
using AITEMS.Web.Services.Export;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>Managers decide their team's permission requests; admins decide anyone's.</summary>
[Authorize(Roles = AppRoles.AdminOrManager)]
public class PermissionApprovalsController(IPermissionService permissions) : ModalFormController
{
    private const string DeclineView = "_Decline";

    /// <param name="status">Pending by default; "All" shows every status.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? status, CancellationToken cancellationToken)
    {
        var filter = Filter(status);

        return View(new PermissionApprovalsViewModel
        {
            Requests = await permissions.ForApprovalAsync(filter, cancellationToken),
            Status = filter,
            IsAdmin = User.IsInRole(AppRoles.Admin),
        });
    }

    /// <summary>Downloads the list as Excel or PDF, with the same status filter and search text as the page.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(string? format, string? status, string? q, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var filter = Filter(status);
        var table = RequestExports.Permissions("Permission approvals", $"Status: {filter?.ToString() ?? "All"}{RequestExports.DatesText(from, to)}",
            (await permissions.ForApprovalAsync(filter, cancellationToken)).Between(from, to));
        return this.ExportFile(format, q, table, "permission-approvals");
    }

    private static RequestStatus? Filter(string? status) =>
        string.Equals(status, "All", StringComparison.OrdinalIgnoreCase) ? null
        : Enum.TryParse<RequestStatus>(status, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed) ? parsed
        : RequestStatus.Pending;

    [HttpPost]
    public Task<IActionResult> Approve(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => permissions.ApproveAsync(id, cancellationToken), "The permission request was approved.");

    [HttpGet]
    public async Task<IActionResult> Decline(Guid id, CancellationToken cancellationToken) =>
        PartialView(DeclineView, await DeclineModelAsync(new DeclineFormModel { Id = id }, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Decline(Guid id, DeclineFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        await DeclineModelAsync(model, cancellationToken);
        return await SaveAsync(model, () => permissions.DeclineAsync(id, model.Reason, cancellationToken), "The permission request was declined.", DeclineView);
    }

    private async Task<DeclineFormModel> DeclineModelAsync(DeclineFormModel model, CancellationToken cancellationToken)
    {
        var item = await permissions.GetAsync(model.Id, cancellationToken);
        model.Summary = $"{item.EmployeeName} · Permission · {PermissionText.When(item)} · {PermissionText.Duration(item.DurationMinutes)}";
        return model;
    }
}
