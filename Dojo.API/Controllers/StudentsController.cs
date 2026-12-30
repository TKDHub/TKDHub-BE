using Microsoft.AspNetCore.Mvc.ModelBinding;
using Dojo.Application.Queries.Enrollments;
using Dojo.Application.Dtos.Enrollments;
using Dojo.API.Filters;
using Dojo.Application.Commands.Students;
using Dojo.Application.Dtos.Students;
using Dojo.Application.Models.Student;
using Dojo.Application.Queries.Students;
using Dojo.Domain.Constants;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Domain.Pagination;

namespace Dojo.API.Controllers;

[Authorize]
[Route("api/[controller]")]
public class StudentsController(ISender sender, IBranchContext branchContext, ITenantContext tenantContext) : BaseApiController
{
    [HttpPost("search")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PagedResult<StudentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllStudents(
        [FromBody] PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAllStudentsQuery(request), cancellationToken);

        if (result.IsFailure)
            return BadRequest(ErrorBody.From(result.Error));

        return Ok(result.Value);
    }

    [HttpGet("{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStudentById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetStudentByIdQuery(id), cancellationToken);

        if (result.IsFailure)
            return NotFound(ErrorBody.From(result.Error));

        return Ok(result.Value);
    }

    [HttpPost]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateStudent(
        [FromBody] StudentModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with
        {
            CreatedByEmail = GetUserEmailFromClaims(),
            CreatedByName  = GetUserNameFromClaims()
        };

        var result = await sender.Send(
            new CreateStudentCommand(model, branchContext.BranchId, tenantContext.TenantId),
            cancellationToken);

        if (result.IsFailure)
            return result.Error == StudentErrors.EmailAlreadyExists
                ? Conflict(ErrorBody.From(result.Error))
                : BadRequest(ErrorBody.From(result.Error));

        return CreatedAtAction(nameof(GetStudentById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStudent(
        Guid id,
        [FromBody] StudentModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with
        {
            StudentId       = id,
            ModifiedByEmail = GetUserEmailFromClaims(),
            ModifiedByName  = GetUserNameFromClaims()
        };

        var result = await sender.Send(new UpdateStudentCommand(model), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == StudentErrors.NotFound)
                return NotFound(ErrorBody.From(result.Error));

            if (result.Error == StudentErrors.EmailAlreadyExists)
                return Conflict(ErrorBody.From(result.Error));

            return BadRequest(ErrorBody.From(result.Error));
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Uploads or replaces the student's profile image.
    /// Accepted: JPEG, PNG, WebP — max 10 MB.
    /// Returns the Cloudinary delivery URL saved on the student record.
    /// </summary>
    [HttpPost("{id:guid}/image")]
    [RequireSuperAdminOrBranchAdmin]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadStudentImage(
        Guid              id,
        IFormFile         image,
        CancellationToken cancellationToken = default)
    {
        await using var stream = image.OpenReadStream();

        var result = await sender.Send(
            new UploadStudentImageCommand(
                id, stream, image.FileName, image.ContentType, image.Length,
                GetUserEmailFromClaims(), GetUserNameFromClaims()),
            cancellationToken);

        if (result.IsFailure)
            return result.Error == StudentErrors.NotFound
                ? NotFound(ErrorBody.From(result.Error))
                : BadRequest(ErrorBody.From(result.Error));

        return Ok(new { url = result.Value });
    }

    [HttpDelete("{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteStudent(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(
            new DeleteStudentCommand(id, GetUserEmailFromClaims(), GetUserNameFromClaims()),
            cancellationToken);

        if (result.IsFailure)
            return result.Error == StudentErrors.NotFound
                ? NotFound(ErrorBody.From(result.Error))
                : BadRequest(ErrorBody.From(result.Error));

        return NoContent();
    }

    /// <summary>
    /// Freezes a student's membership. Snapshots the days remaining until their EndDate
    /// so a future unfreeze can resume the clock from where it was paused.
    /// </summary>
    /// <summary>Removes the student's photo.</summary>
    [HttpDelete("{id:guid}/image")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveStudentImage(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(
            new RemoveStudentImageCommand(id, GetUserEmailFromClaims(), GetUserNameFromClaims()), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : NoContent();
    }

    /// <summary>Sets the latest weight and height.</summary>
    [HttpPut("{id:guid}/measurements")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SetMeasurements(
        Guid id, [FromBody] StudentMeasurementsModel model, CancellationToken cancellationToken = default)
    {
        model = model with { StudentId = id, ModifiedByEmail = GetUserEmailFromClaims(), ModifiedByName = GetUserNameFromClaims() };
        var result = await sender.Send(new SetStudentMeasurementsCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>A student's subscriptions, newest first, future and cancelled ones included.</summary>
    [HttpGet("{id:guid}/enrollments")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(List<EnrollmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStudentEnrollments(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetStudentEnrollmentsQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>A student's freezes, newest first.</summary>
    [HttpGet("{id:guid}/freezes")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(List<StudentFreezeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetStudentFreezes(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetStudentFreezesQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    [HttpPatch("{id:guid}/freeze")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> FreezeStudent(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FreezeStudentModel? body = null,
        CancellationToken cancellationToken = default)
    {
        var model = (body ?? new FreezeStudentModel()) with
        {
            StudentId     = id,
            FrozenByEmail = GetUserEmailFromClaims(),
            FrozenByName  = GetUserNameFromClaims()
        };

        var result = await sender.Send(new FreezeStudentCommand(model), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == StudentErrors.NotFound)
                return NotFound(ErrorBody.From(result.Error));

            if (result.Error == StudentErrors.AlreadyFrozen)
                return Conflict(ErrorBody.From(result.Error));

            return BadRequest(ErrorBody.From(result.Error));
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Reactivates a Frozen or Inactive student. A frozen student resumes the clock from the
    /// days remaining at freeze time; an inactive student re-registers against a subscription
    /// plan (theirs, unless a different one is given), exactly like a fresh CreateStudent.
    /// </summary>
    [HttpPatch("{id:guid}/reactivate")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReactivateStudent(
        Guid id,
        [FromBody] ReactivateStudentModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with
        {
            StudentId       = id,
            ModifiedByEmail = GetUserEmailFromClaims(),
            ModifiedByName  = GetUserNameFromClaims()
        };

        var result = await sender.Send(new ReactivateStudentCommand(model), cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error == StudentErrors.NotFound)
                return NotFound(ErrorBody.From(result.Error));

            if (result.Error == StudentErrors.AlreadyActive)
                return Conflict(ErrorBody.From(result.Error));

            if (result.Error == StudentErrors.RenewThroughCheckout)
                return Conflict(ErrorBody.From(result.Error));

            return BadRequest(ErrorBody.From(result.Error));
        }

        return Ok(result.Value);
    }

    // ── Spec-style registration and lifecycle (docs/students-and-billing.md §6–7) ───────────────────

    /// <summary>
    /// Registers a student into a family: an existing family, a new one (name and guardians) or "pays for themselves".
    /// Takes the next student number (S-00124) and returns the student with no subscription yet; sell one in Checkout.
    /// </summary>
    [HttpPost("register")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterStudent(
        [FromBody] RegisterStudentModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new RegisterStudentCommand(model, branchContext.BranchId, tenantContext.TenantId), cancellationToken);
        return result.IsFailure
            ? ToProblem(result.Error)
            : CreatedAtAction(nameof(GetStudentById), new { id = result.Value.Id }, result.Value);
    }

    /// <summary>Edits a student's profile (name, birth date, rank, health, notes, …). Not the subscription or the family.</summary>
    [HttpPut("{id:guid}/profile")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStudentProfile(
        Guid id,
        [FromBody] UpdateStudentProfileModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with { StudentId = id, ModifiedByEmail = GetUserEmailFromClaims(), ModifiedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new UpdateStudentProfileCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Marks a student as having left the center, with a reason from the fixed list. Not while frozen.</summary>
    [HttpPost("{id:guid}/leave")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkStudentLeft(
        Guid id,
        [FromBody] MarkStudentLeftModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with { StudentId = id, ModifiedByEmail = GetUserEmailFromClaims(), ModifiedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new MarkStudentLeftCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Brings a student who left back to the center (their subscription, if any, is untouched).</summary>
    [HttpPost("{id:guid}/return")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReturnStudentToCenter(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(
            new ReturnStudentToCenterCommand(id, GetUserEmailFromClaims(), GetUserNameFromClaims()), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Corrects a student's belt/rank outside an exam. A note is required and the correction is audited.</summary>
    [HttpPost("{id:guid}/rank")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CorrectStudentRank(
        Guid id,
        [FromBody] CorrectRankModel model,
        CancellationToken cancellationToken = default)
    {
        model = model with { StudentId = id, ModifiedByEmail = GetUserEmailFromClaims(), ModifiedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new CorrectStudentRankCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>The student's belt/rank history: initial rank, corrections and exam results.</summary>
    [HttpGet("{id:guid}/rank-history")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(List<RankHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStudentRankHistory(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetStudentRankHistoryQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Returns a paginated activity log (create/update/freeze/class changes/etc.) for a single student.</summary>
    [HttpPost("{id:guid}/activity-logs/search")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PagedResult<StudentActivityLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStudentActivityLogs(
        Guid id,
        [FromBody] PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetStudentActivityLogsQuery(id, request), cancellationToken);

        if (result.IsFailure)
            return NotFound(ErrorBody.From(result.Error));

        return Ok(result.Value);
    }
}
