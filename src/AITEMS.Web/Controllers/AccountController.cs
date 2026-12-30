using AITEMS.Application.Abstractions;
using AITEMS.Application.Auth;
using AITEMS.Domain.Common;
using AITEMS.Web.Extensions;
using AITEMS.Web.Models.Account;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AITEMS.Web.Controllers;

public class AccountController(IAuthService authService, ICurrentUser currentUser, TimeProvider timeProvider) : Controller
{
    private const string ResetUserNameKey = "ResetUserName";

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (currentUser.IsAuthenticated) return RedirectToLocal(returnUrl);
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await authService.SignInAsync(model.UserName, model.Password, cancellationToken);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "The user name or password is not correct.");
            return View(model);
        }

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            PrincipalFactory.Create(user, timeProvider.GetUtcNow()));
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            await authService.RequestPasswordResetAsync(model.UserName, cancellationToken);
        }
        catch (DomainException exception)
        {
            ModelState.AddModelError(nameof(model.UserName), exception.Message);
            return View(model);
        }

        TempData[ResetUserNameKey] = model.UserName.Trim();
        return RedirectToAction(nameof(ResetPassword));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPassword()
    {
        // The user name is fixed to the one the code was asked for (Peek keeps it, so refreshing the page still works).
        // Opening this page without asking for a code first goes back to that step.
        return TempData.Peek(ResetUserNameKey) is string userName && userName.Length > 0
            ? View(new ResetPasswordViewModel { UserName = userName })
            : RedirectToAction(nameof(ForgotPassword));
    }

    [AllowAnonymous]
    [HttpPost]
    [EnableRateLimiting(RateLimitPolicies.Credentials)]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            await authService.ResetPasswordAsync(model.UserName, model.Code, model.NewPassword, cancellationToken);
        }
        catch (DomainException ex)
        {
            ModelState.AddDomainError(ex);
            return View(model);
        }

        TempData.Remove(ResetUserNameKey);
        TempData[TempDataKeys.Success] = "Your password has been changed. Log in with the new password.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            await authService.ChangePasswordAsync(currentUser.EmployeeId!.Value, model.CurrentPassword, model.NewPassword, cancellationToken);
        }
        catch (DomainException ex)
        {
            ModelState.AddDomainError(ex);
            return View(model);
        }

        TempData[TempDataKeys.Success] = "Your password has been changed.";
        return RedirectToAction(nameof(ChangePassword));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToLocal(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index", "Home");
}
