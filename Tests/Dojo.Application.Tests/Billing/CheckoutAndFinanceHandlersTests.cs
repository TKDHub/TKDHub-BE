using Dojo.Application.Commands.Checkout;
using Dojo.Application.Commands.Finance;
using Dojo.Application.Models.Checkout;
using Dojo.Application.Models.Finance;
using Dojo.Application.Services.Checkout;
using Dojo.Application.Tests.Students;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Application.Models;
using Shared.Domain.Enums;
using Shared.Domain.Exceptions;
using Shared.Domain.Repositories;

namespace Dojo.Application.Tests.Billing;

/// <summary>Today is 15 June 2026 in Jordan.</summary>
internal sealed class FixedClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 6, 15, 9, 0, 0, TimeSpan.Zero);
}

internal static class BillingTestData
{
    public static readonly DateOnly Today = new(2026, 6, 15);

    public static Family Family(Guid branchId) => new()
    {
        Id = Guid.NewGuid(), BranchId = branchId, Name = "Hassan family",
        CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a@a.test", CreatedByName = "A",
        StatusId = (short)EntityStatusEnum.Active,
        Guardians = [new FamilyGuardian { Id = Guid.NewGuid(), BranchId = branchId, Name = "Omar", Phone = "0790000000", IsPrimary = true, CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a" }]
    };

    public static Student Student(Guid familyId, Guid branchId, string name = "Ali")
    {
        var s = StudentTestData.Make(branchId: branchId, firstName: name);
        s.FamilyId = familyId;
        s.SubscriptionPlanId = null;
        s.EndDate = null;
        s.StatusId = (short)StudentStatusEnum.Active;
        return s;
    }

    public static SubscriptionPlan Plan(Guid branchId, decimal price = 100m)
    {
        var p = StudentTestData.MakePlan();
        p.BranchId = branchId;
        p.Price = price;
        return p;
    }

    public static Invoice Invoice(Guid branchId, Guid familyId, decimal total, string number = "INV-2026-00001", Guid? studentId = null)
    {
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(), BranchId = branchId, FamilyId = familyId, Number = number, Series = "INV", Year = 2026, Seq = 1,
            IssueDate = Today, DueDate = Today.AddDays(7), Total = total, Status = InvoiceStatusEnum.Issued,
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a", StatusId = (short)EntityStatusEnum.Active
        };
        invoice.ApplyPaid(0m);
        invoice.Lines.Add(new InvoiceLine
        {
            Id = Guid.NewGuid(), BranchId = branchId, Invoice = invoice, Type = InvoiceLineTypeEnum.Plan, Description = "Plan",
            Amount = total, StudentId = studentId, CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        });
        return invoice;
    }
}

public class ConfirmCheckoutCommandHandlerTests
{
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _tenantId = Guid.NewGuid();

    private readonly IBillingSettingsRepository _settings = Substitute.For<IBillingSettingsRepository>();
    private readonly IFamilyRepository _families = Substitute.For<IFamilyRepository>();
    private readonly IStudentRepository _students = Substitute.For<IStudentRepository>();
    private readonly ISubscriptionPlanRepository _plans = Substitute.For<ISubscriptionPlanRepository>();
    private readonly IEnrollmentRepository _enrollments = Substitute.For<IEnrollmentRepository>();
    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IDocumentCounterRepository _counters = Substitute.For<IDocumentCounterRepository>();
    private readonly IStudentActivityLogRepository _activity = Substitute.For<IStudentActivityLogRepository>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();
    private readonly IBranchService _branchService = Substitute.For<IBranchService>();
    private readonly IUserContext _user = Substitute.For<IUserContext>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private readonly Family _family;
    private readonly DocumentCounter _counter = new() { Key = "billing-INV-2026", CreatedOn = DateTimeOffset.UtcNow };
    private Invoice? _saved;

    public ConfirmCheckoutCommandHandlerTests()
    {
        _family = BillingTestData.Family(_branchId);
        _families.GetByIdAsync(_family.Id, Arg.Any<CancellationToken>()).Returns(_family);
        _branchService.GetBranchAsync(_branchId, Arg.Any<CancellationToken>())
            .Returns(new BranchInfo { Id = _branchId, TenantId = _tenantId, Currency = "JOD", Enabled = true });
        _counters.GetOrCreateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_counter);
        _user.IsSuperAdmin.Returns(true);
        _invoices.When(i => i.Add(Arg.Any<Invoice>())).Do(c => _saved = c.Arg<Invoice>());
    }

    private ConfirmCheckoutCommandHandler CreateSut()
    {
        var planner = new CheckoutPlanner(_settings, _families, _students, _plans, _enrollments);
        return new ConfirmCheckoutCommandHandler(
            planner, _invoices, _counters, _activity, _audit, _branchService, _user, new FixedClock(), _uow,
            NullLogger<ConfirmCheckoutCommandHandler>.Instance);
    }

    private (Student Student, SubscriptionPlan Plan) Given(decimal price = 100m, string name = "Ali")
    {
        var student = BillingTestData.Student(_family.Id, _branchId, name);
        var plan = BillingTestData.Plan(_branchId, price);
        _students.GetByIdsAnyStatusAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(new List<Student> { student }));
        _students.GetByFamilyAsync(_family.Id, Arg.Any<CancellationToken>()).Returns(new List<Student> { student });
        _plans.GetByIdAsync(plan.Id, Arg.Any<CancellationToken>()).Returns(plan);
        return (student, plan);
    }

    private static CheckoutModel Checkout(Guid familyId, Student student, SubscriptionPlan plan, decimal? paid = null,
        PaymentMethodEnum? method = PaymentMethodEnum.Cash, decimal? expectedTotal = null, Guid? checkoutId = null)
        => new()
        {
            FamilyId = familyId,
            CheckoutId = checkoutId,
            ExpectedTotal = expectedTotal,
            Lines = [new CheckoutLineModel { StudentId = student.Id, PlanId = plan.Id }],
            Payment = paid is null ? null : new CheckoutPaymentModel { Amount = paid.Value, Method = method },
            CreatedByEmail = "staff@a.test",
            CreatedByName = "Staff"
        };

    [Fact]
    public async Task Handle_NewStudentPaidInPart_SavesNumberedInvoiceReceiptAndStudentSummary()
    {
        var (student, plan) = Given(100m);

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan, paid: 40m), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Description : null);
        Assert.NotNull(_saved);
        Assert.Equal("INV-2026-00001", _saved!.Number);
        Assert.Equal("R-INV-2026-00001", result.Value.ReceiptNumber);
        Assert.Equal(_saved.Lines.Sum(l => l.Amount), _saved.Total);
        Assert.Equal(40m, _saved.AmountPaid);
        Assert.Equal(_saved.Total - 40m, _saved.Balance);
        Assert.Equal(InvoicePaymentStatusEnum.PartiallyPaid, _saved.PaymentStatus);
        Assert.Single(_saved.Enrollments);
        Assert.Single(_saved.Payments);

        Assert.Equal(plan.Id, student.SubscriptionPlanId);
        Assert.Equal(_saved.Enrollments.Single().Id, student.CurrentEnrollmentId);
        Assert.Equal(BillingTestData.Today, student.StartDate);
        Assert.NotNull(student.EndDate);
        Assert.True(student.HasBalanceDue);
        Assert.NotNull(plan.FirstSoldAt);

        Assert.Equal(2, _counter.InvoiceNext);
        Assert.Equal(2, _counter.ReceiptNext);
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PaidInFull_MarksInvoicePaidAndLeavesNoBalanceBadge()
    {
        var (student, plan) = Given(100m);
        // New student: 100 plan, no registration fee in the defaults.

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan, paid: 100m), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(InvoicePaymentStatusEnum.Paid, _saved!.PaymentStatus);
        Assert.False(student.HasBalanceDue);
    }

    [Fact]
    public async Task Handle_NothingNow_SavesAnUnpaidInvoiceWithNoReceipt()
    {
        var (student, plan) = Given();

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.ReceiptNumber);
        Assert.Empty(_saved!.Payments);
        Assert.Equal(InvoicePaymentStatusEnum.Unpaid, _saved.PaymentStatus);
        Assert.Equal(1, _counter.ReceiptNext);
        Assert.True(student.HasBalanceDue);
    }

    [Fact]
    public async Task Handle_PaymentMoreThanTheTotal_IsRejectedAndNothingIsSaved()
    {
        var (student, plan) = Given(100m);

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan, paid: 500m), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.PaymentInvalid, result.Error);
        Assert.Null(_saved);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PaidAmountWithoutAMethod_IsRejected()
    {
        var (student, plan) = Given();

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan, paid: 10m, method: null), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.PaymentMethodRequired, result.Error);
    }

    [Fact]
    public async Task Handle_WhenThePriceDiffersFromTheScreen_ReturnsPlanChanged()
    {
        var (student, plan) = Given(100m);

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan, expectedTotal: 90m), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.PlanChanged, result.Error);
        Assert.Null(_saved);
    }

    [Fact]
    public async Task Handle_WhenTheCheckoutWasAlreadySaved_ReturnsTheSameInvoiceWithoutSavingAgain()
    {
        var (student, plan) = Given();
        var existing = BillingTestData.Invoice(_branchId, _family.Id, 100m);
        _invoices.GetByIdAsync(existing.Id, Arg.Any<CancellationToken>()).Returns(existing);

        var result = await CreateSut().Handle(
            new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan, checkoutId: existing.Id), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.AlreadySaved);
        Assert.Equal(existing.Number, result.Value.Invoice.Number);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenAnotherSaleTookTheNumber_ReturnsCounterBusy()
    {
        var (student, plan) = Given();
        _uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns<Task<int>>(_ => throw new ConcurrencyConflictException("taken", new InvalidOperationException()));

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.CounterBusy, result.Error);
    }

    [Fact]
    public async Task Handle_WhenTheStudentIsFrozen_IsRejected()
    {
        var (student, plan) = Given();
        student.StatusId = (short)StudentStatusEnum.Frozen;

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.StudentFrozen, result.Error);
    }

    [Fact]
    public async Task Handle_WhenThePlanBelongsToAnotherBranch_IsRejected()
    {
        var (student, plan) = Given();
        plan.BranchId = Guid.NewGuid();

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.PlanBranchMismatch, result.Error);
    }

    [Fact]
    public async Task Handle_WhenTheFamilyIsAtAnotherBranch_ReturnsFamilyNotFound()
    {
        var (student, plan) = Given();
        _family.BranchId = Guid.NewGuid();

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan), _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.FamilyNotFound, result.Error);
    }

    [Fact]
    public async Task Handle_WhenNoLines_ReturnsNoLines()
    {
        var model = new CheckoutModel { FamilyId = _family.Id };

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(model, _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.NoLines, result.Error);
    }

    [Fact]
    public async Task Handle_ARenewal_LinksThePreviousSubscriptionAndChargesNoRegistrationFee()
    {
        var (student, plan) = Given(100m);
        var previous = new Enrollment
        {
            Id = Guid.NewGuid(), StudentId = student.Id, BranchId = _branchId, EndDate = BillingTestData.Today.AddDays(-1),
            StartDate = BillingTestData.Today.AddMonths(-1), CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        };
        _enrollments.GetLatestAsync(student.Id, Arg.Any<CancellationToken>()).Returns(previous);

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(Checkout(_family.Id, student, plan), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
        var enrollment = _saved!.Enrollments.Single();
        Assert.Equal(EnrollmentKindEnum.Renewal, enrollment.Kind);
        Assert.Equal(previous.Id, enrollment.PreviousEnrollmentId);
        Assert.Equal(BillingTestData.Today, enrollment.StartDate);
        Assert.Equal(0m, enrollment.RegistrationFee);
    }

    [Fact]
    public async Task Handle_ManagerDiscountAboveTheCap_IsRejected()
    {
        _user.IsSuperAdmin.Returns(false);
        var (student, plan) = Given(100m);
        var settings = Dojo.Application.Mappings.Billing.BillingSettingsMappings.CreateDefaults("a", "a");
        var promotion = settings.DiscountReasons.Single(r => r.Name == "Promotion");
        promotion.Id = Guid.NewGuid();
        _settings.GetAsync(Arg.Any<CancellationToken>()).Returns(settings);

        var model = Checkout(_family.Id, student, plan) with
        {
            Lines = [new CheckoutLineModel
            {
                StudentId = student.Id, PlanId = plan.Id, DiscountReasonId = promotion.Id,
                DiscountType = DiscountTypeEnum.Percentage, DiscountValue = 25m
            }]
        };

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(model, _branchId, _tenantId), default);

        Assert.Equal(CheckoutErrors.LineInvalid.Code, result.Error.Code);
        Assert.Null(_saved);
    }

    [Fact]
    public async Task Handle_OwnerDiscountOverTheDefault_IsSavedAndAudited()
    {
        var (student, plan) = Given(100m);
        var settings = Dojo.Application.Mappings.Billing.BillingSettingsMappings.CreateDefaults("a", "a");
        var promotion = settings.DiscountReasons.Single(r => r.Name == "Promotion");
        promotion.Id = Guid.NewGuid();
        _settings.GetAsync(Arg.Any<CancellationToken>()).Returns(settings);

        var model = Checkout(_family.Id, student, plan) with
        {
            Lines = [new CheckoutLineModel
            {
                StudentId = student.Id, PlanId = plan.Id, DiscountReasonId = promotion.Id,
                DiscountType = DiscountTypeEnum.Percentage, DiscountValue = 25m
            }]
        };

        var result = await CreateSut().Handle(new ConfirmCheckoutCommand(model, _branchId, _tenantId), default);

        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Description : null);
        Assert.Equal(75m, _saved!.Total);
        Assert.Contains(_saved.Lines, l => l.Type == InvoiceLineTypeEnum.Discount && l.Amount == -25m);
        Assert.Equal(_saved.Lines.Sum(l => l.Amount), _saved.Total);
        _audit.Received(1).Add(Arg.Is<AuditLogEntry>(e => e.Action == "DiscountGiven"));
    }
}

public class RecordPaymentCommandHandlerTests
{
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IStudentRepository _students = Substitute.For<IStudentRepository>();
    private readonly IDocumentCounterRepository _counters = Substitute.For<IDocumentCounterRepository>();
    private readonly IBillingSettingsRepository _settings = Substitute.For<IBillingSettingsRepository>();
    private readonly IPaymentRepository _payments = Substitute.For<IPaymentRepository>();
    private readonly ISavedRequestRepository _requests = Substitute.For<ISavedRequestRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly DocumentCounter _counter = new() { Key = "billing-INV-2026", CreatedOn = DateTimeOffset.UtcNow };

    public RecordPaymentCommandHandlerTests()
        => _counters.GetOrCreateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_counter);

    private RecordPaymentCommandHandler CreateSut()
        => new(_invoices, _students, _counters, _settings, new FixedClock(), _uow, _requests, _payments, NullLogger<RecordPaymentCommandHandler>.Instance);

    private static RecordPaymentModel Model(Guid? invoiceId, decimal amount, DateOnly? paidOn = null) => new()
    {
        InvoiceId = invoiceId, Amount = amount, Method = PaymentMethodEnum.Cash, PaidOn = paidOn,
        CreatedByEmail = "staff@a.test", CreatedByName = "Staff"
    };

    [Fact]
    public async Task Handle_WithRequestId_StoresItWithTheReceipt()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        var requestId = Guid.NewGuid();

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 30m) with { RequestId = requestId }), default);

        _requests.Received(1).Add(Arg.Is<SavedRequest>(r => r.RequestId == requestId
            && r.Operation == SavedRequest.Payment && r.Result == result.Value.ReceiptNumber && r.TenantId == invoice.TenantId));
    }

    [Fact]
    public async Task Handle_SameRequestIdAgain_ReturnsTheFirstReceiptAndSavesNothing()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        var first = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 100m)), default);
        var requestId = Guid.NewGuid();
        _requests.FindAsync(requestId, Arg.Any<CancellationToken>())
            .Returns(SavedRequest.For(requestId, invoice.TenantId, SavedRequest.Payment, first.Value.ReceiptNumber));
        _payments.GetByReceiptNumberAsync(first.Value.ReceiptNumber, Arg.Any<CancellationToken>()).Returns(invoice.Payments.Single());
        _uow.ClearReceivedCalls();

        // the invoice is paid now, so without the request id this would be refused
        var repeat = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 100m) with { RequestId = requestId }), default);

        Assert.True(repeat.IsSuccess);
        Assert.Equal(first.Value.ReceiptNumber, repeat.Value.ReceiptNumber);
        Assert.Single(invoice.Payments);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_RequestIdUsedForSomethingElse_IsRefused()
    {
        var requestId = Guid.NewGuid();
        _requests.FindAsync(requestId, Arg.Any<CancellationToken>())
            .Returns(SavedRequest.For(requestId, Guid.NewGuid(), SavedRequest.Expense, Guid.NewGuid().ToString()));

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(Guid.NewGuid(), 10m) with { RequestId = requestId }), default);

        Assert.Equal(RequestErrors.AlreadyUsed, result.Error);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PartialPayment_UpdatesBalanceAndTakesTheNextReceiptNumber()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 30m)), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("R-INV-2026-00001", result.Value.ReceiptNumber);
        Assert.Equal(70m, invoice.Balance);
        Assert.Equal(InvoicePaymentStatusEnum.PartiallyPaid, invoice.PaymentStatus);
        Assert.Equal(2, _counter.ReceiptNext);
    }

    [Fact]
    public async Task Handle_PayingTheRest_ClearsTheStudentsBalanceBadge()
    {
        var student = BillingTestData.Student(Guid.NewGuid(), _branchId);
        student.HasBalanceDue = true;
        var invoice = BillingTestData.Invoice(_branchId, student.FamilyId!.Value, 100m, studentId: student.Id);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        _students.GetByIdsAnyStatusAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns(new List<Student> { student });
        _invoices.StudentHasOtherOpenInvoiceAsync(student.Id, Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 100m)), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(InvoicePaymentStatusEnum.Paid, invoice.PaymentStatus);
        Assert.False(student.HasBalanceDue);
    }

    [Fact]
    public async Task Handle_PayingTheRest_KeepsTheBadgeWhenAnotherInvoiceIsOpen()
    {
        var student = BillingTestData.Student(Guid.NewGuid(), _branchId);
        student.HasBalanceDue = true;
        var invoice = BillingTestData.Invoice(_branchId, student.FamilyId!.Value, 100m, studentId: student.Id);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        _students.GetByIdsAnyStatusAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns(new List<Student> { student });
        _invoices.StudentHasOtherOpenInvoiceAsync(student.Id, Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns(true);

        await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 100m)), default);

        Assert.True(student.HasBalanceDue);
    }

    [Fact]
    public async Task Handle_MoreThanTheBalance_ReturnsExceedsBalance()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 100.001m)), default);

        Assert.Equal(PaymentErrors.ExceedsBalance, result.Error);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Handle_AmountNotPositive_ReturnsAmountInvalid(double amount)
    {
        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(Guid.NewGuid(), (decimal)amount)), default);

        Assert.Equal(PaymentErrors.AmountInvalid, result.Error);
    }

    [Fact]
    public async Task Handle_InvoiceMissing_ReturnsInvoiceNotFound()
    {
        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(Guid.NewGuid(), 10m)), default);

        Assert.Equal(PaymentErrors.InvoiceNotFound, result.Error);
    }

    [Fact]
    public async Task Handle_VoidInvoice_ReturnsInvoiceVoid()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        invoice.Status = InvoiceStatusEnum.Void;
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 10m)), default);

        Assert.Equal(PaymentErrors.InvoiceVoid, result.Error);
    }

    [Theory]
    [InlineData(1)]    // the future
    [InlineData(-31)]  // more than 30 days back
    public async Task Handle_DayReceivedOutOfRange_ReturnsDateInvalid(int offsetDays)
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        invoice.IssueDate = BillingTestData.Today.AddDays(-60);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);

        var result = await CreateSut().Handle(
            new RecordPaymentCommand(Model(invoice.Id, 10m, BillingTestData.Today.AddDays(offsetDays))), default);

        Assert.Equal(PaymentErrors.DateInvalid, result.Error);
    }

    [Fact]
    public async Task Handle_DayReceivedBeforeTheInvoiceDate_ReturnsDateInvalid()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);

        var result = await CreateSut().Handle(
            new RecordPaymentCommand(Model(invoice.Id, 10m, BillingTestData.Today.AddDays(-1))), default);

        Assert.Equal(PaymentErrors.DateInvalid, result.Error);
    }

    [Fact]
    public async Task Handle_WhenAnotherReceiptTookTheNumber_ReturnsCounterBusy()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        _uow.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns<Task<int>>(_ => throw new ConcurrencyConflictException("taken", new InvalidOperationException()));

        var result = await CreateSut().Handle(new RecordPaymentCommand(Model(invoice.Id, 10m)), default);

        Assert.Equal(PaymentErrors.CounterBusy, result.Error);
    }
}

public class PayFamilyBalanceCommandHandlerTests
{
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IStudentRepository _students = Substitute.For<IStudentRepository>();
    private readonly IDocumentCounterRepository _counters = Substitute.For<IDocumentCounterRepository>();
    private readonly IBillingSettingsRepository _settings = Substitute.For<IBillingSettingsRepository>();
    private readonly IPaymentRepository _payments = Substitute.For<IPaymentRepository>();
    private readonly ISavedRequestRepository _requests = Substitute.For<ISavedRequestRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly DocumentCounter _counter = new() { Key = "billing-INV-2026", CreatedOn = DateTimeOffset.UtcNow };

    public PayFamilyBalanceCommandHandlerTests()
        => _counters.GetOrCreateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_counter);

    private PayFamilyBalanceCommandHandler CreateSut()
        => new(_invoices, _students, _counters, _settings, new FixedClock(), _uow, _requests, _payments, NullLogger<PayFamilyBalanceCommandHandler>.Instance);

    [Fact]
    public async Task Handle_SameRequestIdAgain_ReturnsTheSameReceipts()
    {
        var familyId = Guid.NewGuid();
        var oldest = BillingTestData.Invoice(_branchId, familyId, 60m, "INV-2026-00001");
        var newest = BillingTestData.Invoice(_branchId, familyId, 80m, "INV-2026-00002");
        _invoices.GetOpenByFamilyAsync(familyId, Arg.Any<CancellationToken>()).Returns(new List<Invoice> { oldest, newest });
        var model = new PayFamilyBalanceModel
        {
            FamilyId = familyId, Amount = 100m, Method = PaymentMethodEnum.Cash, RequestId = Guid.NewGuid(),
            CreatedByEmail = "staff@a.test", CreatedByName = "Staff"
        };
        SavedRequest? stored = null;
        _requests.When(r => r.Add(Arg.Any<SavedRequest>())).Do(c => stored = c.Arg<SavedRequest>());

        var first = await CreateSut().Handle(new PayFamilyBalanceCommand(model), default);

        _requests.FindAsync(model.RequestId!.Value, Arg.Any<CancellationToken>()).Returns(stored);
        foreach (var payment in oldest.Payments.Concat(newest.Payments))
            _payments.GetByReceiptNumberAsync(payment.ReceiptNumber, Arg.Any<CancellationToken>()).Returns(payment);
        _uow.ClearReceivedCalls();

        var repeat = await CreateSut().Handle(new PayFamilyBalanceCommand(model), default);

        Assert.Equal(first.Value.Select(p => p.ReceiptNumber), repeat.Value.Select(p => p.ReceiptNumber));
        Assert.Equal(2, repeat.Value.Count);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_SplitsTheAmountAcrossOpenInvoicesOldestFirst_OneReceiptEach()
    {
        var familyId = Guid.NewGuid();
        var oldest = BillingTestData.Invoice(_branchId, familyId, 60m, "INV-2026-00001");
        var newest = BillingTestData.Invoice(_branchId, familyId, 80m, "INV-2026-00002");
        _invoices.GetOpenByFamilyAsync(familyId, Arg.Any<CancellationToken>()).Returns(new List<Invoice> { oldest, newest });

        var result = await CreateSut().Handle(new PayFamilyBalanceCommand(new PayFamilyBalanceModel
        {
            FamilyId = familyId, Amount = 100m, Method = PaymentMethodEnum.Cash, CreatedByEmail = "s", CreatedByName = "S"
        }), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value.Count);
        Assert.Equal(60m, oldest.AmountPaid);
        Assert.Equal(InvoicePaymentStatusEnum.Paid, oldest.PaymentStatus);
        Assert.Equal(40m, newest.AmountPaid);
        Assert.Equal(InvoicePaymentStatusEnum.PartiallyPaid, newest.PaymentStatus);
        Assert.Equal(["R-INV-2026-00001", "R-INV-2026-00002"], result.Value.Select(p => p.ReceiptNumber).ToArray());
    }

    [Fact]
    public async Task Handle_MoreThanTheFamilyOwes_ReturnsExceedsBalance()
    {
        var familyId = Guid.NewGuid();
        _invoices.GetOpenByFamilyAsync(familyId, Arg.Any<CancellationToken>())
            .Returns(new List<Invoice> { BillingTestData.Invoice(_branchId, familyId, 50m) });

        var result = await CreateSut().Handle(new PayFamilyBalanceCommand(new PayFamilyBalanceModel
        {
            FamilyId = familyId, Amount = 51m, Method = PaymentMethodEnum.Cash
        }), default);

        Assert.Equal(PaymentErrors.ExceedsBalance, result.Error);
    }

    [Fact]
    public async Task Handle_NoOpenInvoices_ReturnsNothingToPay()
    {
        _invoices.GetOpenByFamilyAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(new List<Invoice>());
        var result = await CreateSut().Handle(new PayFamilyBalanceCommand(new PayFamilyBalanceModel
        {
            FamilyId = Guid.NewGuid(), Amount = 10m, Method = PaymentMethodEnum.Cash
        }), default);

        Assert.Equal(PaymentErrors.NothingToPay, result.Error);
    }
}

public class VoidPaymentCommandHandlerTests
{
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly IPaymentRepository _payments = Substitute.For<IPaymentRepository>();
    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IStudentRepository _students = Substitute.For<IStudentRepository>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();
    private readonly IBillingSettingsRepository _settings = Substitute.For<IBillingSettingsRepository>();
    private readonly IUserContext _user = Substitute.For<IUserContext>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private VoidPaymentCommandHandler CreateSut()
        => new(_payments, _invoices, _students, _audit, _settings, _user, _uow, NullLogger<VoidPaymentCommandHandler>.Instance);

    private (Invoice Invoice, Payment Payment) PaidInvoice()
    {
        var invoice = BillingTestData.Invoice(_branchId, Guid.NewGuid(), 100m);
        var payment = new Payment
        {
            Id = Guid.NewGuid(), BranchId = _branchId, Invoice = invoice, InvoiceId = invoice.Id, FamilyId = invoice.FamilyId,
            ReceiptNumber = "R-INV-2026-00001", Amount = 100m, Status = RecordStatusEnum.Valid,
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        };
        invoice.Payments.Add(payment);
        invoice.ApplyPaid(100m);
        _payments.GetByIdAsync(payment.Id, Arg.Any<CancellationToken>()).Returns(payment);
        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        return (invoice, payment);
    }

    private static VoidModel Model(Guid id, string reason = "mistake") => new()
    {
        Id = id, Reason = reason, VoidedByEmail = "owner@a.test", VoidedByName = "Owner"
    };

    [Fact]
    public async Task Handle_Manager_IsRefused()
    {
        _user.IsSuperAdmin.Returns(false);
        var (_, payment) = PaidInvoice();

        var result = await CreateSut().Handle(new VoidPaymentCommand(Model(payment.Id)), default);

        Assert.Equal(PaymentErrors.OwnerOnly, result.Error);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Owner_VoidsTheReceiptAndTheInvoiceOwesAgain()
    {
        _students.GetByIdsAnyStatusAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns(new List<Student>());
        _user.IsSuperAdmin.Returns(true);
        var (invoice, payment) = PaidInvoice();

        var result = await CreateSut().Handle(new VoidPaymentCommand(Model(payment.Id, "wrongAmount")), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(RecordStatusEnum.Void, payment.Status);
        Assert.Equal("wrongAmount", payment.VoidReason);
        Assert.Equal(100m, invoice.Balance);
        Assert.Equal(InvoicePaymentStatusEnum.Unpaid, invoice.PaymentStatus);
        _audit.Received(1).Add(Arg.Is<AuditLogEntry>(e => e.Action == "PaymentVoided"));
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownReason_IsRejected()
    {
        _user.IsSuperAdmin.Returns(true);
        var (_, payment) = PaidInvoice();

        var result = await CreateSut().Handle(new VoidPaymentCommand(Model(payment.Id, "because")), default);

        Assert.Equal(PaymentErrors.VoidReasonInvalid, result.Error);
    }

    [Fact]
    public async Task Handle_AlreadyVoid_ReturnsAlreadyVoid()
    {
        _user.IsSuperAdmin.Returns(true);
        var (_, payment) = PaidInvoice();
        payment.Status = RecordStatusEnum.Void;

        var result = await CreateSut().Handle(new VoidPaymentCommand(Model(payment.Id)), default);

        Assert.Equal(PaymentErrors.AlreadyVoid, result.Error);
    }
}

public class VoidInvoiceCommandHandlerTests
{
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly IInvoiceRepository _invoices = Substitute.For<IInvoiceRepository>();
    private readonly IEnrollmentRepository _enrollments = Substitute.For<IEnrollmentRepository>();
    private readonly IStudentRepository _students = Substitute.For<IStudentRepository>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();
    private readonly IBillingSettingsRepository _settings = Substitute.For<IBillingSettingsRepository>();
    private readonly IUserContext _user = Substitute.For<IUserContext>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    public VoidInvoiceCommandHandlerTests() => _user.IsSuperAdmin.Returns(true);

    private VoidInvoiceCommandHandler CreateSut()
        => new(_invoices, _enrollments, _students, _audit, _settings, _user, new FixedClock(), _uow, NullLogger<VoidInvoiceCommandHandler>.Instance);

    private static VoidModel Model(Guid id, string reason = "mistake") => new()
    {
        Id = id, Reason = reason, VoidedByEmail = "owner@a.test", VoidedByName = "Owner"
    };

    private (Invoice Invoice, Enrollment Enrollment, Student Student) SoldInvoice(Enrollment? previous = null)
    {
        var student = BillingTestData.Student(Guid.NewGuid(), _branchId);
        var invoice = BillingTestData.Invoice(_branchId, student.FamilyId!.Value, 100m, studentId: student.Id);
        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(), BranchId = _branchId, StudentId = student.Id, Invoice = invoice, InvoiceId = invoice.Id,
            PlanId = Guid.NewGuid(), PlanName = "Monthly", PreviousEnrollmentId = previous?.Id,
            StartDate = BillingTestData.Today, EndDate = BillingTestData.Today.AddMonths(1).AddDays(-1),
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        };
        invoice.Enrollments.Add(enrollment);

        student.CurrentEnrollmentId = enrollment.Id;
        student.SubscriptionPlanId = enrollment.PlanId;
        student.EndDate = enrollment.EndDate;
        student.HasBalanceDue = true;

        _invoices.GetByIdAsync(invoice.Id, Arg.Any<CancellationToken>()).Returns(invoice);
        _enrollments.GetLatestAsync(student.Id, Arg.Any<CancellationToken>()).Returns(enrollment);
        _students.GetByIdsAnyStatusAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>()).Returns(new List<Student> { student });
        if (previous is not null)
            _enrollments.GetByIdAsync(previous.Id, Arg.Any<CancellationToken>()).Returns(previous);

        return (invoice, enrollment, student);
    }

    [Fact]
    public async Task Handle_Manager_IsRefused()
    {
        _user.IsSuperAdmin.Returns(false);
        var (invoice, _, _) = SoldInvoice();

        var result = await CreateSut().Handle(new VoidInvoiceCommand(Model(invoice.Id)), default);

        Assert.Equal(InvoiceErrors.OwnerOnly, result.Error);
    }

    [Fact]
    public async Task Handle_NothingPaid_VoidsInvoiceCancelsSubscriptionAndClearsTheStudent()
    {
        var (invoice, enrollment, student) = SoldInvoice();

        var result = await CreateSut().Handle(new VoidInvoiceCommand(Model(invoice.Id, "wrongPlan")), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(InvoiceStatusEnum.Void, invoice.Status);
        Assert.Equal(0m, invoice.Balance);
        Assert.True(enrollment.IsCancelled);
        Assert.Null(student.SubscriptionPlanId);
        Assert.Null(student.EndDate);
        Assert.Null(student.CurrentEnrollmentId);
        Assert.False(student.HasBalanceDue);
        _audit.Received(1).Add(Arg.Is<AuditLogEntry>(e => e.Action == "InvoiceVoided"));
    }

    [Fact]
    public async Task Handle_WithAPreviousSubscription_TheStudentGoesBackToIt()
    {
        var previous = new Enrollment
        {
            Id = Guid.NewGuid(), BranchId = _branchId, PlanId = Guid.NewGuid(), PlanName = "Old plan", PlanPrice = 70m, PlanDurationMonths = 1,
            StartDate = BillingTestData.Today.AddMonths(-1), EndDate = BillingTestData.Today.AddDays(-1),
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        };
        var (invoice, _, student) = SoldInvoice(previous);

        var result = await CreateSut().Handle(new VoidInvoiceCommand(Model(invoice.Id)), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(previous.Id, student.CurrentEnrollmentId);
        Assert.Equal(previous.PlanId, student.SubscriptionPlanId);
        Assert.Equal(previous.EndDate, student.EndDate);
        Assert.Equal("Old plan", student.CurrentPlanName);
    }

    [Fact]
    public async Task Handle_WithAValidReceipt_ReturnsHasPayments()
    {
        var (invoice, _, _) = SoldInvoice();
        invoice.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(), Status = RecordStatusEnum.Valid, Amount = 10m, Invoice = invoice,
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        });

        var result = await CreateSut().Handle(new VoidInvoiceCommand(Model(invoice.Id)), default);

        Assert.Equal(InvoiceErrors.HasPayments, result.Error);
    }

    [Fact]
    public async Task Handle_WhenAChildHasALaterSubscription_ReturnsNotLatestSubscription()
    {
        var (invoice, enrollment, student) = SoldInvoice();
        var later = new Enrollment
        {
            Id = Guid.NewGuid(), StudentId = student.Id, CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = "a", CreatedByName = "a"
        };
        _enrollments.GetLatestAsync(student.Id, Arg.Any<CancellationToken>()).Returns(later);

        var result = await CreateSut().Handle(new VoidInvoiceCommand(Model(invoice.Id)), default);

        Assert.Equal(InvoiceErrors.NotLatestSubscription, result.Error);
        Assert.False(enrollment.IsCancelled);
        Assert.Equal(InvoiceStatusEnum.Issued, invoice.Status);
    }

    [Fact]
    public async Task Handle_AlreadyVoid_ReturnsAlreadyVoid()
    {
        var (invoice, _, _) = SoldInvoice();
        invoice.Status = InvoiceStatusEnum.Void;

        var result = await CreateSut().Handle(new VoidInvoiceCommand(Model(invoice.Id)), default);

        Assert.Equal(InvoiceErrors.AlreadyVoid, result.Error);
    }
}

public class ExpenseCommandHandlerTests
{
    private readonly Guid _branchId = Guid.NewGuid();
    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly IAuditLogRepository _audit = Substitute.For<IAuditLogRepository>();
    private readonly IBillingSettingsRepository _settings = Substitute.For<IBillingSettingsRepository>();
    private readonly IUserContext _user = Substitute.For<IUserContext>();
    private readonly ISavedRequestRepository _requests = Substitute.For<ISavedRequestRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();

    private CreateExpenseCommandHandler CreateSut()
        => new(_expenses, _settings, _user, new FixedClock(), _uow, _requests, NullLogger<CreateExpenseCommandHandler>.Instance);

    private VoidExpenseCommandHandler VoidSut()
        => new(_expenses, _audit, _settings, _user, _uow, NullLogger<VoidExpenseCommandHandler>.Instance);

    private static ExpenseModel Model(ExpenseCategoryEnum category = ExpenseCategoryEnum.Rent, decimal amount = 250m,
        DateOnly? date = null, string? note = null) => new()
    {
        Category = category, Amount = amount, Date = date, Method = PaymentMethodEnum.Cash, Note = note,
        CreatedByEmail = "m@a.test", CreatedByName = "M"
    };

    [Fact]
    public async Task Create_SameRequestIdAgain_ReturnsTheFirstExpense()
    {
        var model = Model() with { RequestId = Guid.NewGuid() };
        SavedRequest? stored = null;
        Expense? saved = null;
        _requests.When(r => r.Add(Arg.Any<SavedRequest>())).Do(c => stored = c.Arg<SavedRequest>());
        _expenses.When(r => r.Add(Arg.Any<Expense>())).Do(c => saved = c.Arg<Expense>());
        var first = await CreateSut().Handle(new CreateExpenseCommand(model, _branchId, _tenantId), default);
        _requests.FindAsync(model.RequestId!.Value, Arg.Any<CancellationToken>()).Returns(stored);
        _expenses.GetByIdAsync(saved!.Id, Arg.Any<CancellationToken>()).Returns(saved);

        var repeat = await CreateSut().Handle(new CreateExpenseCommand(model, _branchId, _tenantId), default);

        Assert.Equal(first.Value.Id, repeat.Value.Id);
        Assert.NotEqual(Guid.Empty, repeat.Value.Id);
        _expenses.Received(1).Add(Arg.Any<Expense>());
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_Valid_SavesTheExpenseAsToday()
    {
        var result = await CreateSut().Handle(new CreateExpenseCommand(Model(), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(BillingTestData.Today, result.Value.Date);
        Assert.False(result.Value.OwnerOnly);
        _expenses.Received(1).Add(Arg.Any<Expense>());
    }

    [Fact]
    public async Task Create_SalariesByAManager_IsRefused()
    {
        _user.IsSuperAdmin.Returns(false);

        var result = await CreateSut().Handle(new CreateExpenseCommand(Model(ExpenseCategoryEnum.Salaries), _branchId, _tenantId), default);

        Assert.Equal(ExpenseErrors.OwnerOnly, result.Error);
    }

    [Fact]
    public async Task Create_SalariesByTheOwner_AreOwnerOnly()
    {
        _user.IsSuperAdmin.Returns(true);

        var result = await CreateSut().Handle(new CreateExpenseCommand(Model(ExpenseCategoryEnum.Salaries), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.OwnerOnly);
    }

    [Fact]
    public async Task Create_UnknownCategory_IsRejected()
    {
        var result = await CreateSut().Handle(new CreateExpenseCommand(Model((ExpenseCategoryEnum)42), _branchId, _tenantId), default);

        Assert.Equal(ExpenseErrors.CategoryInvalid, result.Error);
        _expenses.DidNotReceive().Add(Arg.Any<Expense>());
    }

    [Fact]
    public async Task Create_UnknownPaymentMethod_IsRejected()
    {
        var model = new ExpenseModel { Category = ExpenseCategoryEnum.Rent, Amount = 10m, Method = (PaymentMethodEnum)99 };

        var result = await CreateSut().Handle(new CreateExpenseCommand(model, _branchId, _tenantId), default);

        Assert.Equal(ExpenseErrors.MethodInvalid, result.Error);
    }

    [Fact]
    public async Task Create_OtherWithoutANote_IsRejected()
    {
        var result = await CreateSut().Handle(new CreateExpenseCommand(Model(ExpenseCategoryEnum.Other), _branchId, _tenantId), default);

        Assert.Equal(ExpenseErrors.NoteRequired, result.Error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100000)]
    public async Task Create_AmountOutOfRange_IsRejected(int amount)
    {
        var result = await CreateSut().Handle(new CreateExpenseCommand(Model(amount: amount), _branchId, _tenantId), default);

        Assert.Equal(ExpenseErrors.AmountInvalid, result.Error);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-91)]
    public async Task Create_DateOutOfRange_IsRejected(int offsetDays)
    {
        var result = await CreateSut().Handle(
            new CreateExpenseCommand(Model(date: BillingTestData.Today.AddDays(offsetDays)), _branchId, _tenantId), default);

        Assert.Equal(ExpenseErrors.DateInvalid, result.Error);
    }

    [Fact]
    public async Task Create_NinetyDaysBack_IsAllowed()
    {
        var result = await CreateSut().Handle(
            new CreateExpenseCommand(Model(date: BillingTestData.Today.AddDays(-90)), _branchId, _tenantId), default);

        Assert.True(result.IsSuccess);
    }

    private Expense Existing(string enteredBy = "m@a.test", bool ownerOnly = false)
    {
        var expense = new Expense
        {
            Id = Guid.NewGuid(), BranchId = _branchId, Amount = 50m, OwnerOnly = ownerOnly, Date = BillingTestData.Today,
            CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = enteredBy, CreatedByName = "X"
        };
        _expenses.GetByIdAsync(expense.Id, Arg.Any<CancellationToken>()).Returns(expense);
        return expense;
    }

    private static VoidModel VoidModel(Guid id, string by, string reason = "mistake") => new()
    {
        Id = id, Reason = reason, VoidedByEmail = by, VoidedByName = "Someone"
    };

    [Fact]
    public async Task Void_ManagerVoidsTheirOwn_Succeeds()
    {
        _user.IsSuperAdmin.Returns(false);
        var expense = Existing("m@a.test");

        var result = await VoidSut().Handle(new VoidExpenseCommand(VoidModel(expense.Id, "m@a.test")), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(RecordStatusEnum.Void, expense.Status);
    }

    [Fact]
    public async Task Void_ManagerVoidsSomeoneElses_IsRefused()
    {
        _user.IsSuperAdmin.Returns(false);
        var expense = Existing("other@a.test");

        var result = await VoidSut().Handle(new VoidExpenseCommand(VoidModel(expense.Id, "m@a.test")), default);

        Assert.Equal(ExpenseErrors.CannotVoidOthers, result.Error);
    }

    [Fact]
    public async Task Void_OwnerVoidsAny_Succeeds()
    {
        _user.IsSuperAdmin.Returns(true);
        var expense = Existing("other@a.test");

        var result = await VoidSut().Handle(new VoidExpenseCommand(VoidModel(expense.Id, "owner@a.test", "moneyBack")), default);

        Assert.True(result.IsSuccess);
        _audit.Received(1).Add(Arg.Is<AuditLogEntry>(e => e.Action == "ExpenseVoided"));
    }

    [Fact]
    public async Task Void_ASalaryAsAManager_LooksLikeItDoesNotExist()
    {
        _user.IsSuperAdmin.Returns(false);
        var expense = Existing("m@a.test", ownerOnly: true);

        var result = await VoidSut().Handle(new VoidExpenseCommand(VoidModel(expense.Id, "m@a.test")), default);

        Assert.Equal(ExpenseErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Void_UnknownReason_IsRejected()
    {
        _user.IsSuperAdmin.Returns(true);
        var expense = Existing();

        var result = await VoidSut().Handle(new VoidExpenseCommand(VoidModel(expense.Id, "o@a.test", "nope")), default);

        Assert.Equal(ExpenseErrors.VoidReasonInvalid, result.Error);
    }
}
