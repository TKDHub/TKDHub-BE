using Dojo.Application.Commands.Students;
using Dojo.Application.Models.Student;
using Dojo.Application.Queries.Enrollments;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shared.Domain.Repositories;

namespace Dojo.Application.Tests.Students;

internal sealed class ClockOn(DateOnly day) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(day.Year, day.Month, day.Day, 9, 0, 0, TimeSpan.Zero);
}

public class FreezeAndReturnTests
{
    private static readonly DateOnly FreezeDay = new(2026, 12, 9);

    private readonly IStudentRepository _students = Substitute.For<IStudentRepository>();
    private readonly IStudentActivityLogRepository _log = Substitute.For<IStudentActivityLogRepository>();
    private readonly IEnrollmentRepository _enrollments = Substitute.For<IEnrollmentRepository>();
    private readonly IStudentFreezeRepository _freezes = Substitute.For<IStudentFreezeRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private readonly Student _student;
    private readonly Enrollment _running = Subscription(new(2026, 12, 1), new(2026, 12, 31));
    private readonly Enrollment _renewed = Subscription(new(2027, 1, 1), new(2027, 1, 31));
    private readonly Enrollment _old = Subscription(new(2026, 11, 1), new(2026, 11, 30));
    private readonly List<StudentFreeze> _history = [];

    public FreezeAndReturnTests()
    {
        // renewed early: the student record already carries the next period
        _student = StudentTestData.Make();
        _student.StartDate = _renewed.StartDate;
        _student.EndDate = _renewed.EndDate;
        _students.GetByIdNotDeletedAsync(_student.Id, Arg.Any<CancellationToken>()).Returns(_student);
        _students.GetByIdIncludingDeletedAsync(_student.Id, Arg.Any<CancellationToken>()).Returns(_student);
        _enrollments.GetActiveByStudentsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new List<Enrollment> { _renewed, _running, _old });
        _freezes.GetByStudentAsync(_student.Id, Arg.Any<CancellationToken>()).Returns(_ => _history.ToList());
        _freezes.When(f => f.Add(Arg.Any<StudentFreeze>())).Do(c => _history.Add(c.Arg<StudentFreeze>()));
    }

    private static Enrollment Subscription(DateOnly start, DateOnly end) => new()
    {
        Id = Guid.NewGuid(), StartDate = start, EndDate = end, Total = 50m,
        CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a@a.test", CreatedByName = "A"
    };

    private Task<Shared.Domain.Primitives.Result<Application.Dtos.Students.StudentDto>> Freeze(
        DateOnly today, DateOnly? from = null, string? reason = "Travel", string? note = null)
        => new FreezeStudentCommandHandler(_students, _log, _uow, _enrollments, _freezes, new ClockOn(today),
                NullLogger<FreezeStudentCommandHandler>.Instance)
            .Handle(new FreezeStudentCommand(new FreezeStudentModel
            {
                StudentId = _student.Id, StartDate = from, Reason = reason, Note = note, FrozenByName = "Staff"
            }), default);

    private Task<Shared.Domain.Primitives.Result<Application.Dtos.Students.StudentDto>> Return(DateOnly today, DateOnly back)
        => new ReactivateStudentCommandHandler(_students, _log, _uow, _enrollments, _freezes, new ClockOn(today),
                NullLogger<ReactivateStudentCommandHandler>.Instance)
            .Handle(new ReactivateStudentCommand(new ReactivateStudentModel
            {
                StudentId = _student.Id, StartDate = back, ModifiedByName = "Other staff"
            }), default);

    [Fact]
    public async Task TheExample_34DaysFrozen_MovesEveryLaterDate()
    {
        var frozen = await Freeze(FreezeDay, note: "  summer  ");
        var back = new DateOnly(2027, 1, 12);
        var returned = await Return(back, back);

        Assert.Equal("Travel", frozen.Value.FreezeReason);
        Assert.Equal("summer", frozen.Value.FreezeNote);
        Assert.Equal(FreezeDay, frozen.Value.FrozenSince);
        Assert.True(returned.IsSuccess);
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2027, 2, 3)), (_running.StartDate, _running.EndDate));
        Assert.Equal((new DateOnly(2027, 2, 4), new DateOnly(2027, 3, 6)), (_renewed.StartDate, _renewed.EndDate));
        Assert.Equal((new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)), (_old.StartDate, _old.EndDate));
        Assert.Equal((34, 34, 0), (_running.FreezeDays, _renewed.FreezeDays, _old.FreezeDays));
        Assert.Equal((new DateOnly(2027, 2, 4), new DateOnly(2027, 3, 6)), (_student.StartDate, _student.EndDate!.Value));
        Assert.Equal(50m, _running.Total);
        Assert.Null(returned.Value.FrozenSince);

        var history = Assert.Single(_history);
        Assert.Equal((FreezeDay, back, 34), (history.FromDate, history.BackOn!.Value, history.Days!.Value));
        Assert.Equal(("Staff", "Other staff"), (history.FrozenByName, history.BackByName));
    }

    [Fact]
    public async Task ReturningOnTheFreezeDay_ChangesNothing()
    {
        await Freeze(FreezeDay);
        var result = await Return(FreezeDay, FreezeDay);

        Assert.True(result.IsSuccess);
        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)), (_running.StartDate, _running.EndDate));
        Assert.Equal((new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)), (_renewed.StartDate, _renewed.EndDate));
        Assert.Equal(0, _running.FreezeDays);
    }

    [Theory]
    [InlineData(-8)]
    [InlineData(1)]
    public async Task FreezeDay_OutsideTodayAndSevenDaysBack_IsRefused(int offset)
    {
        var result = await Freeze(FreezeDay, FreezeDay.AddDays(offset));

        Assert.Equal(StudentErrors.FreezeDateInvalid, result.Error);
    }

    [Fact]
    public async Task Freeze_CannotCoverDaysAlreadyGivenBack()
    {
        await Freeze(FreezeDay);
        await Return(FreezeDay.AddDays(5), FreezeDay.AddDays(5));

        var result = await Freeze(FreezeDay.AddDays(6), FreezeDay.AddDays(3));

        Assert.Equal(StudentErrors.FreezeDateInvalid, result.Error);
    }

    [Theory]
    [InlineData("Holiday", null, "Student.FreezeReasonInvalid")]
    [InlineData("Travel", 301, "Student.NoteTooLong")]
    public async Task Freeze_BadReasonOrNote_IsRefused(string reason, int? noteLength, string code)
    {
        var result = await Freeze(FreezeDay, reason: reason, note: noteLength is { } n ? new string('x', n) : null);

        Assert.Equal(code, result.Error.Code);
    }

    [Fact]
    public async Task FreezeDay_BeforeTheSubscriptionStarted_IsRefused()
    {
        _enrollments.GetActiveByStudentsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(new List<Enrollment> { _running });

        var result = await Freeze(_running.StartDate.AddDays(2), _running.StartDate.AddDays(-1));

        Assert.Equal(StudentErrors.FreezeDateInvalid, result.Error);
    }

    [Fact]
    public async Task Freeze_WithOnlyAFutureSubscription_IsRefused()
    {
        var result = await Freeze(new DateOnly(2026, 10, 1));

        Assert.Equal(StudentErrors.NotRunning, result.Error);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(21)]
    public async Task ReturnDay_BeforeTheFreezeOrInTheFuture_IsRefused(int offset)
    {
        await Freeze(FreezeDay);

        var result = await Return(FreezeDay.AddDays(20), FreezeDay.AddDays(offset));

        Assert.Equal(StudentErrors.ReturnDateInvalid, result.Error);
        Assert.Equal((short)StudentStatusEnum.Frozen, _student.StatusId);
    }
}

public class StudentDetailsTests
{
    private static readonly DateOnly Today = new(2026, 12, 30);

    [Theory]
    [InlineData("Omar Khaled Al Masri", "Omar", "Khaled Al Masri")]
    [InlineData("  Sara   Hasan ", "Sara", "Hasan")]
    [InlineData("Madonna", "Madonna", "")]
    public void FullName_IsSplitAfterTheFirstWord(string full, string first, string last)
        => Assert.Equal((first, last), StudentDetailsRules.SplitName(full));

    [Theory]
    [InlineData(4, null, "Student.MeasurementInvalid")]
    [InlineData(null, 251, "Student.MeasurementInvalid")]
    public void Measurements_OutOfRange_AreRefused(int? weight, int? height, string code)
        => Assert.Equal(code, StudentDetailsRules.CheckMeasurements(weight, height, null, Today)!.Code);

    [Fact]
    public void Measurements_InTheFuture_AreRefused_AndEmptyOnesAllowed()
    {
        Assert.Equal(StudentErrors.MeasurementDateInvalid, StudentDetailsRules.CheckMeasurements(30, 130, Today.AddDays(1), Today));
        Assert.Null(StudentDetailsRules.CheckMeasurements(null, null, null, Today));
        Assert.Null(StudentDetailsRules.CheckMeasurements(30.5m, 130, Today, Today));
    }

    [Theory]
    [InlineData(1, "Student.LeaveDateInvalid")]
    [InlineData(-400, "Student.LeaveDateInvalid")]
    [InlineData(-10, null)]
    public async Task LeaveDate_MustBeBetweenJoiningAndToday(int offset, string? code)
    {
        var students = Substitute.For<IStudentRepository>();
        var student = StudentTestData.Make();
        student.JoinedOn = Today.AddDays(-100);
        students.GetByIdIncludingDeletedAsync(student.Id, Arg.Any<CancellationToken>()).Returns(student);
        var sut = new MarkStudentLeftCommandHandler(students, Substitute.For<IStudentActivityLogRepository>(),
            Substitute.For<IUnitOfWork>(), new ClockOn(Today), NullLogger<MarkStudentLeftCommandHandler>.Instance);

        var result = await sut.Handle(new MarkStudentLeftCommand(new MarkStudentLeftModel
        {
            StudentId = student.Id, Reason = "Moved", LeftOn = Today.AddDays(offset)
        }), default);

        Assert.Equal(code, result.IsSuccess ? null : result.Error.Code);
        Assert.Equal(code is null ? Today.AddDays(offset) : null, student.LeftOn);
    }

    [Fact]
    public async Task Subscriptions_ShowStatusDiscountAndBusWithExactAmounts()
    {
        var students = Substitute.For<IStudentRepository>();
        var enrollments = Substitute.For<IEnrollmentRepository>();
        var student = StudentTestData.Make();
        students.GetByIdNotDeletedAsync(student.Id, Arg.Any<CancellationToken>()).Returns(student);

        Enrollment Make(int startOffset, bool cancelled = false) => new()
        {
            Id = Guid.NewGuid(), StudentId = student.Id, PlanName = "Monthly", PlanDurationMonths = 1,
            StartDate = Today.AddDays(startOffset), EndDate = Today.AddDays(startOffset + 29), IsCancelled = cancelled,
            Kind = EnrollmentKindEnum.Renewal, PlanPrice = 50m, DiscountType = DiscountTypeEnum.Percentage,
            DiscountValue = 10, DiscountAmount = 5m, BusMonthlyAmount = 20m, BusMonths = 1, BusAmount = 20m, Total = 65m,
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a@a.test", CreatedByName = "A"
        };
        enrollments.GetByStudentAsync(student.Id, Arg.Any<CancellationToken>())
            .Returns(new List<Enrollment> { Make(40), Make(-5), Make(-60), Make(-5, cancelled: true) });

        var result = await new GetStudentEnrollmentsQueryHandler(
                students, enrollments, new ClockOn(Today), NullLogger<GetStudentEnrollmentsQueryHandler>.Instance)
            .Handle(new GetStudentEnrollmentsQuery(student.Id), default);

        Assert.Equal(["Upcoming", "Active", "Expired", "Cancelled"], result.Value.Select(e => e.Status));
        var running = result.Value[1];
        Assert.Null(running.Plan.SessionsPerWeek);
        Assert.Equal(("Percentage", 10m, 5m, 65m),
            (running.Price.Discount!.Type, running.Price.Discount.Value, running.Price.Discount.Amount, running.Price.Total));
        Assert.Equal((20m, 1, 20m, running.StartDate, running.EndDate),
            (running.Bus!.MonthlyAmount, running.Bus.Months, running.Bus.Amount, running.Bus.From, running.Bus.Until));
    }
}
