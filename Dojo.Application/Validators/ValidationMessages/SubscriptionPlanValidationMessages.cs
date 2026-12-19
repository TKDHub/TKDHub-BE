namespace Dojo.Application.Validators.ValidationMessages;

public static class SubscriptionPlanValidationMessages
{
    public const string NameRequired        = "Plan name is required.";
    public const string NameMaxLength       = "Plan name must not exceed 200 characters.";
    public const string DescriptionMaxLength = "Description must not exceed 1000 characters.";
    public const string DurationInvalid     = "Duration must be between 1 and 24 months.";
    public const string PriceInvalid        = "Price must be zero or greater.";
    public const string SessionsInvalid     = "Sessions per week must be between 1 and 14, or empty for unlimited.";
}
