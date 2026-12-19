using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// A gapless sequence. <c>Key</c> is <c>students</c> for student numbers, or <c>billing-{series}-{year}</c> for a
/// series of invoices and receipts. The counter belongs to the series, not to the branch, so a number can never repeat
/// even if a branch changes its prefix and another takes the old one (docs/data-model.md, "Numbers").
/// </summary>
/// <remarks>
/// Taken only inside the transaction that uses the number, and protected by a concurrency token: when two requests
/// take the same counter at once one fails and must retry, so numbers never repeat or skip.
/// </remarks>
public sealed class DocumentCounter : AuditableEntity<Guid>
{
    public const string StudentsKey = "students";

    public string Key         { get; set; } = string.Empty;
    public int    Next        { get; set; } = 1;
    public int    InvoiceNext { get; set; } = 1;
    public int    ReceiptNext { get; set; } = 1;

    public static string BillingKey(string series, int year) => $"billing-{series}-{year}";
}
