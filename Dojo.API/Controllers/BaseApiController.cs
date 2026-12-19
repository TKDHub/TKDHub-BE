using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain.Primitives;

namespace Dojo.API.Controllers
{
    /// <summary>
    /// Base controller providing common helper methods shared across all API controllers.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public abstract class BaseApiController : ControllerBase
    {
        /// <summary>
        /// Extracts the authenticated user's ID from JWT claims.
        /// Returns Guid.Empty if the claim is missing or invalid.
        /// </summary>
        protected Guid GetUserIdFromClaims()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("userId");

            return Guid.TryParse(claim, out var userId) ? userId : Guid.Empty;
        }

        /// <summary>
        /// Extracts the tenant ID from JWT claims.
        /// </summary>
        protected Guid GetTenantIdFromClaims()
        {
            var claim = User.FindFirstValue("TenantId");
            return Guid.TryParse(claim, out var tenantId) ? tenantId : Guid.Empty;
        }

        protected string GetUserEmailFromClaims()
            => User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        /// <summary>
        /// Extracts the authenticated user's full name from JWT claims.
        /// </summary>
        protected string GetUserNameFromClaims()
            => User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;

        /// <summary>
        /// Maps a failed result to its HTTP answer by the error code's suffix: <c>.NotFound</c> → 404, <c>.OwnerOnly</c> → 403,
        /// the "something changed meanwhile / already done" codes → 409, everything else → 400.
        /// </summary>
        protected IActionResult ToProblem(Error error)
        {
            var body = new { error = error.Description, code = error.Code };

            if (error.Code.EndsWith(".NotFound", StringComparison.Ordinal))
                return NotFound(body);

            if (error.Code.EndsWith(".OwnerOnly", StringComparison.Ordinal) || error.Code.EndsWith(".CannotVoidOthers", StringComparison.Ordinal))
                return StatusCode(StatusCodes.Status403Forbidden, body);

            string[] conflicts =
            [
                ".CounterBusy", ".AlreadySaved", ".PlanChanged", ".SubscriptionChanged", ".BalanceChanged",
                ".AlreadyVoid", ".AlreadyLeft", ".NotLeft", ".DuplicateStudent", ".NameAlreadyExists", ".HasPayments",
                ".NotLatestSubscription", ".DurationLocked"
            ];

            return conflicts.Any(c => error.Code.EndsWith(c, StringComparison.Ordinal))
                ? Conflict(body)
                : BadRequest(body);
        }
    }
}
