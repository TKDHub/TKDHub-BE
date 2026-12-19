namespace Shared.Domain.Exceptions
{
    /// <summary>
    /// Thrown by the unit of work when a save loses a race: another request changed or created the same row first (a
    /// gapless counter, a unique invoice number). The caller can refresh and retry. Handlers that take a counter catch
    /// it and answer with a friendly "try again" error instead of a 500.
    /// </summary>
    public sealed class ConcurrencyConflictException : DomainException
    {
        public ConcurrencyConflictException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
