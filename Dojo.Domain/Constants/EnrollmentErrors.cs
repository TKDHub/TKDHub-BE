using Shared.Domain.Primitives;

namespace Dojo.Domain.Constants;

public static class EnrollmentErrors
{
    public static readonly Error NotFound = new("Enrollment.NotFound", "Subscription not found.");
}
