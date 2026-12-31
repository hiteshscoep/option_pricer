using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace OptionPricer.Web.Infrastructure;

public sealed class DomainExceptionFilterAttribute : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        if (!DomainErrors.IsUserFacing(context.Exception))
            return;

        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateProblemDetails(
            context.HttpContext,
            StatusCodes.Status400BadRequest,
            title: "The request could not be priced.",
            detail: context.Exception.Message);

        context.Result = new ObjectResult(problem) { StatusCode = StatusCodes.Status400BadRequest };
        context.ExceptionHandled = true;
    }
}
