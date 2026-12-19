using Shared.Domain.Primitives;

namespace Dojo.Domain.Constants;

public static class BillingSettingsErrors
{
    public static readonly Error CurrencyInvalid          = new("BillingSettings.CurrencyInvalid",          "Currency must be a 3-letter code.");
    public static readonly Error RegistrationFeeInvalid   = new("BillingSettings.RegistrationFeeInvalid",   "Registration fee must be between 0 and 99,999.999.");
    public static readonly Error ManagerCapInvalid        = new("BillingSettings.ManagerCapInvalid",        "The manager discount limit must be between 0 and 100 percent.");
    public static readonly Error FrontDeskCapInvalid      = new("BillingSettings.FrontDeskCapInvalid",      "The front desk discount limit must be between 0 and 100 percent.");
    public static readonly Error DaysInvalid              = new("BillingSettings.DaysInvalid",              "Renewal reminder and grace period must be between 0 and 60 days; invoice due days between 0 and 90.");
    public static readonly Error ReasonNameRequired       = new("BillingSettings.ReasonNameRequired",       "Every discount reason needs a name (up to 40 characters).");
    public static readonly Error ReasonNameDuplicate      = new("BillingSettings.ReasonNameDuplicate",      "Discount reason names must be unique (archived ones too).");
    public static readonly Error ReasonValueInvalid       = new("BillingSettings.ReasonValueInvalid",       "A reason's default value must be 1-100% or a fixed amount more than 0.");
    public static readonly Error TooManyReasons           = new("BillingSettings.TooManyReasons",           "A center can have at most 30 discount reasons.");
    public static readonly Error FamilyReasonRequired     = new("BillingSettings.FamilyReasonRequired",     "Exactly one discount reason must be the family discount, and it cannot be archived.");
    public static readonly Error PrefixInvalid            = new("BillingSettings.PrefixInvalid",            "An invoice prefix is 2-6 letters or digits, starting with a letter, and cannot be INV.");
    public static readonly Error PrefixDuplicate          = new("BillingSettings.PrefixDuplicate",          "Invoice prefixes must be unique in the center.");
    public static readonly Error BusFeeInvalid            = new("BillingSettings.BusFeeInvalid",            "A default bus fee must be more than 0.");
    public static readonly Error BranchNotFound           = new("BillingSettings.BranchNotFound",           "Branch not found.");
}

public static class FamilyErrors
{
    public static readonly Error NotFound              = new("Family.NotFound",              "Family not found.");
    public static readonly Error BranchRequired        = new("Family.BranchRequired",        "Branch is required.");
    public static readonly Error NameRequired          = new("Family.NameRequired",          "Family name is required.");
    public static readonly Error GuardianRequired      = new("Family.GuardianRequired",      "A family needs at least one guardian (at most four).");
    public static readonly Error PrimaryRequired       = new("Family.PrimaryRequired",       "Exactly one guardian must be the primary one.");
    public static readonly Error PrimaryPhoneRequired  = new("Family.PrimaryPhoneRequired",  "The primary guardian's phone is required.");
    public static readonly Error PhoneInvalid          = new("Family.PhoneInvalid",          "A phone number must have 7 to 15 digits.");
}

public static class CheckoutErrors
{
    public static readonly Error NoLines                = new("Checkout.NoLines",               "A checkout needs at least one child.");
    public static readonly Error TooManyChildren        = new("Checkout.TooManyChildren",       "A checkout can have at most 6 children.");
    public static readonly Error BranchRequired         = new("Checkout.BranchRequired",        "Branch is required.");
    public static readonly Error FamilyNotFound         = new("Checkout.FamilyNotFound",        "Family not found.");
    public static readonly Error StudentNotFound        = new("Checkout.StudentNotFound",       "A student in this checkout was not found.");
    public static readonly Error StudentNotInFamily     = new("Checkout.StudentNotInFamily",    "Every child in a checkout must belong to the same family and branch.");
    public static readonly Error DuplicateStudent       = new("Checkout.DuplicateStudent",      "A child can only be in a checkout once.");
    public static readonly Error PlanNotFound           = new("Checkout.PlanNotFound",          "A plan in this checkout was not found.");
    public static readonly Error PlanBranchMismatch     = new("Checkout.PlanBranchMismatch",    "A plan can only be sold at its own branch.");
    public static readonly Error StudentFrozen          = new("Checkout.StudentFrozen",         "A frozen student cannot be sold a subscription. Unfreeze first.");
    public static readonly Error StartDateOutOfRange    = new("Checkout.StartDateOutOfRange",   "The start date must be from 30 days back to 60 days ahead.");
    public static readonly Error ReasonNotFound         = new("Checkout.ReasonNotFound",        "A discount reason in this checkout was not found or is archived.");
    public static readonly Error LineInvalid            = new("Checkout.LineInvalid",           "A line is not valid. Check the discount, the bus fee, the plan and the start date.");
    public static readonly Error PlanChanged            = new("Checkout.PlanChanged",           "A plan's price changed or it was archived since the screen was loaded. Refresh and try again.");
    public static readonly Error SubscriptionChanged    = new("Checkout.SubscriptionChanged",   "A student's subscription changed since the screen was loaded (another phone sold one). Refresh and try again.");
    public static readonly Error AlreadySaved           = new("Checkout.AlreadySaved",          "This checkout was already saved.");
    public static readonly Error PaymentInvalid         = new("Checkout.PaymentInvalid",        "The payment must be more than 0 and at most the invoice total.");
    public static readonly Error PaymentMethodRequired  = new("Checkout.PaymentMethodRequired", "A payment method is required when something is paid now.");
    public static readonly Error CounterBusy            = new("Checkout.CounterBusy",           "Another sale was saving at the same moment. Please try again.");
}

public static class InvoiceErrors
{
    public static readonly Error NotFound              = new("Invoice.NotFound",              "Invoice not found.");
    public static readonly Error OwnerOnly             = new("Invoice.OwnerOnly",             "Only the owner can void an invoice.");
    public static readonly Error AlreadyVoid           = new("Invoice.AlreadyVoid",           "This invoice is already void.");
    public static readonly Error HasPayments           = new("Invoice.HasPayments",           "Void the receipts first, then void the invoice.");
    public static readonly Error NotLatestSubscription = new("Invoice.NotLatestSubscription", "A child has a later subscription. Void that one first.");
    public static readonly Error VoidReasonRequired    = new("Invoice.VoidReasonRequired",    "A void reason is required.");
    public static readonly Error VoidReasonInvalid     = new("Invoice.VoidReasonInvalid",     "The void reason must be one of: mistake, wrongPlan, changedMind, other.");
}

public static class PaymentErrors
{
    public static readonly Error NotFound              = new("Payment.NotFound",              "Payment not found.");
    public static readonly Error OwnerOnly             = new("Payment.OwnerOnly",             "Only the owner can void a receipt.");
    public static readonly Error InvoiceNotFound       = new("Payment.InvoiceNotFound",       "Invoice not found.");
    public static readonly Error InvoiceVoid           = new("Payment.InvoiceVoid",           "A void invoice cannot be paid.");
    public static readonly Error AmountInvalid         = new("Payment.AmountInvalid",         "The amount must be more than 0.");
    public static readonly Error ExceedsBalance        = new("Payment.ExceedsBalance",        "The amount is more than the invoice's balance.");
    public static readonly Error DateInvalid           = new("Payment.DateInvalid",           "The day received must be from the invoice date to today, and at most 30 days back.");
    public static readonly Error BalanceChanged        = new("Payment.BalanceChanged",        "The invoice's balance changed since the screen was loaded. Refresh and try again.");
    public static readonly Error NothingToPay          = new("Payment.NothingToPay",          "The family has no open invoices to pay.");
    public static readonly Error AlreadyVoid           = new("Payment.AlreadyVoid",           "This receipt is already void.");
    public static readonly Error VoidReasonRequired    = new("Payment.VoidReasonRequired",    "A void reason is required.");
    public static readonly Error VoidReasonInvalid     = new("Payment.VoidReasonInvalid",     "The void reason must be one of: mistake, wrongAmount, refunded, other.");
    public static readonly Error CounterBusy           = new("Payment.CounterBusy",           "Another receipt was saving at the same moment. Please try again.");
}

public static class ExpenseErrors
{
    public static readonly Error NotFound              = new("Expense.NotFound",              "Expense not found.");
    public static readonly Error BranchRequired        = new("Expense.BranchRequired",        "Branch is required.");
    public static readonly Error AmountInvalid         = new("Expense.AmountInvalid",         "The amount must be more than 0 and at most 99,999.999.");
    public static readonly Error DateInvalid           = new("Expense.DateInvalid",           "The date must be today or up to 90 days back.");
    public static readonly Error NoteRequired          = new("Expense.NoteRequired",          "A note is required for the Other category.");
    public static readonly Error CategoryInvalid       = new("Expense.CategoryInvalid",       "The expense category is not valid.");
    public static readonly Error MethodInvalid         = new("Expense.MethodInvalid",         "The payment method is not valid.");
    public static readonly Error OwnerOnly             = new("Expense.OwnerOnly",             "Only the owner can add or see salaries.");
    public static readonly Error AlreadyVoid           = new("Expense.AlreadyVoid",           "This expense is already void.");
    public static readonly Error VoidReasonRequired    = new("Expense.VoidReasonRequired",    "A void reason is required.");
    public static readonly Error VoidReasonInvalid     = new("Expense.VoidReasonInvalid",     "The void reason must be one of: mistake, wrongDetails, moneyBack, other.");
    public static readonly Error CannotVoidOthers      = new("Expense.CannotVoidOthers",      "A manager can only void expenses they entered.");
}
