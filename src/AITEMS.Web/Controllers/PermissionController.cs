using AITEMS.Application.Abstractions;
using AITEMS.Application.Permissions;
using AITEMS.Web.Models.Permissions;
using AITEMS.Web.Extensions;
using AITEMS.Web.Services.Export;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>The signed-in employee's own permissions: this month's usage, requests, ask, edit and cancel.</summary>
public class PermissionController(IPermissionService permissions, ICurrentUser currentUser, IClock clock) : ModalFormController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(new MyPermissionsViewModel
    {
        Usage = await permissions.UsageAsync(currentUser.EmployeeId!.Value, cancellationToken),
        Requests = await permissions.MyRequestsAsync(cancellationToken),
        Now = clock.Now,
    });

    /// <summary>Downloads my own permissions as Excel or PDF, narrowed by the page's search text.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(string? format, string? q, DateOnly? from, DateOnly? to, CancellationToken cancellationToken) =>
        this.ExportFile(format, q, RequestExports.Permissions("My permissions", (User.Identity?.Name ?? string.Empty) + RequestExports.DatesText(from, to),
            (await permissions.MyRequestsAsync(cancellationToken)).Between(from, to), withEmployee: false), "my-permissions");

    [HttpGet]
    public IActionResult Create() => PartialView(FormView, Prepare(new PermissionFormModel { Date = clock.Today }));

    [HttpPost]
    public Task<IActionResult> Create(PermissionFormModel model, CancellationToken cancellationToken) =>
        SaveAsync(Prepare(model), () => permissions.ApplyAsync(model.ToInput(), cancellationToken), "Your permission request was sent for approval.");

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken) =>
        PartialView(FormView, Prepare(PermissionFormModel.From(await permissions.GetAsync(id, cancellationToken))));

    [HttpPost]
    public Task<IActionResult> Edit(Guid id, PermissionFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        return SaveAsync(Prepare(model), () => permissions.EditAsync(id, model.ToInput(), cancellationToken), "Your permission request was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => permissions.CancelAsync(id, cancellationToken), "The permission request was cancelled.");

    private PermissionFormModel Prepare(PermissionFormModel model)
    {
        model.ForEmployee = false;
        model.MinDate = clock.Today;
        return model;
    }
}
