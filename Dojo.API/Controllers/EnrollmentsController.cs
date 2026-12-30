using Dojo.API.Filters;
using Dojo.Application.Dtos.Enrollments;
using Dojo.Application.Queries.Enrollments;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dojo.API.Controllers;

[Authorize]
[Route("api/[controller]")]
public class EnrollmentsController(ISender sender) : BaseApiController
{
    /// <summary>One subscription.</summary>
    [HttpGet("{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(EnrollmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetEnrollmentByIdQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }
}
