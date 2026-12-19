using Dojo.Domain.Enums;

namespace Dojo.Domain.Services;

/// <summary>
/// Date rules for subscriptions (docs/students-and-billing.md §7 and §8). Pure: no clock, no storage.
/// </summary>
public static class SubscriptionDates
{
    /// <summary>
    /// The last day of a subscription of <paramref name="months"/> starting on <paramref name="start"/>, both days
    /// included: the day before the same day of the month, <paramref name="months"/> later. When that day does not
    /// exist the period ends on the target month's last day, so 31 Jan + 1 month ends on 28 Feb and the next period
    /// starts on 1 Mar.
    /// </summary>
    public static DateOnly EndDate(DateOnly start, int months)
    {
        var sameDay = start.AddMonths(months);

        // AddMonths clamped to the month's last day: that day is the end.
        if (sameDay.Day < start.Day)
            return sameDay;

        return sameDay.AddDays(-1);
    }

    /// <summary>
    /// What a subscription starting on <paramref name="start"/> is, from the end of the student's latest one:
    /// nothing before is new; starting the day after the old end, or at most <paramref name="graceDays"/> after it,
    /// is a renewal; later is a rejoin.
    /// </summary>
    public static EnrollmentKindEnum KindFor(DateOnly? previousEnd, DateOnly start, int graceDays)
    {
        if (previousEnd is null)
            return EnrollmentKindEnum.New;

        var gap = start.DayNumber - previousEnd.Value.DayNumber;
        return gap <= Math.Max(1, graceDays) ? EnrollmentKindEnum.Renewal : EnrollmentKindEnum.Rejoin;
    }

    /// <summary>Days from <paramref name="from"/> to <paramref name="to"/> (negative when <paramref name="to"/> is earlier).</summary>
    public static int DaysBetween(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber;
}
