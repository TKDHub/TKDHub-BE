using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Identity.API.Filters;

/// <summary>
/// Allows only calls made directly between services. A request that came through the public reverse
/// proxy carries X-Forwarded-For, which the caller cannot remove, and is answered as if the route
/// did not exist. The REST key alone is not enough for these routes: public clients carry it too.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireInternalCallAttribute : Attribute, IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.HttpContext.Request.Headers.ContainsKey("X-Forwarded-For"))
            context.Result = new NotFoundResult();
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
