using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Shared.Domain.Enums;
using System.Security.Claims;

namespace Identity.API.Filters;

/// <summary>
/// Restricts access to the platform Root role — above the tenant owner (SuperAdmin).
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireRootAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;

        if (user.Identity is not { IsAuthenticated: true })
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        if (!user.FindAll(ClaimTypes.Role).Any(c => c.Value == ((short)UserRoleEnum.Root).ToString()))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }
}
