namespace Dojo.Domain.Enums;

/// <summary>How a subscription relates to the student's previous one (docs §7). Worked out from the dates.</summary>
public enum EnrollmentKindEnum : short
{
    New     = 1,
    Renewal = 2,
    Rejoin  = 3
}

public enum GuardianRelationEnum : short
{
    Father = 1,
    Mother = 2,
    Other  = 3,
    /// <summary>An adult paying for themselves.</summary>
    Self   = 4
}

/// <summary>A checkout invoice has no kind in the app (missing); a bus invoice is raised by Add bus.</summary>
public enum InvoiceKindEnum : short
{
    Checkout = 1,
    Bus      = 2
}

public enum InvoiceStatusEnum : short
{
    Issued = 1,
    Void   = 2
}

/// <summary>Derived from the amounts, never chosen by staff (docs §10).</summary>
public enum InvoicePaymentStatusEnum : short
{
    Unpaid        = 1,
    PartiallyPaid = 2,
    Paid          = 3,
    Void          = 4
}

public enum InvoiceLineTypeEnum : short
{
    Plan            = 1,
    /// <summary>Discounts are negative amounts.</summary>
    Discount        = 2,
    Bus             = 3,
    RegistrationFee = 4,
    Other           = 5
}

/// <summary>Shared by payments and expenses: valid, or voided with a reason (owner only for payments).</summary>
public enum RecordStatusEnum : short
{
    Valid = 1,
    Void  = 2
}

public enum ExpenseCategoryEnum : short
{
    Rent      = 1,
    /// <summary>Owner only: salaries are never visible to managers.</summary>
    Salaries  = 2,
    Bills     = 3,
    Repairs   = 4,
    Equipment = 5,
    /// <summary>Shown as "Cleaning and supplies".</summary>
    Supplies  = 6,
    Other     = 7
}

public enum LeaveReasonEnum : short
{
    StoppedTraining = 1,
    Moved           = 2,
    Injury          = 3,
    OtherClub       = 4,
    Other           = 5
}

public enum FreezeReasonEnum : short
{
    Travel  = 1,
    Injury  = 2,
    Studies = 3,
    Other   = 4
}

public enum RankSourceEnum : short
{
    Initial    = 1,
    Correction = 2,
    Exam       = 3
}
