using Dojo.Application.Dtos.Enrollments;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Enrollments;

internal static class EnrollmentMappings
{
    public static EnrollmentDto ToDto(this Enrollment e, DateOnly today) => new()
    {
        Id        = e.Id,
        StudentId = e.StudentId,
        FamilyId  = e.FamilyId,
        BranchId  = e.BranchId,
        Plan      = new EnrollmentPlanDto
        {
            Id = e.PlanId, Name = e.PlanName, DurationMonths = e.PlanDurationMonths, SessionsPerWeek = e.PlanSessionsPerWeek
        },
        StartDate = e.StartDate,
        EndDate   = e.EndDate,
        Status    = e.IsCancelled ? "Cancelled" : e.StartDate > today ? "Upcoming" : e.EndDate < today ? "Expired" : "Active",
        Kind      = e.Kind.ToString(),
        Price     = new EnrollmentPriceDto
        {
            PlanPrice       = e.PlanPrice,
            Discount        = e.DiscountAmount == 0 && e.DiscountType is null ? null : new EnrollmentDiscountDto
            {
                ReasonId = e.DiscountReasonId, ReasonName = e.DiscountReasonName, Type = e.DiscountType?.ToString(),
                Value = e.DiscountValue, Amount = e.DiscountAmount, Note = e.DiscountNote
            },
            RegistrationFee = e.RegistrationFee,
            Total           = e.Total
        },
        Bus = e.BusMonthlyAmount is not { } monthly ? null : new EnrollmentBusDto
        {
            MonthlyAmount = monthly, Months = e.BusMonths, Amount = e.BusAmount, From = e.StartDate, Until = e.EndDate,
            PickupArea = e.BusPickupArea, InvoiceId = e.InvoiceId
        },
        FreezeDays           = e.FreezeDays,
        InvoiceId            = e.InvoiceId,
        PreviousEnrollmentId = e.PreviousEnrollmentId
    };
}

public sealed record GetStudentEnrollmentsQuery(Guid StudentId) : IQuery<List<EnrollmentDto>>;

internal sealed class GetStudentEnrollmentsQueryHandler(
    IStudentRepository students, IEnrollmentRepository enrollments, TimeProvider time,
    ILogger<GetStudentEnrollmentsQueryHandler> logger) : IQueryHandler<GetStudentEnrollmentsQuery, List<EnrollmentDto>>
{
    public async Task<Result<List<EnrollmentDto>>> Handle(GetStudentEnrollmentsQuery request, CancellationToken cancellationToken)
    {
        logger.LogInformation("GetStudentEnrollments: starting for student {StudentId}", request.StudentId);

        if (await students.GetByIdNotDeletedAsync(request.StudentId, cancellationToken) is null)
        {
            logger.LogInformation("GetStudentEnrollments: student {StudentId} not found", request.StudentId);
            return Result.Failure<List<EnrollmentDto>>(StudentErrors.NotFound);
        }

        var today = BusinessClock.Today(time);
        var items = (await enrollments.GetByStudentAsync(request.StudentId, cancellationToken))
            .Select(e => e.ToDto(today))
            .ToList();

        logger.LogInformation("GetStudentEnrollments: succeeded — {Count} subscription(s)", items.Count);
        return Result.Success(items);
    }
}

public sealed record GetEnrollmentByIdQuery(Guid EnrollmentId) : IQuery<EnrollmentDto>;

internal sealed class GetEnrollmentByIdQueryHandler(
    IEnrollmentRepository enrollments, TimeProvider time,
    ILogger<GetEnrollmentByIdQueryHandler> logger) : IQueryHandler<GetEnrollmentByIdQuery, EnrollmentDto>
{
    public async Task<Result<EnrollmentDto>> Handle(GetEnrollmentByIdQuery request, CancellationToken cancellationToken)
    {
        var enrollment = await enrollments.GetByIdAsync(request.EnrollmentId, cancellationToken);
        if (enrollment is null)
        {
            logger.LogInformation("GetEnrollmentById: {EnrollmentId} not found", request.EnrollmentId);
            return Result.Failure<EnrollmentDto>(EnrollmentErrors.NotFound);
        }

        return Result.Success(enrollment.ToDto(BusinessClock.Today(time)));
    }
}
