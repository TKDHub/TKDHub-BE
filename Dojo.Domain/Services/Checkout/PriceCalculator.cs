using Dojo.Domain.Enums;

namespace Dojo.Domain.Services.Checkout;

/// <summary>
/// Works out checkout prices: each line's dates, discount, bus and registration fee, then the invoice totals.
/// It also says who gets the family discount and when a subscription starts. Pure: no clock, no storage, so
/// "today" is passed in. Rules: docs/students-and-billing.md §3, §4, §5, §7, §8, §10 and decision 5.
/// </summary>
public sealed class PriceCalculator
{
    /// <summary>How far back and ahead of today staff may move a start date.</summary>
    public const int StartDaysBack  = 30;
    public const int StartDaysAhead = 60;

    private readonly BillingRules _rules;

    /// <summary>
    /// The seller's discount limit as a percent of the plan price. <c>null</c> means no limit (owners).
    /// </summary>
    public int? DiscountCapPercent { get; }

    public PriceCalculator(BillingRules rules, int? discountCapPercent)
    {
        _rules             = rules;
        DiscountCapPercent = discountCapPercent;
    }

    /// <summary>The calculator for a seller: owners have no limit, managers the manager cap.</summary>
    public static PriceCalculator ForSeller(BillingRules rules, bool isOwner)
        => new(rules, isOwner ? null : rules.ManagerDiscountCapPercent);

    // ── Money ────────────────────────────────────────────────────

    /// <summary>A percent of <paramref name="amount"/>, rounded to the nearest fils, halves up (5% of 45.255 is 2.263).</summary>
    public static decimal Percentage(decimal amount, decimal percent)
        => Math.Round(amount * percent / 100m, 3, MidpointRounding.AwayFromZero);

    // ── Start dates (§8) ─────────────────────────────────────────

    /// <summary>
    /// When a new subscription should start, before staff change it: the first one starts today; one still running,
    /// or ended within the grace period, continues the day after <paramref name="previousEnd"/>; after that it starts today.
    /// <paramref name="firstClassAfterExpiry"/> is the class day Renew or Choose a plan was opened for from Attendance's
    /// "Can't check in": the new one covers that class.
    /// </summary>
    public DateOnly SuggestedStartDate(DateOnly? previousEnd, DateOnly today, DateOnly? firstClassAfterExpiry = null)
    {
        var (first, _) = StartDateRange(previousEnd, today);

        DateOnly? back = firstClassAfterExpiry is { } day && day >= first && day <= today ? day : null;

        if (previousEnd is not { } end)
            return back ?? today;

        var dayAfter = end.AddDays(1);

        if (SubscriptionDates.DaysBetween(end, today) <= _rules.GraceDays)
            return dayAfter;

        if (back is { } b)
            return SubscriptionDates.DaysBetween(end, b) <= _rules.GraceDays ? dayAfter : b;

        return today;
    }

    /// <summary>
    /// The days staff may pick as the start: from 30 days before today to 60 days after it, and never on or before
    /// <paramref name="previousEnd"/>: subscriptions do not overlap. The window reaches back far enough for a renewal
    /// on the day after an end within the grace period.
    /// </summary>
    public (DateOnly First, DateOnly Last) StartDateRange(DateOnly? previousEnd, DateOnly today)
    {
        var first = today.AddDays(-Math.Max(StartDaysBack, _rules.GraceDays));

        if (previousEnd is { } end && first <= end)
            first = end.AddDays(1);

        var last = today.AddDays(StartDaysAhead);
        return (first, last < first ? first : last);
    }

    // ── The family discount (§4) ─────────────────────────────────

    /// <summary>
    /// Whether <paramref name="sibling"/> makes their brothers and sisters eligible on <paramref name="today"/>: an
    /// active or upcoming subscription, a freeze, or one that ended within the grace period. A student marked as left
    /// the center does not count, even with days left (decision of 2026-12-01).
    /// </summary>
    public bool CountsForFamily(SiblingSnapshot sibling, DateOnly today)
    {
        if (sibling.LeftOn is not null)
            return false;

        // Frozen is still a member, however long ago the paid days were.
        if (sibling.IsFrozen)
            return true;

        return sibling.MembershipEndDate is { } end
            && SubscriptionDates.DaysBetween(end, today) <= _rules.GraceDays;
    }

    /// <summary>
    /// The students of a checkout at <paramref name="branchId"/> who get the family discount on <paramref name="today"/>:
    /// those with another member of the family at the same branch who is in this checkout too, or who
    /// <see cref="CountsForFamily"/>. Siblings at other branches never count (decision 3).
    /// </summary>
    public HashSet<Guid> FamilyEligibleIds(
        Guid branchId,
        IEnumerable<Guid> checkoutStudentIds,
        IEnumerable<SiblingSnapshot> family,
        DateOnly today)
    {
        var inCheckout = checkoutStudentIds.ToHashSet();

        var counting = new HashSet<Guid>(inCheckout);
        foreach (var sibling in family)
        {
            if (sibling.BranchId == branchId && CountsForFamily(sibling, today))
                counting.Add(sibling.Id);
        }

        return inCheckout.Where(id => counting.Any(other => other != id)).ToHashSet();
    }

    /// <summary>
    /// <paramref name="lines"/> with the family discount filled in on every eligible line that has no discount yet.
    /// Lines that have one keep it: one discount per line.
    /// </summary>
    public List<CheckoutLineInput> WithFamilyDiscounts(IEnumerable<CheckoutLineInput> lines, ISet<Guid> familyEligibleIds)
    {
        var discount = _rules.FamilyDiscount;

        return lines
            .Select(line => discount is not null && line.Discount is null && familyEligibleIds.Contains(line.StudentId)
                ? line with { Discount = discount }
                : line)
            .ToList();
    }

    // ── Prices ───────────────────────────────────────────────────

    /// <summary>
    /// Every line priced, and the totals. <paramref name="familyEligibleIds"/> comes from
    /// <see cref="FamilyEligibleIds"/>: a family discount on anyone else blocks confirming.
    /// </summary>
    public CheckoutQuote Quote(IEnumerable<CheckoutLineInput> lines, ISet<Guid>? familyEligibleIds = null)
    {
        familyEligibleIds ??= new HashSet<Guid>();

        return new CheckoutQuote(lines
            .Select(line => QuoteLine(line, familyEligibleIds.Contains(line.StudentId)))
            .ToList());
    }

    public LineQuote QuoteLine(CheckoutLineInput line, bool familyEligible = false)
    {
        var issues = new HashSet<LineIssue>();
        var price  = line.Plan.Price;
        var limit  = DiscountLimitFor(price);

        var discountAmount = 0m;
        if (line.Discount is { } discount)
        {
            discountAmount = DiscountAmount(price, discount);

            if (!IsValidValue(discount))
                issues.Add(LineIssue.DiscountInvalid);

            if (!WithinLimit(discount, discountAmount, limit))
                issues.Add(LineIssue.DiscountOverLimit);

            if (discount.NoteRequired && !discount.HasNote)
                issues.Add(LineIssue.DiscountNoteMissing);

            if (discount.IsFamily && !familyEligible)
                issues.Add(LineIssue.FamilyDiscountNotEligible);
        }

        var busAmount = 0m;
        if (line.BusMonthlyFee is { } monthly)
        {
            if (monthly > 0)
                busAmount = monthly * line.Plan.DurationMonths;
            else
                issues.Add(LineIssue.BusFeeMissing);
        }

        if (!line.Plan.IsActive)
            issues.Add(LineIssue.PlanArchived);

        if (line.PreviousEndDate is { } previousEnd && line.StartDate <= previousEnd)
            issues.Add(LineIssue.OverlapsPrevious);

        var kind = SubscriptionDates.KindFor(line.PreviousEndDate, line.StartDate, _rules.GraceDays);

        return new LineQuote
        {
            Line            = line,
            Kind            = kind,
            EndDate         = SubscriptionDates.EndDate(line.StartDate, line.Plan.DurationMonths),
            FamilyEligible  = familyEligible,
            DiscountAmount  = discountAmount,
            BusAmount       = busAmount,
            RegistrationFee = RegistrationFeeFor(kind),
            DiscountLimit   = limit,
            Issues          = issues
        };
    }

    /// <summary>The most the seller may take off <paramref name="planPrice"/>: their limit percent of it. <c>null</c> means no limit.</summary>
    public decimal? DiscountLimitFor(decimal planPrice)
        => DiscountCapPercent is { } cap ? Percentage(planPrice, cap) : null;

    /// <summary>Whether the seller may give <paramref name="value"/> on a plan of <paramref name="planPrice"/> (the manager limit, §3).</summary>
    public bool IsWithinLimit(DiscountInput value, decimal planPrice)
        => WithinLimit(value, DiscountAmount(planPrice, value), DiscountLimitFor(planPrice));

    /// <summary>Per student, on the first subscription; on a rejoin only when the center charges it again; never on a renewal (decision 5).</summary>
    public decimal RegistrationFeeFor(EnrollmentKindEnum kind)
    {
        var charged = kind switch
        {
            EnrollmentKindEnum.New      => true,
            EnrollmentKindEnum.Rejoin   => _rules.ChargeRegistrationFeeOnRejoin,
            EnrollmentKindEnum.Renewal  => false,
            _                           => false
        };

        return charged ? _rules.RegistrationFee : 0m;
    }

    /// <summary>
    /// A percent is rounded to the nearest fils. Either way the plan line never goes below zero, so a fixed amount
    /// above a (new) plan price is capped at it.
    /// </summary>
    public static decimal DiscountAmount(decimal price, DiscountInput discount)
    {
        var amount = discount.Type == DiscountTypeEnum.Percentage
            ? Percentage(price, discount.Value)
            : discount.Value;

        return Math.Min(Math.Max(amount, 0m), price);
    }

    private static bool IsValidValue(DiscountInput discount)
        => discount.Type == DiscountTypeEnum.Percentage
            ? discount.Value is >= 1 and <= 100
            : discount.Value > 0;

    /// <summary>
    /// A percent is checked as a percent. A fixed amount is checked against <paramref name="limit"/>, the limit percent
    /// of the plan price, so "Up to 10% (4.500 JOD)" allows exactly 4.500.
    /// </summary>
    private bool WithinLimit(DiscountInput discount, decimal amount, decimal? limit)
    {
        if (DiscountCapPercent is not { } cap || limit is null)
            return true;

        return discount.Type == DiscountTypeEnum.Percentage
            ? discount.Value <= cap
            : amount <= limit;
    }
}
