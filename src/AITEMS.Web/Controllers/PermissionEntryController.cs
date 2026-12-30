using AITEMS.Application.Employees;
using AITEMS.Application.Permissions;
using AITEMS.Web.Models.Permissions;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using AITEMS.Web.Extensions;
using AITEMS.Web.Services.Export;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>Admin screen: every permission in the company, and entering one on an employee's behalf.</summary>
[Authorize(Roles = AppRoles.Admin)]
public class PermissionEntryController(IPermissionService permissions, IEmployeeService employees) : ModalFormController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await permissions.AllAsync(cancellationToken));

    /// <summary>Downloads every permission as Excel or PDF, narrowed by the page's search text.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(string? format, string? q, DateOnly? from, DateOnly? to, CancellationToken cancellationToken) =>
        this.ExportFile(format, q, RequestExports.Permissions("All permissions", "Every employee" + RequestExports.DatesText(from, to),
            (await permissions.AllAsync(cancellationToken)).Between(from, to)), "permissions");

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        PartialView(FormView, await PrepareAsync(new PermissionFormModel(), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(PermissionFormModel model, CancellationToken cancellationToken)
    {
        await PrepareAsync(model, cancellationToken);
        if (model.EmployeeId is null) ModelState.AddModelError(nameof(model.EmployeeId), "Choose an employee.");
        return await SaveAsync(model,
            () => permissions.EnterForEmployeeAsync(model.EmployeeId!.Value, model.ToInput(), cancellationToken),
            "The permission was entered and approved.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken) =>
        PartialView(FormView, await PrepareAsync(PermissionFormModel.From(await permissions.GetAsync(id, cancellationToken)), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, PermissionFormModel model, CancellationToken cancellationToken)
    {
        var existing = await permissions.GetAsync(id, cancellationToken);
        model.Id = id;
        model.EmployeeId = existing.EmployeeId;
        model.EmployeeName = $"{existing.EmployeeName} ({existing.EmployeeCode})";
        await PrepareAsync(model, cancellationToken);
        return await SaveAsync(model, () => permissions.CorrectAsync(id, model.ToInput(), cancellationToken), "The permission was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => permissions.CancelAsync(id, cancellationToken), "The permission was cancelled.");

    private async Task<PermissionFormModel> PrepareAsync(PermissionFormModel model, CancellationToken cancellationToken)
    {
        model.ForEmployee = true;
        model.Employees = await employees.ActiveLookupAsync(cancellationToken);
        return model;
    }
}
