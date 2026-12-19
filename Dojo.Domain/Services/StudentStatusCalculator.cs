namespace Dojo.Domain.Services;

/// <summary>The badge shown for a student's subscription (docs/students-and-billing.md §6): calculated, never stored.</summary>
public enum StudentBadge
{
    Active,
    EndsSoon,
    Expired,
    Frozen,
    NoSubscription,
    Left
}

public static class StudentStatusCalculator
{
    /// <summary>Months of nothing after which a student is treated as having left ("Stopped training").</summary>
    public const int AutoLeaveMonths = 6;

    /// <summary>
    /// Left (marked, or nothing for 6 months: the last membership end, or the registration day with no subscription)
    /// → Frozen (checked before the 6-month rule: a frozen student never leaves on their own) → No subscription →
    /// Active / Ends soon (within <paramref name="renewalReminderDays"/>) → Expired.
    /// </summary>
    public static StudentBadge Compute(
        DateOnly? membershipEndDate,
        DateOnly? joinedOn,
        DateOnly? leftOn,
        bool isFrozen,
        DateOnly today,
        int renewalReminderDays = 7)
    {
        if (leftOn is not null)
            return StudentBadge.Left;

        if (isFrozen)
            return StudentBadge.Frozen;

        var reference = membershipEndDate ?? joinedOn;
        if (reference is { } r && r.AddMonths(AutoLeaveMonths) < today)
            return StudentBadge.Left;

        if (membershipEndDate is not { } end)
            return StudentBadge.NoSubscription;

        if (end < today)
            return StudentBadge.Expired;

        return SubscriptionDates.DaysBetween(today, end) <= renewalReminderDays
            ? StudentBadge.EndsSoon
            : StudentBadge.Active;
    }

    /// <summary>The number as shown under the name: <c>S-00124</c>.</summary>
    public static string? FormatNumber(int? studentNumber)
        => studentNumber is { } n ? $"S-{n:00000}" : null;
}
