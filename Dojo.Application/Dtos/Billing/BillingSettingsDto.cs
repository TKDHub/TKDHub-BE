namespace Dojo.Application.Dtos.Billing;

public sealed class BillingSettingsDto
{
    public string  Currency                      { get; init; } = "JOD";
    public decimal RegistrationFee               { get; init; }
    public bool    ChargeRegistrationFeeOnRejoin { get; init; }
    public int     RenewalReminderDays           { get; init; }
    public int     GraceDays                     { get; init; }
    public int     InvoiceDueDays                { get; init; }
    public int     ManagerDiscountCapPercent     { get; init; }
    public int     FrontDeskDiscountCapPercent   { get; init; }

    public List<DiscountReasonDto> DiscountReasons { get; init; } = [];
    public List<BranchBillingDto>  Branches        { get; init; } = [];
}

public sealed class DiscountReasonDto
{
    public Guid?   Id                  { get; init; }
    public string  Name                { get; init; } = string.Empty;
    public string? DefaultType         { get; init; }
    public decimal? DefaultValue       { get; init; }
    public bool    StaffCanChangeValue { get; init; }
    public bool    NoteRequired        { get; init; }
    public bool    IsFamily            { get; init; }
    public bool    Archived            { get; init; }
    public int     Order               { get; init; }
}

public sealed class BranchBillingDto
{
    public Guid     BranchId             { get; init; }
    public string?  InvoicePrefix        { get; init; }
    public decimal? DefaultBusMonthlyFee { get; init; }
}
