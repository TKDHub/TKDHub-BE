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
