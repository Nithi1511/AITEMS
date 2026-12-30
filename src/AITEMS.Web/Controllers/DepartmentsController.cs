using AITEMS.Application.Masters;
using AITEMS.Web.Models.Masters;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class DepartmentsController(IDepartmentService departments) : ModalFormController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await departments.ListAsync(cancellationToken));

    [HttpGet]
    public IActionResult Create() => PartialView(FormView, new DepartmentFormModel());

    [HttpPost]
    public Task<IActionResult> Create(DepartmentFormModel model, CancellationToken cancellationToken) =>
        SaveAsync(model, () => departments.CreateAsync(model.Name, cancellationToken), "The department was added.");

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var department = await departments.GetAsync(id, cancellationToken);
        return PartialView(FormView, new DepartmentFormModel { Id = department.Id, Name = department.Name });
    }

    [HttpPost]
    public Task<IActionResult> Edit(Guid id, DepartmentFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        return SaveAsync(model, () => departments.UpdateAsync(id, model.Name, cancellationToken), "The department was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => departments.DeleteAsync(id, cancellationToken), "The department was deleted.");
}
