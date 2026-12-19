using Dojo.Application.Mappings.Billing;
using Dojo.Application.Models.Checkout;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Dojo.Domain.Services.Checkout;
using Shared.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Application.Services.Checkout;

/// <summary>A line of a checkout with everything it was priced from.</summary>
public sealed record PlannedLine(
    Student        Student,
    SubscriptionPlan Plan,
    Enrollment?    Previous,
    DateOnly?      PreviousEnd,
    DateOnly       SuggestedStart,
    DateOnly       RangeFirst,
    DateOnly       RangeLast,
    DiscountReason? Reason,
    LineQuote      Quote);

/// <summary>A checkout loaded and priced: the quote plus everything Confirm needs to save it.</summary>
public sealed class CheckoutPlan
{
    public required Family          Family      { get; init; }
    public required BillingSettings Settings    { get; init; }
    public required BillingRules    Rules       { get; init; }
    public required PriceCalculator Calculator  { get; init; }
    public required DateOnly        Today       { get; init; }
    public required IReadOnlyList<PlannedLine> Lines { get; init; }
    public required CheckoutQuote   Quote       { get; init; }
}

/// <summary>Who is selling and where: the inputs that are not part of the checkout itself.</summary>
public sealed record CheckoutContext(Guid BranchId, Guid TenantId, bool IsOwner, DateOnly Today, string ActorEmail, string ActorName);

/// <summary>
/// Loads a checkout's family, children, plans, previous subscriptions and billing settings, then prices it with the
/// <see cref="PriceCalculator"/>: dates, the family discount, the seller's discount limit, bus and registration fee.
/// Shared by the live quote and by Confirm, so the price the screen shows is the price that gets saved.
/// </summary>
public sealed class CheckoutPlanner
{
    public const int MaxChildren = 6;

    private readonly IBillingSettingsRepository _settings;
    private readonly IFamilyRepository          _families;
    private readonly IStudentRepository         _students;
    private readonly ISubscriptionPlanRepository _plans;
    private readonly IEnrollmentRepository      _enrollments;

    public CheckoutPlanner(
        IBillingSettingsRepository settings,
        IFamilyRepository families,
        IStudentRepository students,
        ISubscriptionPlanRepository plans,
        IEnrollmentRepository enrollments)
    {
        _settings    = settings;
        _families    = families;
        _students    = students;
        _plans       = plans;
        _enrollments = enrollments;
    }

    /// <param name="persistDefaultSettings">
    /// When the owner never saved settings, the documented defaults are used. Confirm passes true so the defaults the
    /// sale was priced with are stored (and the discount reason ids that were used exist); a live quote passes false.
    /// </param>
    public async Task<Result<CheckoutPlan>> PlanAsync(
        CheckoutModel model, CheckoutContext context, bool persistDefaultSettings, CancellationToken cancellationToken)
    {
        if (context.BranchId == Guid.Empty)
            return Result.Failure<CheckoutPlan>(CheckoutErrors.BranchRequired);

        if (model.Lines.Count == 0)
            return Result.Failure<CheckoutPlan>(CheckoutErrors.NoLines);

        if (model.Lines.Count > MaxChildren)
            return Result.Failure<CheckoutPlan>(CheckoutErrors.TooManyChildren);

        if (model.Lines.Select(l => l.StudentId).Distinct().Count() != model.Lines.Count)
            return Result.Failure<CheckoutPlan>(CheckoutErrors.DuplicateStudent);

        var family = await _families.GetByIdAsync(model.FamilyId, cancellationToken);
        if (family is null || family.BranchId != context.BranchId)
            return Result.Failure<CheckoutPlan>(CheckoutErrors.FamilyNotFound);

        // ── Billing settings (the documented defaults until the owner first saves) ─────────────────
        var settings = await _settings.GetAsync(cancellationToken);
        if (settings is null)
        {
            settings = BillingSettingsMappings.CreateDefaults(context.ActorEmail, context.ActorName);
            if (persistDefaultSettings)
                _settings.Add(settings);
        }

        var rules      = settings.ToRules();
        var calculator = PriceCalculator.ForSeller(rules, context.IsOwner);

        // ── The children ───────────────────────────────────────────────────────────────────────────
        var students = (await _students.GetByIdsAnyStatusAsync(model.Lines.Select(l => l.StudentId), cancellationToken))
            .ToDictionary(s => s.Id);

        foreach (var line in model.Lines)
        {
            if (!students.TryGetValue(line.StudentId, out var student))
                return Result.Failure<CheckoutPlan>(CheckoutErrors.StudentNotFound);

            if (student.FamilyId != family.Id || student.BranchId != context.BranchId)
                return Result.Failure<CheckoutPlan>(CheckoutErrors.StudentNotInFamily);

            // A frozen brother or sister can't be added to a checkout until he's unfrozen.
            if (student.StatusId == (short)StudentStatusEnum.Frozen)
                return Result.Failure<CheckoutPlan>(CheckoutErrors.StudentFrozen);
        }

        // ── The plans ──────────────────────────────────────────────────────────────────────────────
        var plans = new Dictionary<Guid, SubscriptionPlan>();
        foreach (var planId in model.Lines.Select(l => l.PlanId).Distinct())
        {
            var plan = await _plans.GetByIdAsync(planId, cancellationToken);
            if (plan is null)
                return Result.Failure<CheckoutPlan>(CheckoutErrors.PlanNotFound);

            // A plan can only be sold at its own branch.
            if (plan.BranchId != context.BranchId)
                return Result.Failure<CheckoutPlan>(CheckoutErrors.PlanBranchMismatch);

            plans[planId] = plan;
        }

        // ── Each child's latest subscription, for the dates and the kind ───────────────────────────
        var previous = new Dictionary<Guid, Enrollment?>();
        foreach (var line in model.Lines)
            previous[line.StudentId] = await _enrollments.GetLatestAsync(line.StudentId, cancellationToken);

        var siblings = (await _students.GetByFamilyAsync(family.Id, cancellationToken))
            .Select(s => new SiblingSnapshot(
                s.Id, s.BranchId, s.LeftOn, s.StatusId == (short)StudentStatusEnum.Frozen, s.EndDate))
            .ToList();

        // ── Build and price the lines ──────────────────────────────────────────────────────────────
        var inputs  = new List<CheckoutLineInput>();
        var details = new List<(Student Student, SubscriptionPlan Plan, Enrollment? Previous, DateOnly? PreviousEnd,
                                DateOnly Suggested, (DateOnly First, DateOnly Last) Range, DiscountReason? Reason)>();

        foreach (var line in model.Lines)
        {
            var student = students[line.StudentId];
            var plan    = plans[line.PlanId];
            var prev    = previous[line.StudentId];

            // Students registered before subscriptions were tracked only have their summary end date.
            var previousEnd = prev?.EndDate ?? student.EndDate;

            var suggested = calculator.SuggestedStartDate(previousEnd, context.Today);
            var range     = calculator.StartDateRange(previousEnd, context.Today);
            var start     = line.StartDate ?? suggested;

            if (start < range.First || start > range.Last)
                return Result.Failure<CheckoutPlan>(CheckoutErrors.StartDateOutOfRange);

            DiscountReason? reason = null;
            DiscountInput?  discount = null;

            if (line.DiscountReasonId is { } reasonId)
            {
                reason = settings.DiscountReasons.FirstOrDefault(
                    r => r.Id == reasonId && r.StatusId == (short)EntityStatusEnum.Active);

                if (reason is null)
                    return Result.Failure<CheckoutPlan>(CheckoutErrors.ReasonNotFound);

                // Pick the reason first, then the value: a value the owner locked is filled in and cannot be changed.
                var type  = line.DiscountType  ?? reason.DefaultType  ?? DiscountTypeEnum.Percentage;
                var value = reason.StaffCanChangeValue
                    ? line.DiscountValue ?? reason.DefaultValue ?? 0m
                    : reason.DefaultValue ?? 0m;

                if (!reason.StaffCanChangeValue)
                    type = reason.DefaultType ?? type;

                discount = new DiscountInput(reason.Id, reason.Name, type, value, reason.IsFamily, reason.NoteRequired, line.DiscountNote);
            }

            inputs.Add(new CheckoutLineInput(
                student.Id,
                new PlanTerms(plan.Id, plan.Name, plan.DurationMonths, plan.SessionsPerWeek, plan.Price,
                              plan.StatusId == (short)EntityStatusEnum.Active),
                start, previousEnd, discount, line.BusMonthlyFee, line.BusPickupArea));

            details.Add((student, plan, prev, previousEnd, suggested, range, reason));
        }

        // The family discount is filled in on every eligible child who has no discount yet (one per line).
        var eligible = calculator.FamilyEligibleIds(context.BranchId, inputs.Select(i => i.StudentId), siblings, context.Today);
        inputs = calculator.WithFamilyDiscounts(inputs, eligible);

        var quote = calculator.Quote(inputs, eligible);

        var planned = new List<PlannedLine>();
        for (var i = 0; i < details.Count; i++)
        {
            var d = details[i];
            // A reason that was auto-filled (the family one) is the family reason of the settings.
            var reason = d.Reason ?? (quote.Lines[i].Line.Discount is { } applied
                ? settings.DiscountReasons.FirstOrDefault(r => r.Id == applied.ReasonId)
                : null);

            planned.Add(new PlannedLine(d.Student, d.Plan, d.Previous, d.PreviousEnd, d.Suggested, d.Range.First, d.Range.Last, reason, quote.Lines[i]));
        }

        return Result.Success(new CheckoutPlan
        {
            Family     = family,
            Settings   = settings,
            Rules      = rules,
            Calculator = calculator,
            Today      = context.Today,
            Lines      = planned,
            Quote      = quote
        });
    }
}
