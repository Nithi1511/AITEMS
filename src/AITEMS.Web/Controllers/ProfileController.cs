using AITEMS.Application.Abstractions;
using AITEMS.Application.Auth;
using AITEMS.Application.Employees;
using AITEMS.Domain.Common;
using AITEMS.Web.Extensions;
using AITEMS.Web.Models.Employees;
using AITEMS.Web.Security;
using AITEMS.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>The signed-in employee's own details: view everything, change phone, address and photo.</summary>
public class ProfileController(
    IEmployeeService employees,
    IAuthService authService,
    IProfilePhotoStore photos,
    ICurrentUser currentUser,
    IClock clock,
    TimeProvider timeProvider) : Controller
{
    private Guid EmployeeId => currentUser.EmployeeId!.Value;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await BuildAsync(cancellationToken);
        model.Phone = model.Employee.Phone;
        model.Address = model.Employee.Address;
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Index(ProfileViewModel model, CancellationToken cancellationToken)
    {
        ModelState.Remove(nameof(ProfileViewModel.Employee));
        if (ModelState.IsValid)
        {
            try
            {
                await employees.UpdateOwnContactAsync(EmployeeId, model.Phone, model.Address, cancellationToken);
                TempData[TempDataKeys.Success] = "Your profile was updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (DomainException ex)
            {
                ModelState.AddDomainError(ex);
            }
        }

        var page = await BuildAsync(cancellationToken);
        page.Phone = model.Phone;
        page.Address = model.Address;
        return View(page);
    }

    /// <summary>
    /// The request may be much larger than a photo may be, on purpose: a request over this limit is cut off
    /// before the application sees it and the browser shows a bare "error 400". With room to spare, a photo
    /// that is too big reaches the check below and the employee gets a proper message instead.
    /// </summary>
    private const long PhotoRequestLimit = 30 * 1024 * 1024;

    [HttpPost]
    [RequestSizeLimit(PhotoRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = PhotoRequestLimit)]
    public async Task<IActionResult> Photo(IFormFile? photo, CancellationToken cancellationToken)
    {
        try
        {
            if (photo is null) throw new DomainException("Choose a photo to upload.");
            var path = await photos.SaveAsync(EmployeeId, photo, cancellationToken);
            photos.Delete(await employees.SetPhotoAsync(EmployeeId, path, cancellationToken));
            await RefreshSignInAsync(cancellationToken);
            TempData[TempDataKeys.Success] = "Your photo was updated.";
        }
        catch (DomainException ex)
        {
            TempData[TempDataKeys.Error] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> RemovePhoto(CancellationToken cancellationToken)
    {
        photos.Delete(await employees.SetPhotoAsync(EmployeeId, null, cancellationToken));
        await RefreshSignInAsync(cancellationToken);
        TempData[TempDataKeys.Success] = "Your photo was removed.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProfileViewModel> BuildAsync(CancellationToken cancellationToken)
    {
        var employee = await employees.GetAsync(EmployeeId, cancellationToken);
        return new ProfileViewModel { Employee = employee, Age = employee.AgeOn(clock.Today) };
    }

    /// <summary>Re-issues the sign-in cookie so the top bar shows the new photo straight away.</summary>
    private async Task RefreshSignInAsync(CancellationToken cancellationToken)
    {
        var user = await authService.FindActiveUserAsync(EmployeeId, cancellationToken);
        if (user is null) return;
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, PrincipalFactory.Create(user, timeProvider.GetUtcNow()));
    }
}
