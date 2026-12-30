using AITEMS.Domain.Common;
using AITEMS.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>
/// Base for screens whose add and edit forms open in a popup. The form is a partial view; saving it
/// either returns the form again with its errors, or a small JSON reply that tells the page to reload.
/// </summary>
public abstract class ModalFormController : Controller
{
    protected const string FormView = "_Form";

    /// <summary>Runs a save. Shows the form again if the model is invalid or a business rule is broken.</summary>
    protected async Task<IActionResult> SaveAsync<TModel>(TModel model, Func<Task> save, string successMessage, string view = FormView)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await save();
                TempData[TempDataKeys.Success] = successMessage;
                return Json(new { ok = true });
            }
            catch (DomainException ex)
            {
                ModelState.AddDomainError(ex);
            }
        }

        return PartialView(view, model);
    }

    /// <summary>Runs a delete (or similar one-click action) and returns to the list with the outcome.</summary>
    protected async Task<IActionResult> RunAndRedirectAsync(Func<Task> action, string successMessage)
    {
        try
        {
            await action();
            TempData[TempDataKeys.Success] = successMessage;
        }
        catch (DomainException ex)
        {
            TempData[TempDataKeys.Error] = ex.Message;
        }

        return RedirectToAction("Index");
    }
}
