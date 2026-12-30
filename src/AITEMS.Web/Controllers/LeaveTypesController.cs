using AITEMS.Application.Masters;
using AITEMS.Web.Models.Masters;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class LeaveTypesController(ILeaveTypeService leaveTypes) : ModalFormController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await leaveTypes.ListAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => PartialView(FormView, new LeaveTypeFormModel());

    [HttpPost]
    public Task<IActionResult> Create(LeaveTypeFormModel model, CancellationToken cancellationToken) =>
        SaveAsync(model,
            () => leaveTypes.CreateAsync(model.Name, model.DaysAllowed!.Value, model.Period!.Value, cancellationToken),
            "The leave type was added.");

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var leaveType = await leaveTypes.GetAsync(id, cancellationToken);
        return PartialView(FormView, new LeaveTypeFormModel
        {
            Id = leaveType.Id, Name = leaveType.Name, DaysAllowed = leaveType.DaysAllowed, Period = leaveType.Period,
        });
    }

    [HttpPost]
    public Task<IActionResult> Edit(Guid id, LeaveTypeFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        return SaveAsync(model,
            () => leaveTypes.UpdateAsync(id, model.Name, model.DaysAllowed!.Value, model.Period!.Value, cancellationToken),
            "The leave type was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => leaveTypes.DeleteAsync(id, cancellationToken), "The leave type was deleted.");
}
