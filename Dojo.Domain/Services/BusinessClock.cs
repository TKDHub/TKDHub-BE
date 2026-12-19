namespace Dojo.Domain.Services;

/// <summary>
/// "Today" for business dates (docs/students-and-billing.md §12): dates without a time are <c>YYYY-MM-DD</c> in the
/// center's local time. Every center is in Jordan for now, which is UTC+3 all year (no daylight saving since 2022), so a
/// fixed offset is exact. A per-center time zone setting can replace this later.
/// </summary>
public static class BusinessClock
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(3);

    public static DateOnly Today(DateTimeOffset utcNow)
        => DateOnly.FromDateTime(utcNow.ToOffset(Offset).DateTime);

    public static DateOnly Today(TimeProvider time) => Today(time.GetUtcNow());
}
