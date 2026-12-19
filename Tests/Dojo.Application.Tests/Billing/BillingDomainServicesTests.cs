using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Services;
using Dojo.Domain.Services.Checkout;

namespace Dojo.Application.Tests.Billing;

public class SubscriptionDatesTests
{
    [Theory]
    [InlineData("2026-01-15", 1, "2026-02-14")]
    [InlineData("2026-01-01", 1, "2026-01-31")]
    [InlineData("2026-01-31", 1, "2026-02-28")]   // the day does not exist: the month's last day
    [InlineData("2026-03-10", 3, "2026-06-09")]
    [InlineData("2026-02-01", 12, "2027-01-31")]
    public void EndDate_IsTheDayBeforeTheSameDayNextPeriod(string start, int months, string expected)
        => Assert.Equal(DateOnly.Parse(expected), SubscriptionDates.EndDate(DateOnly.Parse(start), months));

    [Fact]
    public void KindFor_WithNothingBefore_IsNew()
        => Assert.Equal(EnrollmentKindEnum.New, SubscriptionDates.KindFor(null, new DateOnly(2026, 1, 1), 7));

    [Theory]
    [InlineData("2026-01-31", "2026-02-01", EnrollmentKindEnum.Renewal)]  // the day after
    [InlineData("2026-01-31", "2026-02-07", EnrollmentKindEnum.Renewal)]  // within grace (7 days)
    [InlineData("2026-01-31", "2026-02-08", EnrollmentKindEnum.Rejoin)]   // after grace
    public void KindFor_FollowsTheGraceDays(string previousEnd, string start, EnrollmentKindEnum expected)
        => Assert.Equal(expected, SubscriptionDates.KindFor(DateOnly.Parse(previousEnd), DateOnly.Parse(start), 7));
}

public class PhoneNumbersTests
{
    [Theory]
    [InlineData("0790000000", "0790000000")]
    [InlineData("+962 79 000 0000", "0790000000")]
    [InlineData("00962790000000", "0790000000")]
    [InlineData("(079) 000-0000", "0790000000")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Normalize_KeepsDigitsInTheLocalForm(string? input, string expected)
        => Assert.Equal(expected, PhoneNumbers.Normalize(input));

    [Theory]
    [InlineData("0790000000", true)]
    [InlineData("123456", false)]
    [InlineData("1234567890123456", false)]
    [InlineData("abc", false)]
    public void IsValid_NeedsSevenToFifteenDigits(string input, bool expected)
        => Assert.Equal(expected, PhoneNumbers.IsValid(input));
}

public class StudentStatusCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    [Fact]
    public void Left_WinsOverEverything()
        => Assert.Equal(StudentBadge.Left, StudentStatusCalculator.Compute(Today.AddDays(30), null, Today.AddDays(-1), true, Today));

    [Fact]
    public void Frozen_IsCheckedBeforeTheSixMonthRule()
        => Assert.Equal(StudentBadge.Frozen, StudentStatusCalculator.Compute(Today.AddMonths(-9), null, null, true, Today));

    [Fact]
    public void NothingForSixMonths_IsLeft()
        => Assert.Equal(StudentBadge.Left, StudentStatusCalculator.Compute(Today.AddMonths(-7), null, null, false, Today));

    [Fact]
    public void NoSubscription_WhenRegisteredRecently()
        => Assert.Equal(StudentBadge.NoSubscription, StudentStatusCalculator.Compute(null, Today.AddDays(-2), null, false, Today));

    [Fact]
    public void Expired_WhenTheEndDateHasPassed()
        => Assert.Equal(StudentBadge.Expired, StudentStatusCalculator.Compute(Today.AddDays(-1), null, null, false, Today));

    [Fact]
    public void EndsSoon_WithinTheReminderDays()
        => Assert.Equal(StudentBadge.EndsSoon, StudentStatusCalculator.Compute(Today.AddDays(7), null, null, false, Today, 7));

    [Fact]
    public void Active_BeyondTheReminderDays()
        => Assert.Equal(StudentBadge.Active, StudentStatusCalculator.Compute(Today.AddDays(8), null, null, false, Today, 7));

    [Theory]
    [InlineData(124, "S-00124")]
    [InlineData(1, "S-00001")]
    public void FormatNumber_PadsToFiveDigits(int number, string expected)
        => Assert.Equal(expected, StudentStatusCalculator.FormatNumber(number));

    [Fact]
    public void FormatNumber_IsNullWithoutANumber()
        => Assert.Null(StudentStatusCalculator.FormatNumber(null));
}

public class BusinessClockTests
{
    [Fact]
    public void Today_IsJordanTime_UtcPlusThree()
    {
        // 21:30 UTC on 14 June is already 00:30 on 15 June in Jordan.
        var utc = new DateTimeOffset(2026, 6, 14, 21, 30, 0, TimeSpan.Zero);
        Assert.Equal(new DateOnly(2026, 6, 15), BusinessClock.Today(utc));
    }

    [Fact]
    public void Today_BeforeMidnightJordan_IsStillTheSameDay()
    {
        var utc = new DateTimeOffset(2026, 6, 14, 20, 59, 0, TimeSpan.Zero);
        Assert.Equal(new DateOnly(2026, 6, 14), BusinessClock.Today(utc));
    }
}

public class InvoiceTests
{
    [Theory]
    [InlineData(100, 0, InvoicePaymentStatusEnum.Unpaid)]
    [InlineData(100, 40, InvoicePaymentStatusEnum.PartiallyPaid)]
    [InlineData(100, 100, InvoicePaymentStatusEnum.Paid)]
    [InlineData(0, 0, InvoicePaymentStatusEnum.Paid)]
    public void StatusFor_FollowsTheAmounts(double total, double paid, InvoicePaymentStatusEnum expected)
        => Assert.Equal(expected, Invoice.StatusFor((decimal)total, (decimal)paid));

    [Fact]
    public void ApplyPaid_UpdatesBalanceAndStatus()
    {
        var invoice = new Invoice { Total = 120m, CreatedOn = DateTimeOffset.UtcNow };

        invoice.ApplyPaid(50m);

        Assert.Equal(70m, invoice.Balance);
        Assert.Equal(InvoicePaymentStatusEnum.PartiallyPaid, invoice.PaymentStatus);

        invoice.ApplyPaid(120m);

        Assert.Equal(0m, invoice.Balance);
        Assert.Equal(InvoicePaymentStatusEnum.Paid, invoice.PaymentStatus);
    }

    [Fact]
    public void IsOverdue_OnlyWhenUnpaidAndPastDue()
    {
        var invoice = new Invoice { Total = 100m, DueDate = new DateOnly(2026, 6, 1), Status = InvoiceStatusEnum.Issued, CreatedOn = DateTimeOffset.UtcNow };
        invoice.ApplyPaid(0m);

        Assert.True(invoice.IsOverdue(new DateOnly(2026, 6, 2)));
        Assert.False(invoice.IsOverdue(new DateOnly(2026, 6, 1)));

        invoice.ApplyPaid(100m);
        Assert.False(invoice.IsOverdue(new DateOnly(2026, 6, 2)));

        invoice.ApplyPaid(0m);
        invoice.Status = InvoiceStatusEnum.Void;
        Assert.False(invoice.IsOverdue(new DateOnly(2026, 6, 2)));
    }
}

public class PriceCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    private static BillingRules Rules(decimal registrationFee = 10m, bool onRejoin = false, DiscountInput? family = null) => new()
    {
        GraceDays                     = 7,
        RegistrationFee               = registrationFee,
        ChargeRegistrationFeeOnRejoin = onRejoin,
        InvoiceDueDays                = 7,
        ManagerDiscountCapPercent     = 10,
        FamilyDiscount                = family
    };

    private static readonly DiscountInput FamilyFivePercent =
        new(Guid.NewGuid(), "Family", DiscountTypeEnum.Percentage, 5m, IsFamily: true);

    private static PlanTerms Plan(decimal price = 100m, int months = 1, bool active = true)
        => new(Guid.NewGuid(), "Monthly", months, 3, price, active);

    private static CheckoutLineInput Line(
        PlanTerms? plan = null, DateOnly? start = null, DateOnly? previousEnd = null,
        DiscountInput? discount = null, decimal? bus = null, Guid? studentId = null)
        => new(studentId ?? Guid.NewGuid(), plan ?? Plan(), start ?? Today, previousEnd, discount, bus);

    [Fact]
    public void Percentage_RoundsHalfUpToTheFils()
        => Assert.Equal(2.263m, PriceCalculator.Percentage(45.255m, 5m));

    [Fact]
    public void FirstSubscription_IsNew_AndChargesTheRegistrationFee()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);

        var quote = calculator.QuoteLine(Line());

        Assert.Equal(EnrollmentKindEnum.New, quote.Kind);
        Assert.Equal(10m, quote.RegistrationFee);
        Assert.Equal(110m, quote.Total);
        Assert.True(quote.IsValid);
    }

    [Fact]
    public void Renewal_HasNoRegistrationFee()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);

        var quote = calculator.QuoteLine(Line(start: Today, previousEnd: Today.AddDays(-1)));

        Assert.Equal(EnrollmentKindEnum.Renewal, quote.Kind);
        Assert.Equal(0m, quote.RegistrationFee);
        Assert.Equal(100m, quote.Total);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 10)]
    public void Rejoin_ChargesTheFee_OnlyWhenTheCenterAsks(bool charge, int expectedFee)
    {
        var calculator = PriceCalculator.ForSeller(Rules(onRejoin: charge), isOwner: true);

        var quote = calculator.QuoteLine(Line(start: Today, previousEnd: Today.AddDays(-20)));

        Assert.Equal(EnrollmentKindEnum.Rejoin, quote.Kind);
        Assert.Equal(expectedFee, quote.RegistrationFee);
    }

    [Fact]
    public void BusFee_IsMonthlyTimesThePlanMonths()
    {
        var calculator = PriceCalculator.ForSeller(Rules(registrationFee: 0m), isOwner: true);

        var quote = calculator.QuoteLine(Line(plan: Plan(price: 270m, months: 3), bus: 15m));

        Assert.Equal(45m, quote.BusAmount);
        Assert.Equal(3, quote.BusMonths);
        Assert.Equal(315m, quote.Total);
    }

    [Fact]
    public void BusFee_Zero_IsAnIssue()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);

        var quote = calculator.QuoteLine(Line(bus: 0m));

        Assert.Contains(LineIssue.BusFeeMissing, quote.Issues);
        Assert.False(quote.IsValid);
    }

    [Fact]
    public void PercentageDiscount_ReducesThePlanFee()
    {
        var calculator = PriceCalculator.ForSeller(Rules(registrationFee: 0m), isOwner: true);
        var discount = new DiscountInput(Guid.NewGuid(), "Promotion", DiscountTypeEnum.Percentage, 20m);

        var quote = calculator.QuoteLine(Line(discount: discount));

        Assert.Equal(20m, quote.DiscountAmount);
        Assert.Equal(80m, quote.PlanFee);
        Assert.Equal(80m, quote.Total);
    }

    [Fact]
    public void FixedDiscount_NeverTakesThePlanBelowZero()
    {
        var calculator = PriceCalculator.ForSeller(Rules(registrationFee: 0m), isOwner: true);
        var discount = new DiscountInput(Guid.NewGuid(), "Gift", DiscountTypeEnum.Value, 500m);

        var quote = calculator.QuoteLine(Line(discount: discount));

        Assert.Equal(100m, quote.DiscountAmount);
        Assert.Equal(0m, quote.PlanFee);
    }

    [Fact]
    public void Manager_CannotDiscountMoreThanTheCap()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: false);
        var discount = new DiscountInput(Guid.NewGuid(), "Promotion", DiscountTypeEnum.Percentage, 15m);

        var quote = calculator.QuoteLine(Line(discount: discount));

        Assert.Equal(10m, quote.DiscountLimit);
        Assert.Contains(LineIssue.DiscountOverLimit, quote.Issues);
    }

    [Fact]
    public void Manager_MayDiscountUpToTheCap()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: false);
        var discount = new DiscountInput(Guid.NewGuid(), "Promotion", DiscountTypeEnum.Percentage, 10m);

        Assert.DoesNotContain(LineIssue.DiscountOverLimit, calculator.QuoteLine(Line(discount: discount)).Issues);
    }

    [Fact]
    public void Owner_HasNoLimit()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);
        var discount = new DiscountInput(Guid.NewGuid(), "Promotion", DiscountTypeEnum.Percentage, 50m);

        var quote = calculator.QuoteLine(Line(discount: discount));

        Assert.Null(quote.DiscountLimit);
        Assert.True(quote.IsValid);
    }

    [Fact]
    public void Discount_WhoseReasonNeedsANote_IsInvalidWithoutOne()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);
        var discount = new DiscountInput(Guid.NewGuid(), "Other", DiscountTypeEnum.Percentage, 5m, NoteRequired: true);

        Assert.Contains(LineIssue.DiscountNoteMissing, calculator.QuoteLine(Line(discount: discount)).Issues);
        Assert.DoesNotContain(
            LineIssue.DiscountNoteMissing,
            calculator.QuoteLine(Line(discount: discount with { Note = "agreed with the owner" })).Issues);
    }

    [Fact]
    public void PercentageValue_OutsideOneToHundred_IsInvalid()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);
        var discount = new DiscountInput(Guid.NewGuid(), "Promotion", DiscountTypeEnum.Percentage, 0.5m);

        Assert.Contains(LineIssue.DiscountInvalid, calculator.QuoteLine(Line(discount: discount)).Issues);
    }

    [Fact]
    public void ArchivedPlan_BlocksTheLine()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);

        Assert.Contains(LineIssue.PlanArchived, calculator.QuoteLine(Line(plan: Plan(active: false))).Issues);
    }

    [Fact]
    public void StartingOnOrBeforeThePreviousEnd_Overlaps()
    {
        var calculator = PriceCalculator.ForSeller(Rules(), isOwner: true);

        var quote = calculator.QuoteLine(Line(start: Today, previousEnd: Today));

        Assert.Contains(LineIssue.OverlapsPrevious, quote.Issues);
    }

    // ── Start dates ────────────────────────────────────────────────────────────────────────────────
    [Fact]
    public void SuggestedStart_FirstSubscription_IsToday()
        => Assert.Equal(Today, PriceCalculator.ForSeller(Rules(), true).SuggestedStartDate(null, Today));

    [Fact]
    public void SuggestedStart_StillRunning_ContinuesTheDayAfterTheEnd()
        => Assert.Equal(Today.AddDays(11), PriceCalculator.ForSeller(Rules(), true).SuggestedStartDate(Today.AddDays(10), Today));

    [Fact]
    public void SuggestedStart_EndedWithinGrace_ContinuesTheDayAfterTheEnd()
        => Assert.Equal(Today.AddDays(-4), PriceCalculator.ForSeller(Rules(), true).SuggestedStartDate(Today.AddDays(-5), Today));

    [Fact]
    public void SuggestedStart_EndedLongAgo_StartsToday()
        => Assert.Equal(Today, PriceCalculator.ForSeller(Rules(), true).SuggestedStartDate(Today.AddDays(-20), Today));

    [Fact]
    public void StartDateRange_IsThirtyDaysBackToSixtyAhead()
    {
        var (first, last) = PriceCalculator.ForSeller(Rules(), true).StartDateRange(null, Today);

        Assert.Equal(Today.AddDays(-30), first);
        Assert.Equal(Today.AddDays(60), last);
    }

    [Fact]
    public void StartDateRange_NeverReachesTheDayOfThePreviousEnd()
    {
        var (first, _) = PriceCalculator.ForSeller(Rules(), true).StartDateRange(Today.AddDays(-3), Today);

        Assert.Equal(Today.AddDays(-2), first);
    }

    // ── Family discount ────────────────────────────────────────────────────────────────────────────
    [Fact]
    public void FamilyDiscount_TwoChildrenInTheSameCheckout_BothEligible()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);
        var branch = Guid.NewGuid();
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();

        var eligible = calculator.FamilyEligibleIds(branch, [a, b], [], Today);

        Assert.Contains(a, eligible);
        Assert.Contains(b, eligible);
    }

    [Fact]
    public void FamilyDiscount_OnlyChild_NotEligible()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);

        Assert.Empty(calculator.FamilyEligibleIds(Guid.NewGuid(), [Guid.NewGuid()], [], Today));
    }

    [Fact]
    public void FamilyDiscount_SiblingWithARunningSubscription_MakesTheOtherEligible()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);
        var branch = Guid.NewGuid();
        var buying = Guid.NewGuid();
        var sibling = new SiblingSnapshot(Guid.NewGuid(), branch, null, false, Today.AddDays(10));

        Assert.Contains(buying, calculator.FamilyEligibleIds(branch, [buying], [sibling], Today));
    }

    [Fact]
    public void FamilyDiscount_SiblingAtAnotherBranch_DoesNotCount()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);
        var buying = Guid.NewGuid();
        var sibling = new SiblingSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, false, Today.AddDays(10));

        Assert.Empty(calculator.FamilyEligibleIds(Guid.NewGuid(), [buying], [sibling], Today));
    }

    [Fact]
    public void FamilyDiscount_SiblingWhoLeft_DoesNotCount_EvenWithDaysLeft()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);
        var branch = Guid.NewGuid();
        var sibling = new SiblingSnapshot(Guid.NewGuid(), branch, Today.AddDays(-1), false, Today.AddDays(20));

        Assert.False(calculator.CountsForFamily(sibling, Today));
    }

    [Fact]
    public void FamilyDiscount_FrozenSibling_Counts()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);
        var sibling = new SiblingSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, true, Today.AddMonths(-3));

        Assert.True(calculator.CountsForFamily(sibling, Today));
    }

    [Fact]
    public void FamilyDiscount_SiblingExpiredWithinGrace_Counts_ButNotAfter()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);

        Assert.True(calculator.CountsForFamily(new SiblingSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, false, Today.AddDays(-7)), Today));
        Assert.False(calculator.CountsForFamily(new SiblingSnapshot(Guid.NewGuid(), Guid.NewGuid(), null, false, Today.AddDays(-8)), Today));
    }

    [Fact]
    public void WithFamilyDiscounts_FillsOnlyEligibleLinesWithoutADiscount()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);
        var eligibleLine = Line();
        var manualDiscount = new DiscountInput(Guid.NewGuid(), "Promotion", DiscountTypeEnum.Percentage, 8m);
        var withManual = Line(discount: manualDiscount);
        var notEligible = Line();

        var result = calculator.WithFamilyDiscounts(
            [eligibleLine, withManual, notEligible],
            new HashSet<Guid> { eligibleLine.StudentId, withManual.StudentId });

        Assert.Equal(FamilyFivePercent, result[0].Discount);
        Assert.Equal(manualDiscount, result[1].Discount);
        Assert.Null(result[2].Discount);
    }

    [Fact]
    public void FamilyDiscount_OnAnIneligibleStudent_BlocksTheLine()
    {
        var calculator = PriceCalculator.ForSeller(Rules(family: FamilyFivePercent), isOwner: true);

        var quote = calculator.QuoteLine(Line(discount: FamilyFivePercent), familyEligible: false);

        Assert.Contains(LineIssue.FamilyDiscountNotEligible, quote.Issues);
    }

    [Fact]
    public void Quote_AddsUpEveryLine()
    {
        var calculator = PriceCalculator.ForSeller(Rules(registrationFee: 0m), isOwner: true);

        var quote = calculator.Quote([Line(plan: Plan(100m)), Line(plan: Plan(80m))]);

        Assert.Equal(180m, quote.Total);
        Assert.True(quote.IsValid);
    }

    [Fact]
    public void Quote_WithNoLines_IsNotValid()
        => Assert.False(PriceCalculator.ForSeller(Rules(), true).Quote([]).IsValid);
}
