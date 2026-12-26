using Identity.API.Filters;
using Identity.Application.Commands.Tenants;
using Identity.Application.Models.Tenant;
using Identity.Application.Queries.Tenants;
using Identity.Domain.Constants;
using MediatR;
using Shared.Application.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain.Pagination;

namespace Identity.API.Controllers
{
    [Route("api/[controller]")]
    public class TenantsController(ISender sender, IUserContext userContext, ITenantContext tenantContext) : BaseApiController
    {
        [Authorize]
        [HttpPost("search")]
        [ProducesResponseType(typeof(PagedResult<object>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllTenants([FromBody] PagedRequest request, CancellationToken cancellationToken = default)
        {
            // Only Root lists every tenant; an owner sees just their own.
            if (!userContext.IsRoot)
            {
                var own = await sender.Send(new GetTenantByIdQuery(tenantContext.TenantId), cancellationToken);
                var items = own.IsSuccess ? new List<Identity.Application.Dtos.Tenants.TenantDto> { own.Value } : new();
                return Ok(PagedResult<Identity.Application.Dtos.Tenants.TenantDto>.Create(items, items.Count, 1, Math.Max(1, request.PageSize)));
            }

            var result = await sender.Send(new GetAllTenantsQuery(request), cancellationToken);

            if (result.IsFailure)
                return BadRequest(new { error = result.Error.Description });

            return Ok(result.Value);
        }

        [Authorize]
        [HttpGet("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTenantById(Guid id, CancellationToken cancellationToken)
        {
            if (!userContext.IsRoot && id != tenantContext.TenantId)
                return NotFound();

            var result = await sender.Send(new GetTenantByIdQuery(id), cancellationToken);

            if (result.IsFailure)
                return NotFound(new { error = result.Error.Description });

            return Ok(result.Value);
        }

        [Authorize]
        [HttpGet("subdomain/{subdomain}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTenantBySubdomain(string subdomain, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new GetTenantBySubdomainQuery(subdomain), cancellationToken);

            if (result.IsFailure || (!userContext.IsRoot && result.Value.Id != tenantContext.TenantId))
                return NotFound(new { error = "Tenant not found." });

            return Ok(result.Value);
        }

        [RequireRestKey]
        [RequireRoot]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> CreateTenant([FromBody] TenantModel model, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new CreateTenantCommand(model), cancellationToken);

            if (result.IsFailure)
                return BadRequest(new { error = result.Error.Description });

            return CreatedAtAction(nameof(GetTenantById), new { id = result.Value.Id }, result.Value);
        }

        [RequireRestKey]
        [RequireRoot]
        [HttpPut]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateTenant([FromBody] TenantModel model, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new UpdateTenantCommand(model), cancellationToken);

            if (result.IsFailure)
                return BadRequest(new { error = result.Error.Description });

            return Ok(result.Value);
        }

        [RequireRestKey]
        [RequireRoot]
        [HttpDelete("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteTenant(Guid id, CancellationToken cancellationToken)
        {
            var result = await sender.Send(new DeleteTenantCommand(id), cancellationToken);

            if (result.IsFailure)
            {
                if (result.Error == TenantErrors.NotFound)
                    return NotFound(new { error = result.Error.Description });

                return BadRequest(new { error = result.Error.Description });
            }

            return NoContent();
        }
    }
}
