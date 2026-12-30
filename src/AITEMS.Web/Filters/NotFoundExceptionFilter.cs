using AITEMS.Domain.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AITEMS.Web.Filters;

/// <summary>Turns "record not found" from the application layer into an HTTP 404.</summary>
public class NotFoundExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not NotFoundException) return;
        context.Result = new NotFoundObjectResult(context.Exception.Message);
        context.ExceptionHandled = true;
    }
}
