using Dojo.Domain.Enums;

namespace Dojo.Application.Models.Finance;

/// <summary>Record a payment against one invoice (docs §10, Payments).</summary>
public sealed record RecordPaymentModel
{
    /// <summary>A GUID the app creates once per save. Sending it again creates nothing and returns the first result.</summary>
    public Guid? RequestId { get; init; }

    public Guid? InvoiceId { get; set; }

    /// <summary>More than 0 and at most the invoice's balance. Partial payments over time are the installments.</summary>
    public decimal Amount { get; init; }

    public PaymentMethodEnum Method { get; init; }

    /// <summary>The day the money was received: from the invoice date to today, at most 30 days back. Defaults to today.</summary>
    public DateOnly? PaidOn { get; init; }

    public string? Reference { get; init; }
    public string? Note      { get; init; }

    /// <summary>A new "balance due by" day, only while something is left. Never before the invoice date.</summary>
    public DateOnly? DueDate { get; init; }

    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}

/// <summary>
/// "Pay family balance": one amount split across the family's open invoices, oldest due date first, one receipt per
/// invoice, up to 6 invoices at a time.
/// </summary>
public sealed record PayFamilyBalanceModel
{
    /// <summary>A GUID the app creates once per save. Sending it again creates nothing and returns the first result.</summary>
    public Guid? RequestId { get; init; }

    public Guid FamilyId { get; init; }
    public decimal Amount { get; init; }
    public PaymentMethodEnum Method { get; init; }
    public DateOnly? PaidOn { get; init; }
    public string?   Reference { get; init; }
    public string?   Note      { get; init; }

    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}

/// <summary>A void: a reason from the fixed list for the thing being voided, and an optional short note.</summary>
public sealed record VoidModel
{
    public Guid?   Id     { get; set; }
    public string  Reason { get; init; } = string.Empty;
    public string? Note   { get; init; }

    public string? VoidedByEmail { get; set; }
    public string? VoidedByName  { get; set; }
}

/// <summary>An expense (docs §10, Expenses): money paid out, entered by hand.</summary>
public sealed record ExpenseModel
{
    /// <summary>A GUID the app creates once per save. Sending it again creates nothing and returns the first result.</summary>
    public Guid? RequestId { get; init; }

    /// <summary>The day it was paid: today or up to 90 days back. Defaults to today.</summary>
    public DateOnly? Date { get; init; }

    public ExpenseCategoryEnum Category { get; init; }

    /// <summary>More than 0 and at most 99,999.999.</summary>
    public decimal Amount { get; init; }

    public PaymentMethodEnum Method { get; init; }

    public string? PaidTo   { get; init; }

    /// <summary>Optional; required for the Other category.</summary>
    public string? Note     { get; init; }

    /// <summary>The photo of the bill, when there is one.</summary>
    public string? PhotoUrl { get; init; }

    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}
