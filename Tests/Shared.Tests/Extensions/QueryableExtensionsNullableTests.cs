using Shared.Domain.Pagination;
using Shared.Domain.Primitives;
using Shared.Infrastructure.Extensions;

namespace Shared.Tests.Extensions;

/// <summary>
/// Filtering a nullable column (Guid?, int?, DateTime?) used to throw "The binary operator Equal is not defined for
/// Nullable&lt;Guid&gt; and Guid" and surface as a 500 (e.g. students filtered by FamilyId or SubscriptionPlanId).
/// </summary>
public class QueryableExtensionsNullableTests
{
    private sealed class Row
    {
        [Searchable] public Guid? OwnerId { get; set; }
        [Searchable] public int? Count { get; set; }
        [Searchable] public DateTime? At { get; set; }
    }

    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();

    private static IQueryable<Row> Rows() => new List<Row>
    {
        new() { OwnerId = A, Count = 1, At = new DateTime(2026, 1, 1) },
        new() { OwnerId = B, Count = 5, At = new DateTime(2026, 6, 1) },
        new() { OwnerId = null, Count = null, At = null },
    }.AsQueryable();

    private static FilterCriteria Filter(string column, FilterOperator op, string value) =>
        new() { Column = column, Operator = op, Value = value };

    [Fact]
    public void Equals_OnNullableGuid_MatchesOnlyThatValue()
    {
        var rows = Rows().ApplyFilter(Filter("OwnerId", FilterOperator.Equals, A.ToString())).ToList();

        Assert.Single(rows);
        Assert.Equal(A, rows[0].OwnerId);
    }

    [Fact]
    public void NotEquals_OnNullableGuid_DoesNotThrow()
    {
        var rows = Rows().ApplyFilter(Filter("OwnerId", FilterOperator.NotEquals, A.ToString())).ToList();

        Assert.DoesNotContain(rows, r => r.OwnerId == A);
    }

    [Fact]
    public void GreaterThan_OnNullableInt_Works()
    {
        var rows = Rows().ApplyFilter(Filter("Count", FilterOperator.GreaterThan, "2")).ToList();

        Assert.Single(rows);
        Assert.Equal(5, rows[0].Count);
    }

    [Fact]
    public void LessThanOrEqual_OnNullableDateTime_Works()
    {
        var rows = Rows().ApplyFilter(Filter("At", FilterOperator.LessThanOrEqual, "2026-03-01")).ToList();

        Assert.Single(rows);
        Assert.Equal(new DateTime(2026, 1, 1), rows[0].At);
    }
}

/// <summary>Date, time, bool and misuse cases of the dynamic filter: honoured when valid, skipped (never a 500) when not.</summary>
public class QueryableExtensionsTypedFilterTests
{
    private sealed class Item
    {
        [Searchable] public string Name { get; set; } = string.Empty;
        [Searchable] public DateOnly Day { get; set; }
        [Searchable] public TimeOnly At { get; set; }
        [Searchable] public DateTimeOffset Stamp { get; set; }
        [Searchable] public bool Flag { get; set; }
        [Searchable] public decimal Amount { get; set; }
        [Searchable] public Kind Type { get; set; }
    }

    private enum Kind { One = 1, Two = 2 }

    private static IQueryable<Item> Items() => new List<Item>
    {
        new() { Name = "a", Day = new DateOnly(2026, 1, 10), At = new TimeOnly(9, 0),  Stamp = new DateTimeOffset(2026, 1, 10, 9, 0, 0, TimeSpan.Zero),  Flag = true,  Amount = 10m },
        new() { Name = "b", Day = new DateOnly(2026, 6, 10), At = new TimeOnly(17, 0), Stamp = new DateTimeOffset(2026, 6, 10, 17, 0, 0, TimeSpan.Zero), Flag = false, Amount = 99m },
    }.AsQueryable();

    private static FilterCriteria F(string column, FilterOperator op, string value) => new() { Column = column, Operator = op, Value = value };

    [Fact]
    public void DateOnly_Equals_IsHonoured()
        => Assert.Equal("a", Assert.Single(Items().ApplyFilter(F("Day", FilterOperator.Equals, "2026-01-10")).ToList()).Name);

    [Fact]
    public void DateOnly_GreaterThan_IsHonoured()
        => Assert.Equal("b", Assert.Single(Items().ApplyFilter(F("Day", FilterOperator.GreaterThan, "2026-03-01")).ToList()).Name);

    [Fact]
    public void TimeOnly_GreaterThanOrEqual_IsHonoured()
        => Assert.Equal("b", Assert.Single(Items().ApplyFilter(F("At", FilterOperator.GreaterThanOrEqual, "12:00:00")).ToList()).Name);

    [Fact]
    public void DateTimeOffset_LessThan_IsHonoured()
        => Assert.Equal("a", Assert.Single(Items().ApplyFilter(F("Stamp", FilterOperator.LessThan, "2026-03-01")).ToList()).Name);

    [Fact]
    public void Bool_Equals_IsHonoured()
        => Assert.Equal("b", Assert.Single(Items().ApplyFilter(F("Flag", FilterOperator.Equals, "false")).ToList()).Name);

    [Theory]
    [InlineData("Name", FilterOperator.GreaterThan, "a")]       // relational operator on a string
    [InlineData("Amount", FilterOperator.Contains, "9")]        // string method on a decimal
    [InlineData("Flag", FilterOperator.LessThan, "true")]       // ordering a bool
    [InlineData("Day", FilterOperator.StartsWith, "2026")]      // string method on a date
    [InlineData("Day", FilterOperator.Equals, "not-a-date")]    // unparseable value
    [InlineData("Type", FilterOperator.GreaterThan, "One")]    // ordering an enum
    [InlineData("Name", FilterOperator.Equals, "a\0b")]         // NUL cannot be queried in PostgreSQL
    public void MisusedFilter_IsSkippedInsteadOfThrowing(string column, FilterOperator op, string value)
        => Assert.Equal(2, Items().ApplyFilter(F(column, op, value)).ToList().Count);
}
