using AITEMS.Application.Employees;
using AITEMS.Application.Leave;
using AITEMS.Web.Models.Leave;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using AITEMS.Web.Extensions;
using AITEMS.Web.Services.Export;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>Admin screen: every leave in the company, and entering a leave on an employee's behalf.</summary>
[Authorize(Roles = AppRoles.Admin)]
public class LeaveEntryController(ILeaveService leave, IEmployeeService employees) : LeaveFormControllerBase(leave)
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await Leave.AllAsync(cancellationToken));

    /// <summary>Downloads every leave as Excel or PDF, narrowed by the page's search text.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(string? format, string? q, DateOnly? from, DateOnly? to, CancellationToken cancellationToken) =>
        this.ExportFile(format, q, RequestExports.Leave("All leave", "Every employee" + RequestExports.DatesText(from, to),
            (await Leave.AllAsync(cancellationToken)).Between(from, to)), "leave");

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        PartialView(FormView, await PrepareAsync(new LeaveFormModel(), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(LeaveFormModel model, CancellationToken cancellationToken)
    {
        await PrepareAsync(model, cancellationToken);
        if (model.EmployeeId is null) ModelState.AddModelError(nameof(model.EmployeeId), "Choose an employee.");
        return await SaveAsync(model,
            () => Leave.EnterForEmployeeAsync(model.EmployeeId!.Value, model.ToInput(), cancellationToken),
            "The leave was entered and approved.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken) =>
        PartialView(FormView, await PrepareAsync(LeaveFormModel.From(await Leave.GetAsync(id, cancellationToken)), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, LeaveFormModel model, CancellationToken cancellationToken)
    {
        var existing = await Leave.GetAsync(id, cancellationToken);
        model.Id = id;
        model.EmployeeId = existing.EmployeeId;
        model.EmployeeName = $"{existing.EmployeeName} ({existing.EmployeeCode})";
        await PrepareAsync(model, cancellationToken);
        return await SaveAsync(model, () => Leave.CorrectAsync(id, model.ToInput(), cancellationToken), "The leave was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => Leave.CancelAsync(id, cancellationToken), "The leave was cancelled.");

    private async Task<LeaveFormModel> PrepareAsync(LeaveFormModel model, CancellationToken cancellationToken)
    {
        model.ForEmployee = true;
        model.Employees = await employees.ActiveLookupAsync(cancellationToken);
        return await WithLookupsAsync(model, cancellationToken);
    }
}
