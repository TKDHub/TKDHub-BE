using Dojo.Application.Dtos.Students;
using Dojo.Domain.Constants;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Students;

public sealed record GetStudentFreezesQuery(Guid StudentId) : IQuery<List<StudentFreezeDto>>;

internal sealed class GetStudentFreezesQueryHandler(
    IStudentRepository students, IStudentFreezeRepository freezes,
    ILogger<GetStudentFreezesQueryHandler> logger) : IQueryHandler<GetStudentFreezesQuery, List<StudentFreezeDto>>
{
    public async Task<Result<List<StudentFreezeDto>>> Handle(GetStudentFreezesQuery request, CancellationToken cancellationToken)
    {
        if (await students.GetByIdNotDeletedAsync(request.StudentId, cancellationToken) is null)
        {
            logger.LogInformation("GetStudentFreezes: student {StudentId} not found", request.StudentId);
            return Result.Failure<List<StudentFreezeDto>>(StudentErrors.NotFound);
        }

        var items = (await freezes.GetByStudentAsync(request.StudentId, cancellationToken))
            .Select(f => new StudentFreezeDto
            {
                Id = f.Id, From = f.FromDate, BackOn = f.BackOn, Days = f.Days, Reason = f.Reason.ToString(), Note = f.Note,
                FrozenByEmail = f.FrozenByEmail, FrozenByName = f.FrozenByName,
                ReturnedByEmail = f.BackByEmail, ReturnedByName = f.BackByName
            })
            .ToList();

        return Result.Success(items);
    }
}
