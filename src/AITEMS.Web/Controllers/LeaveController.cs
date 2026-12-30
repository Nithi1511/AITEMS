using AITEMS.Application.Abstractions;
using AITEMS.Application.Leave;
using AITEMS.Web.Models.Leave;
using AITEMS.Web.Extensions;
using AITEMS.Web.Services.Export;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>The signed-in employee's own leave: balance, requests, apply, edit and cancel.</summary>
public class LeaveController(ILeaveService leave, ICurrentUser currentUser, IClock clock) : LeaveFormControllerBase(leave)
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(new MyLeaveViewModel
    {
        Balances = await Leave.BalanceAsync(currentUser.EmployeeId!.Value, cancellationToken),
        Requests = await Leave.MyRequestsAsync(cancellationToken),
        Today = clock.Today,
    });

    /// <summary>Downloads my own leave as Excel or PDF, narrowed by the page's search text.</summary>
    [HttpGet]
    public async Task<IActionResult> Export(string? format, string? q, DateOnly? from, DateOnly? to, CancellationToken cancellationToken) =>
        this.ExportFile(format, q, RequestExports.Leave("My leave", (User.Identity?.Name ?? string.Empty) + RequestExports.DatesText(from, to),
            (await Leave.MyRequestsAsync(cancellationToken)).Between(from, to), withEmployee: false), "my-leave");

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var tomorrow = clock.Today.AddDays(1);
        return PartialView(FormView, await PrepareAsync(new LeaveFormModel { FromDate = tomorrow, ToDate = tomorrow }, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Create(LeaveFormModel model, CancellationToken cancellationToken)
    {
        await PrepareAsync(model, cancellationToken);
        return await SaveAsync(model, () => Leave.ApplyAsync(model.ToInput(), cancellationToken), "Your leave request was sent for approval.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken) =>
        PartialView(FormView, await PrepareAsync(LeaveFormModel.From(await Leave.GetAsync(id, cancellationToken)), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, LeaveFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        await PrepareAsync(model, cancellationToken);
        return await SaveAsync(model, () => Leave.EditAsync(id, model.ToInput(), cancellationToken), "Your leave request was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => Leave.CancelAsync(id, cancellationToken), "The leave request was cancelled.");

    private async Task<LeaveFormModel> PrepareAsync(LeaveFormModel model, CancellationToken cancellationToken)
    {
        model.ForEmployee = false;
        model.MinDate = clock.Today.AddDays(1);
        return await WithLookupsAsync(model, cancellationToken);
    }
}
