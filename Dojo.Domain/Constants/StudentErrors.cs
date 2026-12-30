using Shared.Domain.Primitives;

namespace Dojo.Domain.Constants;

public static class StudentErrors
{
    public static readonly Error NotFound               = new("Student.NotFound",              "Student not found.");
    public static readonly Error FirstNameRequired      = new("Student.FirstNameRequired",      "First name is required.");
    public static readonly Error LastNameRequired       = new("Student.LastNameRequired",       "Last name is required.");
    public static readonly Error PhoneRequired          = new("Student.PhoneRequired",          "Phone number is required.");
    public static readonly Error EmailAlreadyExists     = new("Student.EmailExists",            "A student with this email already exists.");
    public static readonly Error BranchRequired         = new("Student.BranchRequired",         "Branch is required.");
    public static readonly Error BranchNotFound        = new("Student.BranchNotFound",         "Branch not found.");
    public static readonly Error TenantBranchMismatch  = new("Student.TenantBranchMismatch",   "Branch does not belong to the specified tenant.");
    public static readonly Error SubscriptionRequired   = new("Student.SubscriptionRequired",   "Subscription plan is required.");
    public static readonly Error SubscriptionNotActive  = new("Student.SubscriptionNotActive",  "The selected subscription plan is not active. Please choose an active plan.");
    public static readonly Error NoActivePlans          = new("Student.NoActivePlans",          "No active subscription plans exist for this branch. Please create one before registering students.");
    public static readonly Error ImageUploadFailed      = new("Student.ImageUploadFailed",      "Failed to upload profile image. Please try again.");
    public static readonly Error ImageEmpty            = new("Student.ImageEmpty",             "Image file is empty.");
    public static readonly Error ImageTooLarge         = new("Student.ImageTooLarge",          "Image exceeds the 10 MB limit.");
    public static readonly Error ImageInvalidType      = new("Student.ImageInvalidType",       "Only JPEG, PNG, and WebP images are accepted.");
    public static readonly Error AlreadyFrozen         = new("Student.AlreadyFrozen",          "Student is already frozen.");
    public static readonly Error AlreadyActive         = new("Student.AlreadyActive",          "Student is already active.");
    public static readonly Error RenewThroughCheckout  = new("Student.RenewThroughCheckout",   "The subscription has ended. Renew it through checkout.");

    // ── Freeze and return ────────────────────────────────────────
    public static readonly Error NotRunning          = new("Student.NotRunning",          "Only a student with a running subscription can be frozen.");
    public static readonly Error FreezeDateInvalid   = new("Student.FreezeDateInvalid",   "The freeze can start today or up to 7 days back, not before the subscription started or the student returned from the last freeze.");
    public static readonly Error FreezeReasonInvalid = new("Student.FreezeReasonInvalid", "The freeze reason must be Travel, Injury, Studies or Other.");
    public static readonly Error NoteTooLong         = new("Student.NoteTooLong",         "The note can be up to 300 characters.");
    public static readonly Error ReturnDateInvalid   = new("Student.ReturnDateInvalid",   "The return day must be between the freeze day and today.");

    // ── Leaving and measurements ─────────────────────────────────
    public static readonly Error LeaveDateInvalid       = new("Student.LeaveDateInvalid",       "The leave date cannot be in the future or before the student joined.");
    public static readonly Error MeasurementInvalid     = new("Student.MeasurementInvalid",     "Weight must be 5 to 300 kg and height 50 to 250 cm.");
    public static readonly Error MeasurementDateInvalid = new("Student.MeasurementDateInvalid", "The day measured cannot be in the future.");

    // ── Registration and profile (families, numbers, leaving) ────
    public static readonly Error FamilyRequired        = new("Student.FamilyRequired",         "Either an existing family or the guardian details for a new family are required.");
    public static readonly Error FamilyNotFound        = new("Student.FamilyNotFound",         "Family not found.");
    public static readonly Error FamilyBranchMismatch  = new("Student.FamilyBranchMismatch",  "The family belongs to another branch. A brother at another branch gets his own family.");
    public static readonly Error NameRequired          = new("Student.NameRequired",           "The student's name is required.");
    public static readonly Error DateOfBirthInvalid    = new("Student.DateOfBirthInvalid",     "Date of birth must be in the past.");
    public static readonly Error DuplicateStudent      = new("Student.DuplicateStudent",       "A student with the same name and date of birth is already registered at this branch.");
    public static readonly Error CounterBusy           = new("Student.CounterBusy",            "Another student was registering at the same moment. Please try again.");
    public static readonly Error AlreadyLeft           = new("Student.AlreadyLeft",            "The student is already marked as left the center.");
    public static readonly Error NotLeft               = new("Student.NotLeft",                "The student has not left the center.");
    public static readonly Error LeaveWhileFrozen      = new("Student.LeaveWhileFrozen",       "A frozen student cannot be marked as left. Unfreeze first.");
    public static readonly Error LeaveReasonInvalid    = new("Student.LeaveReasonInvalid",     "The leave reason is not valid.");
    public static readonly Error RankInvalid           = new("Student.RankInvalid",            "The rank is not valid.");
    public static readonly Error GenderInvalid         = new("Student.GenderInvalid",          "The gender must be Male, Female or Other.");
    public static readonly Error NoteRequired          = new("Student.NoteRequired",           "A note is required for a rank correction.");
    public static readonly Error NoSubscription        = new("Student.NoSubscription",         "The student has no subscription yet.");
}
