namespace Dojo.Application.Dtos.Invoices;

public sealed class InvoiceDto
{
    public Guid   Id       { get; init; }
    public string Number   { get; init; } = string.Empty;
    public Guid   BranchId { get; init; }
    public Guid   FamilyId { get; init; }
    public string Currency { get; init; } = "JOD";

    public string  BillToFamilyName   { get; init; } = string.Empty;
    public string? BillToGuardianName { get; init; }
    public string? BillToPhone        { get; init; }

    public DateOnly IssueDate { get; init; }
    public DateOnly DueDate   { get; init; }

    /// <summary>Checkout, or Bus (a small invoice raised by Add bus).</summary>
    public string Kind { get; init; } = string.Empty;

    public decimal Total      { get; init; }
    public decimal AmountPaid { get; init; }
    public decimal Balance    { get; init; }

    /// <summary>Unpaid, PartiallyPaid, Paid or Void: derived from the amounts, never chosen.</summary>
    public string PaymentStatus { get; init; } = string.Empty;

    /// <summary>Issued or Void.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>A badge, not a fourth status: not paid in full and past the due date.</summary>
    public bool IsOverdue { get; init; }

    public DateTimeOffset? VoidedOn     { get; init; }
    public string?         VoidedBy     { get; init; }
    public string?         VoidReason   { get; init; }
    public string?         VoidNote     { get; init; }

    public string? LastReceiptNumber { get; init; }

    public List<InvoiceLineDto>       Lines       { get; init; } = [];
    public List<PaymentDto>           Payments    { get; init; } = [];
    public List<InvoiceEnrollmentDto> Enrollments { get; init; } = [];

    public DateTimeOffset CreatedOn { get; init; }
    public string         CreatedBy { get; init; } = string.Empty;
}

public sealed class InvoiceLineDto
{
    public string  Type         { get; init; } = string.Empty;
    public string  Description  { get; init; } = string.Empty;
    public Guid?   StudentId    { get; init; }
    public Guid?   EnrollmentId { get; init; }

    /// <summary>Discounts are negative.</summary>
    public decimal Amount       { get; init; }
}

public sealed class InvoiceEnrollmentDto
{
    public Guid     Id          { get; init; }
    public Guid     StudentId   { get; init; }
    public string   PlanName    { get; init; } = string.Empty;
    public DateOnly StartDate   { get; init; }
    public DateOnly EndDate     { get; init; }
    public string   Kind        { get; init; } = string.Empty;
    public decimal  Total       { get; init; }
    public bool     IsCancelled { get; init; }
}

public sealed class PaymentDto
{
    public Guid    Id            { get; init; }
    public string  ReceiptNumber { get; init; } = string.Empty;
    public Guid    InvoiceId     { get; init; }
    public string? InvoiceNumber { get; init; }
    public Guid    FamilyId      { get; init; }
    public Guid    BranchId      { get; init; }
    public string  Currency      { get; init; } = "JOD";

    public decimal  Amount { get; init; }

    /// <summary>Cash, Visa (shown as "Visa / card"), Cliq, BankTransfer or Other.</summary>
    public string   Method { get; init; } = string.Empty;
    public string?  Reference { get; init; }
    public string?  Note      { get; init; }
    public DateOnly PaidOn    { get; init; }

    public string  ReceivedBy { get; init; } = string.Empty;

    /// <summary>Valid or Void.</summary>
    public string  Status { get; init; } = string.Empty;

    public DateTimeOffset? VoidedOn   { get; init; }
    public string?         VoidedBy   { get; init; }
    public string?         VoidReason { get; init; }
    public string?         VoidNote   { get; init; }

    public DateTimeOffset CreatedOn { get; init; }
}
