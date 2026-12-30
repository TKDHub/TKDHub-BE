using Shared.Domain.Primitives;

namespace Dojo.Domain.Constants;

public static class RequestErrors
{
    public static readonly Error AlreadyUsed = new("Request.AlreadyUsed", "This request id was already used for something else.");
    public static readonly Error Busy        = new("Request.Busy",        "This request is already being saved. Try again.");
}
