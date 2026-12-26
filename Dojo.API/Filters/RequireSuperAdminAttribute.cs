using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Shared.Domain.Enums;
using System.Security.Claims;

namespace Dojo.API.Filters;

/// <summary>
/// Owner only (SuperAdmin): billing settings, voids, salaries and the audit log are never available to a manager.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class RequireSuperAdminAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;

        if (user.Identity is not { IsAuthenticated: true })
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var roleClaims = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToHashSet();

        // Root sits above the tenant owner and may do everything an owner can.
        if (!roleClaims.Contains(((short)UserRoleEnum.SuberAdmin).ToString())
            && !roleClaims.Contains(((short)UserRoleEnum.Root).ToString()))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
    }
}
