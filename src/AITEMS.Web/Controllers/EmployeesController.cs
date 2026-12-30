using AITEMS.Application.Abstractions;
using AITEMS.Application.Employees;
using AITEMS.Application.Masters;
using AITEMS.Web.Models.Employees;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class EmployeesController(
    IEmployeeService employees,
    IDepartmentService departments,
    IDesignationService designations,
    IClock clock) : ModalFormController
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await employees.ListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var employee = await employees.GetAsync(id, cancellationToken);
        ViewData["Age"] = employee.AgeOn(clock.Today);
        return PartialView("_Details", employee);
    }

    /// <summary>Designations of one department, for the dependent dropdown on the form.</summary>
    [HttpGet]
    public async Task<IActionResult> Designations(Guid departmentId, CancellationToken cancellationToken) =>
        Json(await designations.LookupByDepartmentAsync(departmentId, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) =>
        PartialView(FormView, await WithLookupsAsync(new EmployeeFormModel { DateOfJoining = clock.Today }, cancellationToken));

    [HttpPost]
    public async Task<IActionResult> Create(EmployeeFormModel model, CancellationToken cancellationToken)
    {
        await WithLookupsAsync(model, cancellationToken);
        var signInUrl = Url.Action("Login", "Account", null, Request.Scheme)!;
        return await SaveAsync(model,
            () => employees.CreateAsync(model.ToDetails(), signInUrl, cancellationToken),
            "The employee was added and their sign-in details were emailed to them.");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var model = EmployeeFormModel.From(await employees.GetAsync(id, cancellationToken));
        return PartialView(FormView, await WithLookupsAsync(model, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, EmployeeFormModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        await WithLookupsAsync(model, cancellationToken);
        return await SaveAsync(model, () => employees.UpdateAsync(id, model.ToDetails(), cancellationToken), "The employee was updated.");
    }

    [HttpPost]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        RunAndRedirectAsync(() => employees.DeleteAsync(id, cancellationToken), "The employee was deleted.");

    private async Task<EmployeeFormModel> WithLookupsAsync(EmployeeFormModel model, CancellationToken cancellationToken)
    {
        model.Departments = await departments.LookupAsync(cancellationToken);
        model.Designations = model.DepartmentId is { } departmentId
            ? await designations.LookupByDepartmentAsync(departmentId, cancellationToken)
            : [];
        model.Managers = await employees.ManagerLookupAsync(model.Id, cancellationToken);
        return model;
    }
}
