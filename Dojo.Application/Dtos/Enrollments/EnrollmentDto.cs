namespace Dojo.Application.Dtos.Enrollments;

/// <summary>One subscription. Plan and price are copies from the day of the sale.</summary>
public sealed record EnrollmentDto
{
    public Guid Id        { get; init; }
    public Guid StudentId { get; init; }
    public Guid FamilyId  { get; init; }
    public Guid BranchId  { get; init; }

    public required EnrollmentPlanDto Plan { get; init; }

    public DateOnly StartDate { get; init; }
    public DateOnly EndDate   { get; init; }

    /// <summary><c>Upcoming</c>, <c>Active</c>, <c>Expired</c> or <c>Cancelled</c> (its invoice was voided).</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary><c>New</c>, <c>Renewal</c> or <c>Rejoin</c>.</summary>
    public string Kind { get; init; } = string.Empty;

    public required EnrollmentPriceDto Price { get; init; }
    public EnrollmentBusDto?           Bus   { get; init; }

    public int   FreezeDays           { get; init; }
    public Guid  InvoiceId            { get; init; }
    public Guid? PreviousEnrollmentId { get; init; }
}

public sealed record EnrollmentPlanDto
{
    public Guid   Id             { get; init; }
    public string Name           { get; init; } = string.Empty;
    public int    DurationMonths { get; init; }

    /// <summary>Empty when there is no limit.</summary>
    public int? SessionsPerWeek { get; init; }
}

public sealed record EnrollmentPriceDto
{
    public decimal                PlanPrice       { get; init; }
    public EnrollmentDiscountDto? Discount        { get; init; }
    public decimal                RegistrationFee { get; init; }
    public decimal                Total           { get; init; }
}

public sealed record EnrollmentDiscountDto
{
    public Guid?   ReasonId   { get; init; }
    public string? ReasonName { get; init; }

    /// <summary><c>Percentage</c> or <c>Value</c>.</summary>
    public string? Type { get; init; }

    public decimal Value  { get; init; }
    public decimal Amount { get; init; }
    public string? Note   { get; init; }
}

public sealed record EnrollmentBusDto
{
    public decimal  MonthlyAmount { get; init; }
    public int      Months        { get; init; }
    public decimal  Amount        { get; init; }
    public DateOnly From          { get; init; }
    public DateOnly Until         { get; init; }
    public string?  PickupArea    { get; init; }
    public bool     Stopped       { get; init; }
    public Guid     InvoiceId     { get; init; }
}
