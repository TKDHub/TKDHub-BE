namespace Dojo.Application.Dtos.Finance;

public sealed class ExpenseDto
{
    public Guid     Id         { get; init; }
    public Guid     BranchId   { get; init; }
    public DateOnly Date       { get; init; }
    public string   Category   { get; init; } = string.Empty;
    public bool     OwnerOnly  { get; init; }
    public decimal  Amount     { get; init; }
    public string   Currency   { get; init; } = "JOD";
    public string   Method     { get; init; } = string.Empty;
    public string?  PaidTo     { get; init; }
    public string?  Note       { get; init; }
    public string?  PhotoUrl   { get; init; }
    public string   Status     { get; init; } = string.Empty;
    public DateTimeOffset? VoidedOn { get; init; }
    public string?  VoidedBy   { get; init; }
    public string?  VoidReason { get; init; }
    public string?  VoidNote   { get; init; }
    public string   EnteredBy  { get; init; } = string.Empty;
    public string   EnteredByEmail { get; init; } = string.Empty;
    public DateTimeOffset CreatedOn { get; init; }
}

public sealed class FamilyBalanceDto
{
    public Guid    FamilyId    { get; init; }
    public string  Currency    { get; init; } = "JOD";
    public decimal TotalDue    { get; init; }
    public decimal OverdueDue  { get; init; }
    public int     OpenInvoices { get; init; }
    public List<FamilyBalanceInvoiceDto> Invoices { get; init; } = [];
}

public sealed class FamilyBalanceInvoiceDto
{
    public Guid     InvoiceId { get; init; }
    public string   Number    { get; init; } = string.Empty;
    public DateOnly IssueDate { get; init; }
    public DateOnly DueDate   { get; init; }
    public decimal  Total     { get; init; }
    public decimal  Balance   { get; init; }
    public bool     IsOverdue { get; init; }
}

/// <summary>The money tab's top cards (docs §10): income this month, still to collect, overdue, expenses, what's left.</summary>
public sealed class FinanceSummaryDto
{
    public string   Currency { get; init; } = "JOD";
    public DateOnly Today    { get; init; }
    public DateOnly MonthStart { get; init; }

    public decimal IncomeThisMonth       { get; init; }
    public int     ReceiptsThisMonth     { get; init; }
    public decimal IncomeSameDaysLastMonth { get; init; }
    public Dictionary<string, decimal> IncomeByMethod { get; init; } = [];

    public decimal StillToCollect        { get; init; }
    public int     OpenInvoiceCount      { get; init; }
    public decimal Overdue               { get; init; }
    public int     OverdueInvoiceCount   { get; init; }

    public decimal ExpensesThisMonth     { get; init; }
    public int     ExpenseCount          { get; init; }
    public decimal LeftAfterExpenses     { get; init; }
}
