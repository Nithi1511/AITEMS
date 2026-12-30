using AITEMS.Domain.Common;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AITEMS.Web.Extensions;

public static class ModelStateExtensions
{
    /// <summary>Shows a broken business rule as a form-level error.</summary>
    public static void AddDomainError(this ModelStateDictionary modelState, DomainException exception) =>
        modelState.AddModelError(string.Empty, exception.Message);
}
