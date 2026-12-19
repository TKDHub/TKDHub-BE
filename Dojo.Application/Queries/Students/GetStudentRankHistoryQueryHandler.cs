using Dojo.Application.Dtos.Students;
using Dojo.Domain.Constants;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Students;

public sealed record GetStudentRankHistoryQuery(Guid StudentId) : IQuery<List<RankHistoryDto>>;

/// <summary>A student's belt history, newest first: the first entry is written at registration.</summary>
internal sealed class GetStudentRankHistoryQueryHandler : IQueryHandler<GetStudentRankHistoryQuery, List<RankHistoryDto>>
{
    private readonly IStudentRepository            _students;
    private readonly IStudentRankHistoryRepository _rankHistory;
    private readonly ILogger<GetStudentRankHistoryQueryHandler> _logger;

    public GetStudentRankHistoryQueryHandler(
        IStudentRepository students, IStudentRankHistoryRepository rankHistory, ILogger<GetStudentRankHistoryQueryHandler> logger)
    {
        _students    = students;
        _rankHistory = rankHistory;
        _logger      = logger;
    }

    public async Task<Result<List<RankHistoryDto>>> Handle(GetStudentRankHistoryQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetStudentRankHistory: looking up student {StudentId}", request.StudentId);

        var student = await _students.GetByIdIncludingDeletedAsync(request.StudentId, cancellationToken);
        if (student is null)
        {
            _logger.LogInformation("GetStudentRankHistory: student {StudentId} not found", request.StudentId);
            return Result.Failure<List<RankHistoryDto>>(StudentErrors.NotFound);
        }

        var history = await _rankHistory.GetByStudentAsync(request.StudentId, cancellationToken);

        _logger.LogInformation("GetStudentRankHistory: returned {Count} entry(ies)", history.Count);
        return Result.Success(history.Select(h => new RankHistoryDto
        {
            Id     = h.Id,
            Rank   = h.Rank.ToString(),
            Date   = h.Date,
            Source = h.Source.ToString(),
            Note   = h.Note,
            By     = string.IsNullOrWhiteSpace(h.CreatedByName) ? h.CreatedByEmail : h.CreatedByName
        }).ToList());
    }
}
