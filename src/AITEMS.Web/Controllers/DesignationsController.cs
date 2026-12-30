using AITEMS.Application.Masters;
using AITEMS.Web.Models.Masters;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class DesignationsController(IDesignationService designations, IDepartmentService departments) : ModalFormController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await designations.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        PartialView(FormView, await WithDepartmentsAsync(new DesignationFormModel(), cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(DesignationFormModel model, CancellationToken cancellationToken)
    {
        await WithDepartmentsAsync(model, cancellationToken);
        return await SaveAsync(model,
            () => designations.CreateAsync(model.Name, model.DepartmentId!.Value, cancellationToken),
            "The designation was added.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var designation = await designations.GetAsync(id, cancellationToken);
        var model = new DesignationFormModel { Id = designation.Id, Name = designation.Name, DepartmentId = designation.DepartmentId };
        return PartialView(FormView, await WithDepartmentsAsync(model, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, DesignationFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        await WithDepartmentsAsync(model, cancellationToken);
        return await SaveAsync(model,
            () => designations.UpdateAsync(id, model.Name, model.DepartmentId!.Value, cancellationToken),
            "The designation was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => designations.DeleteAsync(id, cancellationToken), "The designation was deleted.");

    private async Task<DesignationFormModel> WithDepartmentsAsync(DesignationFormModel model, CancellationToken cancellationToken)
    {
        model.Departments = await departments.LookupAsync(cancellationToken);
        return model;
    }
}
